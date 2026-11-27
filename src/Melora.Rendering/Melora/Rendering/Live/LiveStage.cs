using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;
using Melora.Live;
using Melora.Rendering.Lyrics;
using Melora.Settings;
using SharpGen.Runtime;
using Vortice.DXGI;
using Vortice.Direct3D11;
using WinRT;
using Windows.UI.Composition;

namespace Melora.Rendering.Live;

public sealed class LiveStage : IDisposable
{
	private readonly Func<LiveLevels> levels;

	private readonly Action<LiveStage> ready;

	private readonly Action<LiveStage, LiveStageEnd> ended;

	private readonly Thread thread;

	private readonly AutoResetEvent poke = new AutoResetEvent(initialState: false);

	private readonly LyricsStage.FrameTimer timer = new LyricsStage.FrameTimer();

	private readonly object gate = new object();

	private int wantedWidth;

	private int wantedHeight;

	private bool visible;

	private bool closing;

	private bool lowPower;

	private bool paletteNew;

	private LiveSceneKind wantedKind;

	private float reaction = 1f;

	private float speed = 1f;

	private LivePalette palette = LivePalette.Plain;

	private bool gone;

	private bool adaptersChanged;

	private LiveGpu? gpu;

	private LiveFilm? film;

	private IDXGISwapChain1? swapChain;

	private nint frameReady;

	private IDXGIFactory7? adapterFactory;

	private int adapterCookie;

	private AutoResetEvent? adapterEvent;

	private RegisteredWaitHandle? adapterWait;

	private int width;

	private int height;

	private LiveScene? scene;

	private LiveSceneKind kind;

	private bool failing;

	private bool trimmed = true;

	private bool software;

	private int presented;

	private long cpuTicks;

	private const SwapChainFlags Flags = SwapChainFlags.FrameLatencyWaitableObject;

	private const int ReadyTimeoutMs = 100;

	private static readonly Guid CompositorIid = new Guid("B403CA50-7F8C-4E83-985F-CC45060036D8");

	public bool Software => Volatile.Read(in software);

	public bool Visible
	{
		get
		{
			lock (gate)
			{
				return visible;
			}
		}
		set
		{
			lock (gate)
			{
				visible = value;
				Poke();
			}
		}
	}

	public bool LowPower
	{
		set
		{
			lock (gate)
			{
				lowPower = value;
			}
		}
	}

	public int Presented => Volatile.Read(in presented);

	public TimeSpan Cpu => TimeSpan.FromTicks(Volatile.Read(in cpuTicks));

	private bool Closing
	{
		get
		{
			lock (gate)
			{
				return closing;
			}
		}
	}

	public LiveStage(Func<LiveLevels> levels, int monitorWidth, int monitorHeight, Action<LiveStage> ready, Action<LiveStage, LiveStageEnd> ended)
	{
		this.levels = levels;
		this.ready = ready;
		this.ended = ended;
		(int, int) tuple = Performance.LiveCapped(monitorWidth, monitorHeight);
		wantedWidth = tuple.Item1;
		wantedHeight = tuple.Item2;
		thread = new Thread(Run)
		{
			IsBackground = true,
			Name = "Melora live wallpaper"
		};
		thread.Start();
	}

	public CompositionSurfaceBrush? Brush(Compositor compositor)
	{
		nint surface;
		lock (gate)
		{
			if (gone || closing || swapChain == null)
			{
				return null;
			}
			CastExtensions.As<ICompositorInterop>(compositor).CreateCompositionSurfaceForSwapChain(swapChain.NativePointer, out surface);
		}
		try
		{
			CompositionSurfaceBrush compositionSurfaceBrush = SurfaceBrush(compositor, surface);
			compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
			return compositionSurfaceBrush;
		}
		finally
		{
			Marshal.Release(surface);
		}
	}

	public static void Drop(CompositionSurfaceBrush? brush)
	{
		if (brush == null)
		{
			return;
		}
		try
		{
			brush.Surface = null;
		}
		catch (Exception ex) when (((ex is ObjectDisposedException || ex is COMException) ? 1 : 0) != 0)
		{
		}
		try
		{
			brush.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
	}

	private unsafe static CompositionSurfaceBrush SurfaceBrush(Compositor compositor, nint surface)
	{
		Marshal.ThrowExceptionForHR(Marshal.QueryInterface(((IWinRTObject)compositor).NativeObject.ThisPtr, in CompositorIid, out var ppv));
		try
		{
			nint num = default(nint);
			Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)(*(IntPtr*)((nint)(*(IntPtr*)ppv) + (nint)24 * (nint)sizeof(nint))))(ppv, surface, &num));
			try
			{
				return CompositionSurfaceBrush.FromAbi(num);
			}
			finally
			{
				Marshal.Release(num);
			}
		}
		finally
		{
			Marshal.Release(ppv);
		}
	}

	public void Resize(int monitorWidth, int monitorHeight)
	{
		var (num, num2) = Performance.LiveCapped(monitorWidth, monitorHeight);
		lock (gate)
		{
			wantedWidth = num;
			wantedHeight = num2;
			Poke();
		}
	}

	public void Set(LiveSceneKind kind, double reaction, double speed)
	{
		lock (gate)
		{
			wantedKind = kind;
			this.reaction = (float)LiveCatalog.Reaction(reaction);
			this.speed = (float)LiveCatalog.Speed(speed);
			Poke();
		}
	}

	public void SetPalette(LivePalette p)
	{
		lock (gate)
		{
			palette = p;
			paletteNew = true;
		}
	}

	private void Poke()
	{
		if (!gone)
		{
			poke.Set();
		}
	}

	private void Run()
	{
		LiveStageEnd? liveStageEnd;
		try
		{
			liveStageEnd = Make();
			if (!liveStageEnd.HasValue && !Closing)
			{
				liveStageEnd = Frames();
			}
		}
		catch (Exception e)
		{
			Log.Error("live wallpaper: the stage stopped", e);
			liveStageEnd = LiveStageEnd.Failed;
		}
		finally
		{
			Release();
		}
		if (!liveStageEnd.HasValue)
		{
			return;
		}
		LiveStageEnd valueOrDefault = liveStageEnd.GetValueOrDefault();
		if (!Closing)
		{
			try
			{
				ended(this, valueOrDefault);
			}
			catch (Exception e2)
			{
				Log.Error("live wallpaper: stopped", e2);
			}
		}
	}

	private LiveStageEnd? Make()
	{
		try
		{
			gpu = new LiveGpu();
		}
		catch (SharpGenException ex) when (ex.ResultCode == Vortice.DXGI.ResultCode.Unsupported)
		{
			Log.Warn("live wallpaper: the graphics chip can't do Direct3D 11 (feature level 11); no live wallpaper here");
			return LiveStageEnd.Unsupported;
		}
		catch (Exception e)
		{
			Log.Error("live wallpaper: no graphics device", e);
			return LiveStageEnd.Failed;
		}
		try
		{
			Volatile.Write(ref software, gpu.Software);
			film = new LiveFilm(gpu);
			lock (gate)
			{
				int num = wantedWidth;
				int num2 = wantedHeight;
				width = num;
				height = num2;
			}
			using IDXGIDevice iDXGIDevice = gpu.Device.QueryInterface<IDXGIDevice>();
			using IDXGIAdapter iDXGIAdapter = iDXGIDevice.GetAdapter();
			using IDXGIFactory2 iDXGIFactory = iDXGIAdapter.GetParent<IDXGIFactory2>();
			SwapChainDescription1 desc = new SwapChainDescription1((uint)width, (uint)height, Format.B8G8R8A8_UNorm, stereo: false, Usage.RenderTargetOutput, 2u, Scaling.Stretch, SwapEffect.FlipSequential, AlphaMode.Premultiplied, SwapChainFlags.FrameLatencyWaitableObject);
			swapChain = iDXGIFactory.CreateSwapChainForComposition(gpu.Device, desc);
			using (IDXGISwapChain2 iDXGISwapChain = swapChain.QueryInterfaceOrNull<IDXGISwapChain2>())
			{
				if (iDXGISwapChain != null)
				{
					iDXGISwapChain.MaximumFrameLatency = 1u;
					frameReady = iDXGISwapChain.FrameLatencyWaitableObject;
				}
			}
			if (gpu.Software)
			{
				Log.Warn("live wallpaper: drawn by the processor (" + gpu.AdapterName + "): 15 frames a second, half the pixels");
				WatchAdapters(iDXGIFactory);
			}
		}
		catch (Exception e2)
		{
			Log.Error("live wallpaper: the stage couldn't be made", e2);
			return LiveStageEnd.Failed;
		}
		if (Closing)
		{
			return null;
		}
		try
		{
			ready(this);
		}
		catch (Exception e3)
		{
			Log.Error("live wallpaper: ready", e3);
		}
		return null;
	}

	private void WatchAdapters(IDXGIFactory2 factory)
	{
		adapterFactory = factory.QueryInterfaceOrNull<IDXGIFactory7>();
		if (adapterFactory == null)
		{
			return;
		}
		try
		{
			adapterEvent = new AutoResetEvent(initialState: false);
			adapterCookie = adapterFactory.RegisterAdaptersChangedEvent(adapterEvent.SafeWaitHandle.DangerousGetHandle());
			adapterWait = ThreadPool.RegisterWaitForSingleObject(adapterEvent, delegate
			{
				lock (gate)
				{
					adaptersChanged = true;
					Poke();
				}
			}, null, -1, executeOnlyOnce: true);
		}
		catch (Exception ex)
		{
			Log.Warn("live wallpaper: adapter changes not watched (" + ex.Message + ")");
			adapterFactory.Dispose();
			adapterFactory = null;
		}
	}

	private LiveStageEnd? Frames()
	{
		LiveGpu liveGpu = gpu;
		LiveFilm liveFilm = film;
		IDXGISwapChain1 iDXGISwapChain = swapChain;
		long frequency = Stopwatch.Frequency;
		long num = 0L;
		long ideal = 0L;
		long? num2 = null;
		DisplayClock.Refresh? refresh = null;
		long num3 = 0L;
		bool flag = false;
		bool flag2 = false;
		while (true)
		{
			if (num2.HasValue)
			{
				long valueOrDefault = num2.GetValueOrDefault();
				if (valueOrDefault > Stopwatch.GetTimestamp())
				{
					timer.Wait(valueOrDefault, poke);
				}
			}
			else
			{
				poke.WaitOne();
			}
			LivePalette? livePalette = null;
			bool flag3;
			bool onBattery;
			int num4;
			int num5;
			LiveSceneKind liveSceneKind;
			float num6;
			float num7;
			lock (gate)
			{
				if (closing)
				{
					return null;
				}
				if (adaptersChanged)
				{
					return LiveStageEnd.AdaptersChanged;
				}
				flag3 = visible;
				onBattery = lowPower;
				num4 = wantedWidth;
				num5 = wantedHeight;
				liveSceneKind = wantedKind;
				num6 = reaction;
				num7 = speed;
				if (paletteNew)
				{
					livePalette = palette;
					paletteNew = false;
				}
			}
			if (!flag3)
			{
				if (!trimmed)
				{
					liveFilm.Trim();
					liveGpu.Context.ClearState();
					liveGpu.Context.Flush();
					trimmed = true;
				}
				num = 0L;
				ideal = 0L;
				num2 = null;
				continue;
			}
			if (num2.HasValue)
			{
				long valueOrDefault2 = num2.GetValueOrDefault();
				if (Stopwatch.GetTimestamp() < valueOrDefault2 - frequency / 2000)
				{
					if (!livePalette.HasValue)
					{
						continue;
					}
					LivePalette valueOrDefault3 = livePalette.GetValueOrDefault();
					lock (gate)
					{
						if (!paletteNew)
						{
							palette = valueOrDefault3;
							paletteNew = true;
						}
					}
					continue;
				}
			}
			if (!flag || Stopwatch.GetTimestamp() - num3 > frequency)
			{
				refresh = DisplayClock.Read();
				num3 = Stopwatch.GetTimestamp();
				flag = true;
			}
			long num8 = (long)Math.Round((refresh?.Period ?? (1.0 / 60.0)) * (double)frequency);
			try
			{
				if (num4 != width || num5 != height)
				{
					iDXGISwapChain.ResizeBuffers(2u, (uint)num4, (uint)num5, Format.B8G8R8A8_UNorm, SwapChainFlags.FrameLatencyWaitableObject).CheckError();
					width = num4;
					height = num5;
				}
				if (scene == null || liveSceneKind != kind)
				{
					scene?.Dispose();
					scene = null;
					LiveScene liveScene = (scene = LiveScenes.Make(liveSceneKind, liveGpu));
					kind = liveSceneKind;
					if (Closing)
					{
						return null;
					}
					liveScene.SetPalette(livePalette ?? CurrentPalette());
					livePalette = null;
				}
				if (livePalette.HasValue)
				{
					LivePalette valueOrDefault4 = livePalette.GetValueOrDefault();
					scene.SetPalette(valueOrDefault4);
				}
				PerformanceBudget performanceBudget = (software ? Performance.LiveSoftware : Performance.Current);
				int num9 = performanceBudget.LiveFrameRate(onBattery);
				if (frameReady != 0 && !flag2)
				{
					flag2 = WaitForSingleObject(frameReady, 100) == 0;
				}
				long timestamp = Stopwatch.GetTimestamp();
				long num10 = refresh?.NextAfter(timestamp) ?? timestamp;
				float dt = ((num == 0L) ? (1f / (float)num9) : ((float)Math.Clamp((double)(num10 - num) / (double)frequency, 0.0, 0.1)));
				num = num10;
				scene.Reaction = num6;
				scene.Speed = num7;
				scene.Step(levels(), dt);
				var (drawWidth, drawHeight) = performanceBudget.LiveDrawSize(width, height, scene.Look.RenderScale);
				using (ID3D11Texture2D resource = iDXGISwapChain.GetBuffer<ID3D11Texture2D>(0u))
				{
					using ID3D11RenderTargetView target = liveGpu.Device.CreateRenderTargetView(resource);
					liveFilm.Frame(scene, target, width, height, drawWidth, drawHeight, performanceBudget.LiveSamples);
				}
				trimmed = false;
				if (Closing)
				{
					return null;
				}
				Result hr = iDXGISwapChain.Present(1u, PresentFlags.None);
				flag2 = false;
				if (Lost(hr))
				{
					return LiveStageEnd.Lost;
				}
				Interlocked.Increment(ref presented);
				if (GetThreadTimes(GetCurrentThread(), out var _, out var _, out var kernel, out var user))
				{
					Volatile.Write(ref cpuTicks, kernel + user);
				}
				failing = false;
				long num11 = frequency / num9;
				if (refresh.HasValue)
				{
					(long Refreshes, long NextIdeal) tuple2 = LivePacing.Next(num10, ideal, num8, num11);
					long item = tuple2.Refreshes;
					ideal = tuple2.NextIdeal;
					num2 = num10 + (item - 1) * num8 + num8 / 8;
				}
				else
				{
					num2 = timestamp + num11;
				}
			}
			catch (Exception ex)
			{
				num2 = null;
				if (Lost((ex is SharpGenException ex2) ? ex2.ResultCode : default(Result)))
				{
					return LiveStageEnd.Lost;
				}
				if (!failing)
				{
					Log.Error("live wallpaper frame", ex);
				}
				failing = true;
			}
		}
	}

	private LivePalette CurrentPalette()
	{
		lock (gate)
		{
			return palette;
		}
	}

	private bool Lost(Result hr)
	{
		if (hr != Vortice.DXGI.ResultCode.DeviceRemoved && hr != Vortice.DXGI.ResultCode.DeviceReset && !gpu.Removed)
		{
			return false;
		}
		Log.Warn($"live wallpaper: the graphics device was lost (0x{hr.Code:X8})");
		return true;
	}

	private void Release()
	{
		lock (gate)
		{
			gone = true;
		}
		Quietly(delegate
		{
			adapterWait?.Unregister(null);
		});
		Quietly(delegate
		{
			if (adapterFactory != null && adapterCookie != 0)
			{
				adapterFactory.UnregisterAdaptersChangedEvent(adapterCookie);
			}
		});
		Quietly(delegate
		{
			adapterFactory?.Dispose();
		});
		Quietly(delegate
		{
			adapterEvent?.Dispose();
		});
		Quietly(delegate
		{
			scene?.Dispose();
		});
		Quietly(delegate
		{
			film?.Dispose();
		});
		Quietly(delegate
		{
			if (frameReady != 0)
			{
				CloseHandle(frameReady);
			}
		});
		Quietly(delegate
		{
			swapChain?.Dispose();
		});
		Quietly(delegate
		{
			gpu?.Dispose();
		});
		Quietly(timer.Dispose);
		Quietly(poke.Dispose);
		scene = null;
		film = null;
		swapChain = null;
		gpu = null;
		frameReady = 0;
	}

	private static void Quietly(Action a)
	{
		try
		{
			a();
		}
		catch (Exception ex)
		{
			Log.Warn("live wallpaper: letting go: " + ex.Message);
		}
	}

	public void Dispose()
	{
		lock (gate)
		{
			if (!closing)
			{
				closing = true;
				Poke();
			}
		}
	}

	[DllImport("kernel32.dll")]
	private static extern uint WaitForSingleObject(nint handle, int ms);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(nint handle);

	[DllImport("kernel32.dll")]
	private static extern nint GetCurrentThread();

	[DllImport("kernel32.dll")]
	private static extern bool GetThreadTimes(nint thread, out long creation, out long exit, out long kernel, out long user);
}
