using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Melora.Diagnostics;
using Melora.Ipc;
using Melora.Launch;
using Melora.Localization;
using Melora.Platform;
using Melora.Platform.Shell;
using Melora.Ui.Mini;
using WinRT.Interop;
using Windows.Graphics;
using Windows.System;
using Windows.UI;

namespace Melora.Ui;

public sealed class MiniWindow : Window
{
	public const int Width = 620;

	public const int Height = 540;

	private bool minimised;

	private bool active;

	private long deactivatedAt = -10000L;

	private MiniShell? shell;

	private bool identity;

	private bool scaleFollowed;

	private List<(int X, int Y, int W, int H)> passthrough = new List<(int, int, int, int)>();

	private InputNonClientPointerSource? nonClient;

	private bool passthroughFailing;

	private static (int L, int T, int R, int B) frame;

	private const string ContentClass = "Microsoft.UI.Content.DesktopChildSiteBridge";

	private int opens;

	private const uint KeepPlace = 19u;

	public bool Shown { get; private set; }

	public bool OnScreen
	{
		get
		{
			if (Shown && Native.IsWindowVisible(Hwnd))
			{
				return !Native.IsIconic(Hwnd);
			}
			return false;
		}
	}

	private nint Hwnd => WindowNative.GetWindowHandle(this);

	internal MiniShell Shell
	{
		get
		{
			Prepare();
			return shell;
		}
	}

	public MiniWindow()
	{
		if (base.AppWindow.Presenter is OverlappedPresenter overlappedPresenter)
		{
			overlappedPresenter.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: true);
			overlappedPresenter.IsResizable = true;
			overlappedPresenter.IsMaximizable = true;
			overlappedPresenter.IsMinimizable = true;
			overlappedPresenter.IsAlwaysOnTop = false;
		}
		ExtendIntoTitleBar();
		base.AppWindow.IsShownInSwitchers = !Environment.GetCommandLineArgs().Any((string a) => a.StartsWith("--render-", StringComparison.Ordinal));
		base.Title = Strings.Get("App.Name");
		TakeIdentity();
		HoldMinimumSize();
		PerformanceBackdrop.Follow(this, () => App.State.Settings?.MiniTheme ?? "album");
		base.Activated += delegate(object _, WindowActivatedEventArgs e)
		{
			bool flag = e.WindowActivationState != WindowActivationState.Deactivated;
			if (active && !flag)
			{
				deactivatedAt = Environment.TickCount64;
			}
			active = flag;
			FollowMinimised();
			if (flag && OnScreen)
			{
				TakeFocus();
			}
		};
		base.AppWindow.Changed += delegate(AppWindow _, AppWindowChangedEventArgs e)
		{
			if (e.DidPositionChange || e.DidSizeChange || e.DidVisibilityChange || e.DidPresenterChange)
			{
				FollowMinimised();
			}
			if (e.DidSizeChange || e.DidPresenterChange || e.DidVisibilityChange)
			{
				FollowCaption();
			}
		};
		base.AppWindow.Closing += delegate(AppWindow _, AppWindowClosingEventArgs e)
		{
			e.Cancel = true;
			Hide();
		};
	}

	private void ExtendIntoTitleBar()
	{
		if (!AppWindowTitleBar.IsCustomizationSupported())
		{
			Log.Warn("mini: Windows can't extend the content into the title bar here; its own title bar stays above the page");
			return;
		}
		base.ExtendsContentIntoTitleBar = true;
		base.AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
		CaptionColours(dark: true);
	}

	private void CaptionColours(bool dark)
	{
		if (AppWindowTitleBar.IsCustomizationSupported())
		{
			AppWindowTitleBar titleBar = base.AppWindow.TitleBar;
			titleBar.ButtonBackgroundColor = Colors.Transparent;
			titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
			titleBar.ButtonForegroundColor = (dark ? Ink(byte.MaxValue) : Ink(26));
			titleBar.ButtonHoverForegroundColor = (dark ? Ink(byte.MaxValue) : Ink(26));
			titleBar.ButtonHoverBackgroundColor = Wash(dark ? 0.0605 : 0.0373);
			titleBar.ButtonPressedForegroundColor = (dark ? Ink(200) : Ink(94));
			titleBar.ButtonPressedBackgroundColor = Wash(dark ? 0.0419 : 0.0241);
			titleBar.ButtonInactiveForegroundColor = (dark ? Ink(113) : Ink(155));
		}
		static Color Ink(byte v)
		{
			return ColorHelper.FromArgb(byte.MaxValue, v, v, v);
		}
		Color Wash(double a)
		{
			if (!dark)
			{
				return Look.Black(a);
			}
			return Look.White(a);
		}
	}

	private void TakeIdentity()
	{
		if (Environment.GetCommandLineArgs().Any((string a) => a.StartsWith("--render-", StringComparison.Ordinal)))
		{
			return;
		}
		string text = Path.Combine(AppContext.BaseDirectory, "Assets", "Melora.ico");
		try
		{
			if (File.Exists(text))
			{
				base.AppWindow.SetIcon(text);
			}
		}
		catch (Exception ex)
		{
			Log.Warn("mini: no window icon (" + ex.GetType().Name + ")");
		}
		string text2 = Path.Combine(AppContext.BaseDirectory, "Melora.exe");
		if (!File.Exists(text2))
		{
			Log.Info("mini: no Melora.exe beside MeloraUi.exe; the window keeps MeloraUi's taskbar identity");
		}
		else
		{
			identity = WindowAppId.Set(Hwnd, "\"" + text2 + "\"", Strings.Get("App.Name"), text2 + ",0");
		}
	}

	public void ForgetIdentity()
	{
		if (identity)
		{
			identity = false;
			WindowAppId.Clear(Hwnd);
		}
	}

	public void Prepare()
	{
		if (shell != null)
		{
			return;
		}
		MiniShell made = new MiniShell();
		shell = made;
		base.Content = made;
		Startup.Mark("content");
		made.IsTabStop = true;
		made.UseSystemFocusVisuals = false;
		made.KeyDown += delegate(object _, KeyRoutedEventArgs e)
		{
			if (OnScreen)
			{
				if (e.Key == VirtualKey.Escape)
				{
					e.Handled = true;
					if (!made.SearchEscape() && !made.GoBack())
					{
						Hide();
					}
				}
				else if (e.Key == VirtualKey.Back && !(e.OriginalSource is TextBox) && made.GoBack())
				{
					e.Handled = true;
				}
				else if (!(e.OriginalSource is TextBox) && made.ScrollByKey(e.Key))
				{
					e.Handled = true;
				}
			}
		};
		made.CloseAsked += delegate
		{
			if (OnScreen)
			{
				Hide();
			}
		};
		made.LookChanged += CaptionColours;
		CaptionColours(made.Dark);
		if (AppWindowTitleBar.IsCustomizationSupported())
		{
			SetTitleBar(made.TitleBarRow);
		}
		made.CaptionChanged += FollowCaption;
		made.Loaded += delegate
		{
			XamlRoot xamlRoot = made.XamlRoot;
			if ((object)xamlRoot != null && !scaleFollowed)
			{
				scaleFollowed = true;
				xamlRoot.Changed += delegate
				{
					FollowCaption();
				};
			}
			FollowCaption();
		};
	}

	private void FollowCaption()
	{
		XamlRoot xamlRoot = shell?.XamlRoot;
		if ((object)xamlRoot == null || base.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized })
		{
			return;
		}
		double rasterizationScale = xamlRoot.RasterizationScale;
		AppWindowTitleBar titleBar = base.AppWindow.TitleBar;
		var (num, num2) = MiniAppWindow.TitleRow(titleBar.Height, titleBar.RightInset, rasterizationScale);
		shell.FitTitleRow((double)num / rasterizationScale, (double)num2 / rasterizationScale);
		if (base.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Restored })
		{
			(int, int, int, int)? tuple2 = MeasureFrame(Hwnd);
			if (tuple2.HasValue)
			{
				(int, int, int, int) valueOrDefault = tuple2.GetValueOrDefault();
				frame = valueOrDefault;
			}
		}
		List<(int, int, int, int)> list = (shell.CaptionFree ? MiniAppWindow.KeptRects(base.AppWindow.ClientSize.Width, num, num2, shell.TitleKept(), rasterizationScale) : MiniAppWindow.CaptionRects(base.AppWindow.ClientSize.Width, num, num2, Array.Empty<(double, double, double, double)>(), rasterizationScale));
		if (list.SequenceEqual<(int, int, int, int)>(passthrough))
		{
			return;
		}
		try
		{
			if ((object)nonClient == null)
			{
				nonClient = InputNonClientPointerSource.GetForWindowId(base.AppWindow.Id);
			}
			if (list.Count == 0)
			{
				nonClient.ClearRegionRects(NonClientRegionKind.Passthrough);
			}
			else
			{
				nonClient.SetRegionRects(NonClientRegionKind.Passthrough, list.Select<(int, int, int, int), RectInt32>(((int X, int Y, int W, int H) r) => new RectInt32(r.X, r.Y, r.W, r.H)).ToArray());
			}
			passthrough = list;
			if (passthroughFailing)
			{
				Log.Info("mini: Windows took the title bar's passthrough (the tour, a way back) again");
			}
			passthroughFailing = false;
		}
		catch (Exception ex)
		{
			if (!passthroughFailing)
			{
				Log.Warn($"mini: Windows took no change of the title bar's passthrough (the tour, a way back) ({ex.GetType().Name}: {ex.Message})");
			}
			passthroughFailing = true;
		}
	}

	private unsafe void HoldMinimumSize()
	{
		try
		{
			if (!Native.SetWindowSubclass(Hwnd, (delegate* unmanaged<nint, uint, nint, nint, nuint, nuint, nint>)(&MinimumSizeHook), 1u, 0u))
			{
				Log.Warn("mini: Windows took no subclass for the window's least size; it can be made smaller than its pages");
			}
		}
		catch (Exception ex)
		{
			Log.Warn("mini: no least size for the window (" + ex.GetType().Name + ")");
		}
	}

	[UnmanagedCallersOnly]
	private unsafe static nint MinimumSizeHook(nint hwnd, uint msg, nint wParam, nint lParam, nuint id, nuint data)
	{
		nint result = Native.DefSubclassProc(hwnd, msg, wParam, lParam);
		if (msg == 36 && lParam != 0)
		{
			try
			{
				LeastSize(hwnd, (Native.MINMAXINFO*)lParam);
			}
			catch (Exception)
			{
			}
		}
		return result;
	}

	private unsafe static void LeastSize(nint hwnd, Native.MINMAXINFO* info)
	{
		Native.MONITORINFOEX mi = new Native.MONITORINFOEX
		{
			cbSize = sizeof(Native.MONITORINFOEX)
		};
		if (Native.GetMonitorInfo(Native.MonitorFromWindow(hwnd, 2u), ref mi))
		{
			uint dpiForWindow = Native.GetDpiForWindow(hwnd);
			(int W, int H) tuple = MiniAppWindow.MinimumClient(mi.rcWork.Left, mi.rcWork.Top, mi.rcWork.Right, mi.rcWork.Bottom, (dpiForWindow != 0) ? ((double)dpiForWindow / 96.0) : 1.0);
			int item = tuple.W;
			int item2 = tuple.H;
			info->ptMinTrackSize.X = Math.Max(info->ptMinTrackSize.X, item + frame.L + frame.R);
			info->ptMinTrackSize.Y = Math.Max(info->ptMinTrackSize.Y, item2 + frame.T + frame.B);
		}
	}

	private static (int L, int T, int R, int B)? MeasureFrame(nint hwnd)
	{
		if (Native.IsIconic(hwnd) || Native.IsZoomed(hwnd))
		{
			return null;
		}
		if (Native.GetWindowRect(hwnd, out var r))
		{
			Native.RECT? rECT = ContentRect(hwnd);
			if (rECT.HasValue)
			{
				Native.RECT valueOrDefault = rECT.GetValueOrDefault();
				return (valueOrDefault.Left - r.Left, valueOrDefault.Top - r.Top, r.Right - valueOrDefault.Right, r.Bottom - valueOrDefault.Bottom);
			}
		}
		return null;
	}

	internal static Native.RECT? ContentRect(nint hwnd)
	{
		if (!Native.GetClientRect(hwnd, out var r) || r.Width <= 0 || r.Height <= 0)
		{
			return null;
		}
		Native.POINT p = default(Native.POINT);
		if (!Native.ClientToScreen(hwnd, ref p))
		{
			return null;
		}
		Native.RECT rECT = new Native.RECT
		{
			Left = p.X,
			Top = p.Y,
			Right = p.X + r.Width,
			Bottom = p.Y + r.Height
		};
		nint? num = ContentWindow(hwnd);
		if (num.HasValue)
		{
			nint valueOrDefault = num.GetValueOrDefault();
			if (Native.GetWindowRect(valueOrDefault, out var r2))
			{
				return (r2.Width > 0 && r2.Height > 0 && r2.Left >= rECT.Left && r2.Top >= rECT.Top && r2.Right <= rECT.Right && r2.Bottom <= rECT.Bottom) ? r2 : rECT;
			}
		}
		return rECT;
	}

	internal unsafe static nint? ContentWindow(nint hwnd)
	{
		char* ptr = stackalloc char[64];
		for (nint window = Native.GetWindow(hwnd, 5u); window != 0; window = Native.GetWindow(window, 2u))
		{
			int className = GetClassName(window, ptr, 64);
			if (new ReadOnlySpan<char>(ptr, Math.Max(0, className)).SequenceEqual("Microsoft.UI.Content.DesktopChildSiteBridge".AsSpan()))
			{
				return window;
			}
		}
		return null;
	}

	[DllImport("user32.dll", EntryPoint = "GetClassNameW", ExactSpelling = true)]
	private unsafe static extern int GetClassName(nint hwnd, char* name, int max);

	public void Toggle(Action? drawn = null)
	{
		Reopen(toggle: true, drawn);
	}

	public void Open(Action? drawn = null)
	{
		Reopen(toggle: false, drawn);
	}

	private void Reopen(bool toggle, Action? drawn)
	{
		FollowMinimised();
		if (Shown && !OnScreen && !minimised)
		{
			if (toggle)
			{
				Hide();
			}
			return;
		}
		switch (MiniAppWindow.Decide(MiniAppWindow.StateOf(Shown, minimised, active, Environment.TickCount64 - deactivatedAt), toggle, MiniAppWindow.CodeOnRestore(App.State.Licence?.Status)))
		{
		case MiniOpenStep.Close:
			Hide();
			break;
		case MiniOpenStep.Code:
			CodeInstead();
			break;
		case MiniOpenStep.Restore:
			if (base.AppWindow.Presenter is OverlappedPresenter overlappedPresenter)
			{
				overlappedPresenter.Restore(activateWindow: true);
			}
			FollowMinimised();
			Front(drawn);
			break;
		case MiniOpenStep.Front:
			Front(drawn);
			break;
		default:
			Show(drawn);
			break;
		}
	}

	private void Show(Action? drawn)
	{
		Prepare();
		if (!OnScreen && !shell.Taking.IsCompleted)
		{
			Shown = true;
			OpenWhenTaken(++opens, drawn);
		}
		else
		{
			OpenNow(drawn);
		}
	}

	private async Task OpenWhenTaken(int open, Action? drawn)
	{
		await Task.WhenAny(shell.Taking, Task.Delay(150));
		if (open == opens && Shown)
		{
			OpenNow(drawn);
		}
	}

	private void OpenNow(Action? drawn)
	{
		bool onScreen = OnScreen;
		OverlappedPresenter overlappedPresenter;
		bool flag;
		if (!onScreen)
		{
			overlappedPresenter = base.AppWindow.Presenter as OverlappedPresenter;
			if ((object)overlappedPresenter != null)
			{
				OverlappedPresenterState state = overlappedPresenter.State;
				if ((uint)state <= 1u)
				{
					flag = true;
					goto IL_002f;
				}
			}
			flag = false;
			goto IL_002f;
		}
		goto IL_0046;
		IL_0046:
		Shown = true;
		ComeForward();
		TakeFocus(!onScreen);
		shell.Seen(shown: true);
		if (drawn != null)
		{
			Startup.NextFrame(drawn);
		}
		Startup.WatchFirstFrame("mini");
		return;
		IL_002f:
		if (flag)
		{
			overlappedPresenter.Restore(activateWindow: false);
		}
		minimised = false;
		Place();
		goto IL_0046;
	}

	private void Front(Action? drawn)
	{
		ComeForward();
		TakeFocus();
		if (OnScreen)
		{
			shell?.Seen(shown: true);
		}
		if (drawn != null)
		{
			Startup.NextFrame(drawn);
		}
	}

	private void FollowMinimised()
	{
		if (!Shown)
		{
			return;
		}
		bool flag = base.AppWindow.Presenter is OverlappedPresenter overlappedPresenter && overlappedPresenter.State == OverlappedPresenterState.Minimized;
		if (flag == minimised)
		{
			return;
		}
		minimised = flag;
		if (flag)
		{
			shell?.Seen(shown: false);
		}
		else if (MiniAppWindow.CodeOnRestore(App.State.Licence?.Status))
		{
			base.DispatcherQueue.TryEnqueue(delegate
			{
				if (Shown && !minimised)
				{
					CodeInstead();
				}
			});
		}
		else
		{
			shell?.Seen(shown: true);
			TakeFocus(opening: true);
		}
	}

	private void CodeInstead()
	{
		Hide();
		((App)Application.Current).Send(new UiMessage
		{
			Type = "command",
			Name = "open",
			Text = "code"
		});
	}

	private void ComeForward()
	{
		base.AppWindow.Show(activateWindow: true);
		Activate();
		nint hwnd = Hwnd;
		if (Native.GetForegroundWindow() != hwnd)
		{
			Native.SetForegroundWindow(hwnd);
		}
		nint foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow != hwnd)
		{
			string text = "mini: Windows kept " + Native.ProcessNameOf(foregroundWindow) + " in front (no foreground right left); ";
			if (!Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0, 19u))
			{
				int lastSystemError = Marshal.GetLastSystemError();
				Unpin(hwnd);
				Log.Info(text + $"couldn't raise it either (Windows' error {lastSystemError})");
			}
			else if (Unpin(hwnd))
			{
				Log.Info(text + "raised over it, without the keyboard");
			}
			else
			{
				Log.Warn(text + $"raised over it, but Windows didn't take its always-on-top off again (Windows' error {Marshal.GetLastSystemError()}); trying again in a moment");
				UnpinLater(hwnd, 5);
			}
		}
	}

	private static bool Topmost(nint hwnd)
	{
		return (Native.GetWindowLongPtr(hwnd, -20) & 8) != 0;
	}

	private static bool Unpin(nint hwnd)
	{
		for (int i = 0; i < 3; i++)
		{
			if (!Topmost(hwnd))
			{
				break;
			}
			Native.SetWindowPos(hwnd, Native.HWND_NOTOPMOST, 0, 0, 0, 0, 19u);
		}
		return !Topmost(hwnd);
	}

	private void UnpinLater(nint hwnd, int tries)
	{
		Microsoft.UI.Dispatching.DispatcherQueueTimer timer = base.DispatcherQueue.CreateTimer();
		timer.Interval = TimeSpan.FromMilliseconds(250L);
		timer.IsRepeating = true;
		int left = tries;
		timer.Tick += delegate
		{
			if (Unpin(hwnd))
			{
				timer.Stop();
				Log.Info("mini: its always-on-top is off again");
			}
			else if (--left <= 0)
			{
				timer.Stop();
				Log.Warn($"mini: Windows still keeps it always on top (Windows' error {Marshal.GetLastSystemError()}); it's taken off when the window closes");
			}
		};
		timer.Start();
	}

	internal void OpenOffScreen()
	{
		Prepare();
		base.AppWindow.Move(new PointInt32(-32000, -32000));
		uint dpiForWindow = Native.GetDpiForWindow(Hwnd);
		Native.RECT work = Monitors.Primary().Work;
		PlaceOn(-32000, -32000, -32000 + work.Width, -32000 + work.Height, (dpiForWindow != 0) ? ((double)dpiForWindow / 96.0) : 1.0);
		base.AppWindow.Show(activateWindow: false);
		Shown = true;
		shell.Seen(shown: true);
	}

	internal void PoseOpeningFocus()
	{
		TakeFocus(opening: true);
	}

	private void TakeFocus(bool opening = false)
	{
		if (shell == null)
		{
			return;
		}
		if (!opening)
		{
			XamlRoot xamlRoot = shell.XamlRoot;
			if ((object)xamlRoot != null && FocusManager.GetFocusedElement(xamlRoot) is DependencyObject dependencyObject && dependencyObject != shell && IsInside(dependencyObject))
			{
				return;
			}
		}
		shell.Focus(FocusState.Programmatic);
	}

	private bool IsInside(DependencyObject e)
	{
		DependencyObject dependencyObject = e;
		while (dependencyObject != null)
		{
			if (dependencyObject == shell)
			{
				return true;
			}
			dependencyObject = VisualTreeHelper.GetParent(dependencyObject);
		}
		return false;
	}

	public void Hide()
	{
		opens++;
		Shown = false;
		minimised = false;
		base.AppWindow.Hide();
		ForgetPointer(Hwnd);
		if (Topmost(Hwnd) && !Unpin(Hwnd))
		{
			Log.Warn("mini: closed, but Windows still keeps it always on top");
		}
		shell?.Seen(shown: false);
		((App)Application.Current).WindowClosed();
	}

	private static void ForgetPointer(nint hwnd)
	{
		for (nint window = Native.GetWindow(hwnd, 5u); window != 0; window = Native.GetWindow(window, 2u))
		{
			Native.PostMessage(window, 674u, 0, 0);
			Native.PostMessage(window, 675u, 0, 0);
		}
	}

	private void Place()
	{
		MonitorInfo monitorInfo = Monitors.UnderCursor();
		double scale = ((monitorInfo.Scale > 0.0) ? monitorInfo.Scale : (base.Content?.XamlRoot?.RasterizationScale ?? 1.0));
		PlaceOn(monitorInfo.Work.Left, monitorInfo.Work.Top, monitorInfo.Work.Right, monitorInfo.Work.Bottom, scale);
	}

	private void PlaceOn(int left, int top, int right, int bottom, double scale)
	{
		(int, int, int, int) client = MiniAppWindow.Centred(left, top, right, bottom, scale);
		base.AppWindow.Move(new PointInt32(client.Item1, client.Item2));
		for (int i = 0; i < 2; i++)
		{
			(int, int, int, int)? tuple = MeasureFrame(Hwnd);
			if (tuple.HasValue)
			{
				(int, int, int, int) valueOrDefault = tuple.GetValueOrDefault();
				frame = valueOrDefault;
			}
			var (x, y, width, height) = MiniAppWindow.Framed(client, frame.L, frame.T, frame.R, frame.B);
			base.AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
			Native.RECT? rECT = ContentRect(Hwnd);
			if (rECT.HasValue)
			{
				Native.RECT valueOrDefault2 = rECT.GetValueOrDefault();
				if (valueOrDefault2.Width == client.Item3 && valueOrDefault2.Height == client.Item4)
				{
					break;
				}
				continue;
			}
			break;
		}
	}
}
