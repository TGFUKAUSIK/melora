// Melora.TaskbarXaml - the in-Explorer half of Melora's Windows 11 taskbar styling.
//
// Loaded into explorer.exe by the XAML Diagnostics API (InitializeXamlDiagnosticsEx
// from the host process). The framework creates this DLL's COM class (the CLSID is
// fixed in Melora.Platform's XamlTaskbar) and hands it a site object implementing
// IXamlDiagnostics via IObjectWithSite::SetSite. From there:
//
//   * IVisualTreeService3::AdviseVisualTreeChange streams visual-tree mutations to
//     us on the XAML UI thread. We track each Taskbar.TaskbarFrame and its
//     BackgroundFill / BackgroundStroke rectangles. Nothing else is touched: every
//     element we handle belongs to the taskbar island, on this thread.
//   * A worker thread watches the shared state Melora writes
//     (Local\Melora.TaskbarXaml.State + .Changed event, layout mirroring
//     Melora.Platform.Taskbar.XamlTaskbar) and enqueues the apply on the UI thread.
//
// Applied on the UI thread per frame:
//   * mode:    Normal -> original fill restored; Opaque/Clear -> SolidColorBrush;
//              Blur/Acrylic -> AcrylicBrush (Backdrop source, tint from the state).
//   * hideLine: BackgroundStroke gets a fully transparent brush, or its original back.
//   * theme:   1 (dark taskbar) -> light foregrounds, 2 (light taskbar) -> dark
//              foregrounds, 0 -> originals restored. Applied by walking the frame's
//              own subtree (same island, same thread), capturing originals on first use.
//   * outputs: DllPid / FoundCount in the shared state (the host polls FoundCount
//              to know the part loaded and found the taskbar backgrounds).
//
// Milestone lines (SetSite, advise, first frame/background, first apply) go to
// C:\Users\Public\melora-taskbarxaml.log only when MELORA_TASKBARXAML_LOG is set
// in Explorer's environment, so a bad build can be diagnosed from crash reports.
// All callbacks swallow failures into HRESULTs.

// combaseapi.h declares DllGetClassObject/DllCanUnloadNow with C++ linkage in
// this SDK when included through windows.h, which fights our extern "C"
// exports below. Rename the header declarations out of the way.
#define DllGetClassObject Melora_Impl_GetClassObject
#define DllCanUnloadNow Melora_Impl_CanUnloadNow

#include <windows.h>
#undef GetCurrentTime
#include <ocidl.h>
#include <xamlOM.h>

#include <atomic>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <mutex>
#include <thread>
#include <unordered_map>
#include <vector>

#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.System.h>
#include <winrt/Windows.UI.Xaml.h>
#include <winrt/Windows.UI.Xaml.Controls.h>
#include <winrt/Windows.UI.Xaml.Hosting.h>
#include <winrt/Windows.UI.Xaml.Media.h>
#include <winrt/Windows.UI.Xaml.Shapes.h>

#undef DllGetClassObject
#undef DllCanUnloadNow

namespace wf = winrt::Windows::Foundation;
namespace ws = winrt::Windows::System;
namespace wux = winrt::Windows::UI::Xaml;
namespace wuxc = winrt::Windows::UI::Xaml::Controls;
namespace wuxm = winrt::Windows::UI::Xaml::Media;
namespace wuxs = winrt::Windows::UI::Xaml::Shapes;

namespace
{
	constexpr GUID CLSID_MeloraTaskbarXaml{ 0xBBB46668, 0xFDF7, 0x4924, { 0x8B, 0x95, 0x8D, 0x45, 0x84, 0x06, 0x2B, 0xEC } };

	std::atomic<long> g_lockCount{ 0 };
	std::atomic<long> g_objectCount{ 0 };
	std::atomic<bool> g_watcherLive{ false };

	std::mutex g_logMutex;
	FILE* g_log = nullptr;

	void LogLine(const char* what)
	{
		// Silent unless MELORA_TASKBARXAML_LOG is set in Explorer's environment.
		static const bool enabled = GetEnvironmentVariableW(L"MELORA_TASKBARXAML_LOG", nullptr, 0) > 0;
		if (!enabled)
		{
			return;
		}
		std::lock_guard lock(g_logMutex);
		if (!g_log)
		{
			fopen_s(&g_log, R"(C:\Users\Public\melora-taskbarxaml.log)", "a");
			if (!g_log)
			{
				return;
			}
		}
		fprintf(g_log, "%s pid=%lu\n", what, GetCurrentProcessId());
		fflush(g_log);
	}

	// Shared-state layout (see Melora.Platform.Taskbar.XamlTaskbar).
	constexpr uint32_t SeqOffset = 8;
	constexpr uint32_t ModeOffset = 16;
	constexpr uint32_t ArgbOffset = 20;
	constexpr uint32_t HideLineOffset = 24;
	constexpr uint32_t DllPidOffset = 28;
	constexpr uint32_t DllStatusOffset = 32;
	constexpr uint32_t FoundOffset = 36;
	constexpr uint32_t ThemeOffset = 40;

	struct DesiredLook
	{
		int32_t mode = -1;
		uint32_t argb = 0;
		bool hideLine = false;
		uint32_t theme = 0;
		bool operator==(const DesiredLook&) const = default;
	};

	DesiredLook ReadState(const uint8_t* view)
	{
		DesiredLook look;
		for (;;)
		{
			uint32_t seq1 = *reinterpret_cast<volatile uint32_t const*>(view + SeqOffset);
			if ((seq1 & 1u) != 0)
			{
				YieldProcessor();
				continue;
			}
			look.mode = *reinterpret_cast<int32_t const*>(view + ModeOffset);
			look.argb = *reinterpret_cast<uint32_t const*>(view + ArgbOffset);
			look.hideLine = *reinterpret_cast<uint32_t const*>(view + HideLineOffset) != 0;
			look.theme = *reinterpret_cast<uint32_t const*>(view + ThemeOffset);
			MemoryBarrier();
			uint32_t seq2 = *reinterpret_cast<volatile uint32_t const*>(view + SeqOffset);
			if (seq1 == seq2)
			{
				break;
			}
		}
		return look;
	}

	winrt::Windows::UI::Color ColorOf(uint32_t argb)
	{
		return winrt::Windows::UI::Color{
			static_cast<uint8_t>((argb >> 24) & 0xFF),
			static_cast<uint8_t>((argb >> 16) & 0xFF),
			static_cast<uint8_t>((argb >> 8) & 0xFF),
			static_cast<uint8_t>(argb & 0xFF) };
	}

	wuxm::Brush SolidBrush(uint32_t argb, double opacity = 1.0)
	{
		wuxm::SolidColorBrush brush;
		brush.Color(ColorOf(argb));
		brush.Opacity(opacity);
		return brush;
	}

	wuxm::Brush BrushForMode(int32_t mode, uint32_t argb)
	{
		if (mode == 3 || mode == 4)
		{
			// Blur and Acrylic both ride on an AcrylicBrush with Backdrop source: on the
			// taskbar window (transparent) that samples what's behind the window.
			wuxm::AcrylicBrush brush;
			brush.BackgroundSource(wuxm::AcrylicBackgroundSource::Backdrop);
			brush.TintColor(ColorOf(argb));
			brush.TintOpacity(static_cast<float>((argb >> 24) & 0xFF) / 255.0f);
			brush.FallbackColor(ColorOf(argb));
			return brush;
		}
		return SolidBrush(argb);
	}

	struct ShapeInfo
	{
		InstanceHandle handle = 0;
		wuxs::Shape control{ nullptr };
		wuxm::Brush original{ nullptr };
		int64_t fillToken = 0;
	};

	struct ThemeOriginal
	{
		wf::IInspectable object{ nullptr };
		wuxm::Brush foreground{ nullptr };
	};

	struct FrameInfo
	{
		wux::FrameworkElement frame{ nullptr };
		ShapeInfo background;
		ShapeInfo border;
		std::unordered_map<void*, ThemeOriginal> themed;
	};

	struct VisualTreeWatcher : winrt::implements<VisualTreeWatcher, IVisualTreeServiceCallback2, winrt::non_agile>
	{
		explicit VisualTreeWatcher(winrt::com_ptr<IUnknown> site)
			: m_diag(site.as<IXamlDiagnostics>())
		{
			LogLine("watcher: constructed");
			std::thread([self = get_strong()]() noexcept
			{
				LogLine("watcher: advise thread");
				try
				{
					self->m_diag.as<IVisualTreeService3>()->AdviseVisualTreeChange(self.get());
					LogLine("watcher: advised");
				}
				catch (...)
				{
					LogLine("watcher: advise failed");
				}
			}).detach();
			m_applyThread = std::thread([self = get_strong()]() noexcept { self->RunApplyLoop(); });
		}

		~VisualTreeWatcher()
		{
			Shutdown();
			g_watcherLive.store(false);
		}

		void EnqueueRestore()
		{
			auto queue = CurrentQueue();
			if (queue)
			{
				auto self = get_strong();
				queue.TryEnqueue([self]() { self->ApplyAll(DesiredLook{}); });
			}
		}

		void Shutdown()
		{
			if (m_stopped.exchange(true))
			{
				return;
			}
			try
			{
				m_diag.as<IVisualTreeService3>()->UnadviseVisualTreeChange(this);
			}
			catch (...)
			{
			}
			if (m_applyThread.joinable())
			{
				m_applyThread.join();
			}
			CloseMapping();
		}

	private:
		HRESULT STDMETHODCALLTYPE OnVisualTreeChange(ParentChildRelation relation, VisualElement element, VisualMutationType mutationType) noexcept override
		{
			try
			{
				if (!m_sawCallback.exchange(true))
				{
					LogLine("watcher: first callback");
				}
				winrt::hstring type = element.Type ? winrt::hstring(element.Type) : winrt::hstring{};
				winrt::hstring name = element.Name ? winrt::hstring(element.Name) : winrt::hstring{};
				if (mutationType == Add)
				{
					OnAdded(relation, element, type, name);
				}
				else if (mutationType == Remove)
				{
					OnRemoved(element);
				}
			}
			catch (...)
			{
			}
			return S_OK;
		}

		HRESULT STDMETHODCALLTYPE OnElementStateChanged(InstanceHandle, VisualElementState, LPCWSTR) noexcept override
		{
			return S_OK;
		}

		template <typename T>
		T FromHandle(InstanceHandle handle)
		{
			wf::IInspectable object;
			winrt::check_hresult(m_diag->GetIInspectableFromHandle(handle, reinterpret_cast<::IInspectable**>(winrt::put_abi(object))));
			return object.as<T>();
		}

		InstanceHandle HandleOf(wf::IInspectable const& object)
		{
			InstanceHandle handle = 0;
			winrt::check_hresult(m_diag->GetHandleFromIInspectable(static_cast<::IInspectable*>(winrt::get_abi(object)), &handle));
			return handle;
		}

		// Walk up from element to the TaskbarFrame; returns its handle (0 if none).
		// Only called for elements already known to be in the taskbar island
		// (the Background* rectangles), so the walk stays on this thread.
		InstanceHandle FrameHandleOf(wux::FrameworkElement element)
		{
			wux::FrameworkElement current = element;
			while (current)
			{
				if (current.Name() == L"TaskbarFrame")
				{
					return HandleOf(current);
				}
				current = wuxm::VisualTreeHelper::GetParent(current).try_as<wux::FrameworkElement>();
			}
			return 0;
		}

		void OnAdded(ParentChildRelation const& relation, VisualElement const& element, winrt::hstring const& type, winrt::hstring const& name)
		{
			if (type == L"Taskbar.TaskbarFrame")
			{
				if (m_frames.find(element.Handle) == m_frames.end())
				{
					FrameInfo info;
					info.frame = FromHandle<wux::FrameworkElement>(element.Handle);
					m_frames.emplace(element.Handle, std::move(info));
					LogLine("watcher: taskbar frame");
				}
				RememberQueue();
				RequestApply();
				return;
			}

			if (type == winrt::name_of<wuxs::Rectangle>() && (name == L"BackgroundFill" || name == L"BackgroundStroke"))
			{
				if (relation.Parent == 0)
				{
					return;
				}
				auto parent = FromHandle<wux::FrameworkElement>(relation.Parent);
				InstanceHandle frameHandle = FrameHandleOf(parent);
				auto it = (frameHandle != 0) ? m_frames.find(frameHandle) : m_frames.end();
				if (it == m_frames.end())
				{
					return;
				}
				ShapeInfo& slot = (name == L"BackgroundFill") ? it->second.background : it->second.border;
				slot.handle = element.Handle;
				slot.control = FromHandle<wuxs::Rectangle>(element.Handle);
				if (slot.control.Fill())
				{
					slot.original = slot.control.Fill();
				}
				else
				{
					slot.fillToken = slot.control.RegisterPropertyChangedCallback(
						wuxs::Shape::FillProperty(),
						[self = get_strong(), handle = frameHandle, isBorder = (name == L"BackgroundStroke")](wux::DependencyObject const& sender, wux::DependencyProperty const&)
						{
							self->OnFillCaptured(handle, isBorder, sender.try_as<wuxs::Shape>());
						});
				}
				LogLine(name == L"BackgroundFill" ? "watcher: background fill" : "watcher: background stroke");
				WriteOutputs();
				RequestApply();
				return;
			}

			// Everything else is ignored on purpose: touching elements from other
			// islands/threads during the initial replay is how this part used to
			// take Explorer down. The theme pass below only ever walks a known
			// frame's own subtree, on its own thread.
		}

		void OnRemoved(VisualElement const& element)
		{
			auto frameIt = m_frames.find(element.Handle);
			if (frameIt != m_frames.end())
			{
				RestoreFrame(frameIt->second);
				m_frames.erase(frameIt);
				WriteOutputs();
				return;
			}
			for (auto& [handle, info] : m_frames)
			{
				(void)handle;
				if (info.background.handle == element.Handle)
				{
					info.background = {};
				}
				if (info.border.handle == element.Handle)
				{
					info.border = {};
				}
			}
			WriteOutputs();
		}

		void OnFillCaptured(InstanceHandle frameHandle, bool isBorder, wuxs::Shape shape)
		{
			try
			{
				if (!shape || m_currentMode.load() != 0)
				{
					return;
				}
				auto it = m_frames.find(frameHandle);
				if (it == m_frames.end())
				{
					return;
				}
				ShapeInfo& slot = isBorder ? it->second.border : it->second.background;
				if (!slot.original && slot.control && shape.Fill())
				{
					slot.original = shape.Fill();
				}
			}
			catch (...)
			{
			}
		}

		void RememberQueue()
		{
			try
			{
				// Called on the XAML UI thread: the current thread's queue is the
				// taskbar's. (FrameworkElement.DispatcherQueue is WinUI 3 only.)
				auto queue = ws::DispatcherQueue::GetForCurrentThread();
				if (queue)
				{
					std::lock_guard lock(m_queueMutex);
					if (!m_queue)
					{
						m_queue = queue;
					}
				}
			}
			catch (...)
			{
			}
		}

		ws::DispatcherQueue CurrentQueue()
		{
			std::lock_guard lock(m_queueMutex);
			return m_queue;
		}

		void RestoreFrame(FrameInfo& info)
		{
			try
			{
				if (info.background.control && info.background.original)
				{
					info.background.control.Fill(info.background.original);
				}
				if (info.border.control && info.border.original)
				{
					info.border.control.Fill(info.border.original);
				}
				RestoreTheme(info);
			}
			catch (...)
			{
			}
		}

		static void SetForeground(wf::IInspectable const& object, wuxm::Brush const& brush)
		{
			if (auto text = object.try_as<wuxc::TextBlock>()) text.Foreground(brush);
			else if (auto icon = object.try_as<wuxc::IconElement>()) icon.Foreground(brush);
			else if (auto control = object.try_as<wuxc::Control>()) control.Foreground(brush);
		}

		void RestoreTheme(FrameInfo& info)
		{
			for (auto& [key, entry] : info.themed)
			{
				(void)key;
				try
				{
					SetForeground(entry.object, entry.foreground);
				}
				catch (...)
				{
				}
			}
			info.themed.clear();
		}

		// Theme 1 = dark taskbar (light foregrounds), 2 = light taskbar (dark
		// foregrounds), 0 = restore. Walks only this frame's subtree; originals are
		// captured on first touch and kept for the frame's lifetime.
		void ApplyTheme(FrameInfo& info, uint32_t theme)
		{
			if (theme == 0)
			{
				RestoreTheme(info);
				return;
			}
			if (!info.frame)
			{
				return;
			}
			wuxm::Brush brush = SolidBrush(theme == 1 ? 0xFFFFFFFFu : 0xFF000000u);
			WalkTheme(info, info.frame, brush);
		}

		void WalkTheme(FrameInfo& info, wux::DependencyObject node, wuxm::Brush const& brush)
		{
			try
			{
				wf::IInspectable object = node.as<wf::IInspectable>();
				bool themed = object.try_as<wuxc::TextBlock>() || object.try_as<wuxc::IconElement>() || object.try_as<wuxc::Control>();
				if (themed)
				{
					void* key = static_cast<void*>(winrt::get_abi(object));
					auto it = info.themed.find(key);
					if (it == info.themed.end())
					{
						ThemeOriginal entry;
						entry.object = object;
						if (auto text = object.try_as<wuxc::TextBlock>()) entry.foreground = text.Foreground();
						else if (auto icon = object.try_as<wuxc::IconElement>()) entry.foreground = icon.Foreground();
						else if (auto control = object.try_as<wuxc::Control>()) entry.foreground = control.Foreground();
						it = info.themed.emplace(key, std::move(entry)).first;
					}
					SetForeground(it->second.object, brush);
				}
				int32_t count = wuxm::VisualTreeHelper::GetChildrenCount(node);
				for (int32_t i = 0; i < count; ++i)
				{
					WalkTheme(info, wuxm::VisualTreeHelper::GetChild(node, i), brush);
				}
			}
			catch (...)
			{
			}
		}

		void ApplyAll(DesiredLook const& look)
		{
			if (!m_loggedApply.exchange(true))
			{
				LogLine("watcher: first apply");
			}
			m_currentMode.store(look.mode);
			for (auto& [handle, info] : m_frames)
			{
				(void)handle;
				try
				{
					if (info.background.control)
					{
						if (look.mode == 0)
						{
							if (info.background.original) info.background.control.Fill(info.background.original);
						}
						else
						{
							info.background.control.Fill(BrushForMode(look.mode, look.argb));
						}
					}
					if (info.border.control)
					{
						if (look.hideLine)
						{
							info.border.control.Fill(SolidBrush(0xFF000000u, 0.0));
						}
						else if (info.border.original)
						{
							info.border.control.Fill(info.border.original);
						}
					}
					ApplyTheme(info, look.theme);
				}
				catch (...)
				{
				}
			}
			WriteOutputs();
		}

		void RequestApply()
		{
			uint8_t* view = m_view.load();
			if (!view)
			{
				return;
			}
			try
			{
				DesiredLook look = ReadState(view);
				if (!(look == m_lastApplied))
				{
					m_lastApplied = look;
					ApplyAll(look);
				}
			}
			catch (...)
			{
			}
		}

		void RunApplyLoop() noexcept
		{
			LogLine("apply: loop start");
			m_map = OpenFileMappingW(FILE_MAP_READ | FILE_MAP_WRITE, FALSE, L"Local\\Melora.TaskbarXaml.State");
			m_event = OpenEventW(SYNCHRONIZE, FALSE, L"Local\\Melora.TaskbarXaml.Changed");
			if (m_map)
			{
				m_view.store(static_cast<uint8_t*>(MapViewOfFile(m_map, FILE_MAP_READ | FILE_MAP_WRITE, 0, 0, 64)));
			}
			DesiredLook last{ -999, 0, false, 999 };
			while (!m_stopped.load())
			{
				if (m_event)
				{
					WaitForSingleObject(m_event, 200);
				}
				else
				{
					Sleep(200);
				}
				uint8_t* view = m_view.load();
				if (!view)
				{
					continue;
				}
				DesiredLook look = ReadState(view);
				if (look == last)
				{
					continue;
				}
				last = look;
				m_currentMode.store(look.mode);
				auto queue = CurrentQueue();
				if (queue)
				{
					auto self = get_strong();
					queue.TryEnqueue([self, look]() { self->ApplyAll(look); });
				}
			}
		}

		void WriteOutputs()
		{
			uint8_t* view = m_view.load();
			if (!view)
			{
				return;
			}
			uint32_t found = 0;
			for (auto const& [handle, info] : m_frames)
			{
				(void)handle;
				if (info.background.control)
				{
					++found;
				}
			}
			*reinterpret_cast<volatile uint32_t*>(view + DllPidOffset) = GetCurrentProcessId();
			*reinterpret_cast<volatile uint32_t*>(view + DllStatusOffset) = 0;
			MemoryBarrier();
			*reinterpret_cast<volatile uint32_t*>(view + FoundOffset) = found;
		}

		void CloseMapping()
		{
			if (uint8_t* view = m_view.exchange(nullptr))
			{
				UnmapViewOfFile(view);
			}
			if (m_map)
			{
				CloseHandle(m_map);
				m_map = nullptr;
			}
			if (m_event)
			{
				CloseHandle(m_event);
				m_event = nullptr;
			}
		}

		winrt::com_ptr<IXamlDiagnostics> m_diag;
		std::unordered_map<InstanceHandle, FrameInfo> m_frames;
		std::atomic<bool> m_stopped{ false };
		std::atomic<int32_t> m_currentMode{ 0 };
		std::atomic<bool> m_sawCallback{ false };
		std::atomic<bool> m_loggedApply{ false };
		std::atomic<uint8_t*> m_view{ nullptr };
		HANDLE m_map = nullptr;
		HANDLE m_event = nullptr;
		std::thread m_applyThread;
		std::mutex m_queueMutex;
		ws::DispatcherQueue m_queue{ nullptr };
		DesiredLook m_lastApplied{ -999, 0, false, 999 };
	};

	struct TAPSite : winrt::implements<TAPSite, IObjectWithSite, winrt::non_agile>
	{
		TAPSite()
		{
			g_objectCount.fetch_add(1);
			LogLine("tapsite: created");
		}

		~TAPSite()
		{
			g_objectCount.fetch_sub(1);
		}

		HRESULT STDMETHODCALLTYPE SetSite(IUnknown* site) noexcept override
		{
			try
			{
				LogLine("tapsite: SetSite");
				if (site)
				{
					if (g_watcherLive.exchange(true))
					{
						// Diagnostics connected again (another endpoint): keep the
						// first watcher; a second one only doubles the applies.
						LogLine("tapsite: duplicate, ignoring");
						return S_OK;
					}
					try
					{
						site->AddRef();
						m_site.attach(site);
						m_watcher = winrt::make_self<VisualTreeWatcher>(m_site);
					}
					catch (...)
					{
						g_watcherLive.store(false);
						throw;
					}
				}
				else
				{
					if (m_watcher)
					{
						m_watcher->EnqueueRestore();
					}
					m_watcher = nullptr;
					m_site = nullptr;
				}
				return S_OK;
			}
			catch (...)
			{
				return winrt::to_hresult();
			}
		}

		HRESULT STDMETHODCALLTYPE GetSite(REFIID riid, void** ppvSite) noexcept override
		{
			if (!ppvSite)
			{
				return E_POINTER;
			}
			*ppvSite = nullptr;
			if (!m_site)
			{
				return E_NOINTERFACE;
			}
			return m_site->QueryInterface(riid, ppvSite);
		}

	private:
		winrt::com_ptr<IUnknown> m_site;
		winrt::com_ptr<VisualTreeWatcher> m_watcher;
	};

	struct ClassFactory : winrt::implements<ClassFactory, IClassFactory, winrt::non_agile>
	{
		HRESULT STDMETHODCALLTYPE CreateInstance(IUnknown* outer, REFIID riid, void** ppv) noexcept override
		{
			try
			{
				if (!ppv)
				{
					return E_POINTER;
				}
				*ppv = nullptr;
				if (outer)
				{
					return CLASS_E_NOAGGREGATION;
				}
				auto instance = winrt::make_self<TAPSite>();
				winrt::com_ptr<IUnknown> unknown = instance.as<IUnknown>();
				return unknown->QueryInterface(riid, ppv);
			}
			catch (...)
			{
				return winrt::to_hresult();
			}
		}

		HRESULT STDMETHODCALLTYPE LockServer(BOOL lock) noexcept override
		{
			g_lockCount.fetch_add(lock ? 1 : -1);
			return S_OK;
		}
	};
}

extern "C" __declspec(dllexport) HRESULT __stdcall DllGetClassObject(REFCLSID rclsid, REFIID riid, void** ppv)
{
	LogLine("dll: DllGetClassObject");
	if (!ppv)
	{
		return E_POINTER;
	}
	*ppv = nullptr;
	if (rclsid != CLSID_MeloraTaskbarXaml)
	{
		return CLASS_E_CLASSNOTAVAILABLE;
	}
	if (riid != IID_IClassFactory)
	{
		return E_NOINTERFACE;
	}
	try
	{
		auto factory = winrt::make_self<ClassFactory>();
		return factory->QueryInterface(riid, ppv);
	}
	catch (...)
	{
		return winrt::to_hresult();
	}
}

extern "C" __declspec(dllexport) HRESULT __stdcall DllCanUnloadNow()
{
	return (g_lockCount.load() == 0 && g_objectCount.load() == 0) ? S_OK : S_FALSE;
}

BOOL WINAPI DllMain(HINSTANCE instance, DWORD reason, LPVOID)
{
	if (reason == DLL_PROCESS_ATTACH)
	{
		DisableThreadLibraryCalls(instance);
	}
	return TRUE;
}
