using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Melora.Animation;
using Melora.Audio;
using Melora.Diagnostics;
using Melora.Hardware;
using Melora.Island;
using Melora.Localization;
using Melora.Media;
using Melora.Mirror;
using Melora.Platform;
using Melora.Platform.Camera;
using Melora.Platform.Hardware;
using Melora.Platform.Input;
using Melora.Platform.Lock;
using Melora.Platform.M9;
using Melora.Platform.Shell;
using Melora.Rendering;
using Melora.Rendering.M9;
using Windows.System;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.App;

public sealed class IslandWindow : NativeWindow
{
	private struct TOOLINFOW
	{
		public uint cbSize;

		public uint uFlags;

		public nint hwnd;

		public nuint uId;

		public Native.RECT rect;

		public nint hinst;

		public nint lpszText;

		public nint lParam;

		public nint lpReserved;
	}

	private struct INITCOMMONCONTROLSEX
	{
		public uint dwSize;

		public uint dwICC;
	}

	private enum Drag
	{
		None,
		Scrub,
		Volume,
		App,
		CoverPress,
		Cover,
		FilePress,
		Alarm
	}

	private CircleClicks? circleClicks;

	private DispatcherQueueTimer? circleWait;

	private readonly HardwareSampler hardware = new HardwareSampler();

	private int hardwareRun;

	private nint tip;

	private bool tipAdded;

	private const uint TTS_ALWAYSTIP = 1u;

	private const uint TTS_NOPREFIX = 2u;

	private const uint TTF_SUBCLASS = 16u;

	private const uint ICC_WIN95_CLASSES = 255u;

	private const uint TTM_SETMAXTIPWIDTH = 1048u;

	private const uint TTM_ADDTOOLW = 1074u;

	private const uint TTM_DELTOOLW = 1075u;

	private const uint TTM_NEWTOOLRECTW = 1076u;

	private const uint TTM_UPDATETIPTEXTW = 1081u;

	private static readonly uint TOOLINFOW_V2_SIZE = (uint)Marshal.OffsetOf<TOOLINFOW>("lpReserved");

	private const string ClassName = "Melora.Island";

	private static readonly float WinW = (float)Melora.Island.Island.WindowRoom.Width;

	private static readonly float WinH = (float)Melora.Island.Island.WindowRoom.Height;

	private readonly Graphics graphics;

	private readonly Fonts fonts;

	private readonly IslandState state;

	private readonly Stopwatch clock = Stopwatch.StartNew();

	private readonly DispatcherQueue queue;

	private readonly DispatcherQueueTimer peekTimer;

	private readonly DispatcherQueueTimer closeTimer;

	private readonly DispatcherQueueTimer settleTimer;

	private readonly DispatcherQueueTimer secondTimer;

	private readonly DispatcherQueueTimer pickedTimer;

	private DesktopWindowTarget? target;

	private ContainerVisual? root;

	private IslandVisual? island;

	private IslandView? view;

	private NotchGeometry geometry;

	private MonitorInfo monitor;

	private IslandMode mode;

	private bool tracking;

	private bool visible;

	private bool shown;

	private bool fullScreen;

	private (double l, double r, double b) region;

	private Hit? pressed;

	private Drag dragging;

	private readonly IslandPress press = new IslandPress();

	private string dragApp = "";

	private double dragLevel;

	private string? pressedOutput;

	private double lastX;

	private double lastY;

	private Track? track;

	private Artwork? artwork;

	private IDisposable? fullScreenWatch;

	public Action? OnPlayPause;

	public Action? OnNext;

	public Action? OnPrevious;

	public Action? OnTitle;

	public Action? OnCoverChanged;

	public Action<double>? OnSeek;

	public Action<string>? OnPickOutput;

	public Action<double>? OnSetVolume;

	public Action<string, double>? OnSetAppVolume;

	public Action<string>? Seen;

	public Action<Native.POINT>? OnCoverDropped;

	private CoverDrag? coverDrag;

	private (int X, int Y) coverPress;

	private Rect coverFrom;

	private (int X, int Y) pointerPx;

	private readonly DispatcherQueueTimer heldTimer;

	private readonly DispatcherQueueTimer tapTimer;

	private (int X, int Y) origin;

	private long lastTap;

	private readonly SecondClick secondClick = new SecondClick();

	private uint pressTime;

	private bool clickThrough;

	private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	private string? saidUnder;

	private bool draggingOut;

	private Size? tabHold;

	private bool placing;

	private (double Scale, NotchGeometry Geometry) builtFor;

	private (bool Glass, double Tint) look;

	private bool hostBackdrop;

	private bool hostBackdropRefused;

	private Artwork? appIcon;

	private Size followerSize;

	private bool wasOpen;

	private bool away;

	private MousePressHook? elsewhere;

	private const double VolumePerNotch = 1.0 / 30.0;

	private const uint WM_CAPTURECHANGED = 533u;

	private FileDrop? fileDrop;

	private DispatcherQueueTimer? fileDragEnd;

	private string? pressedFile;

	private (int X, int Y) filePress;

	private string? lastFile;

	private long lastFileClick;

	private readonly PageSwipe swipe = new PageSwipe();

	private DispatcherQueueTimer? pageSlideEnd;

	private DispatcherQueueTimer? timerTick;

	private string typingInto = "";

	private const uint WM_CHAR = 258u;

	private const uint WM_KEYDOWN = 256u;

	private const uint WM_KILLFOCUS = 8u;

	private const uint MK_SHIFT = 4u;

	private readonly MirrorSwitch mirror = new MirrorSwitch();

	private MirrorCamera? camera;

	private Task cameraChain = Task.CompletedTask;

	private CameraAway? cameraAway;

	private MirrorPicture? mirrorPicture;

	private DispatcherQueueTimer? noAccessEnd;

	private DispatcherQueueHandler? frameToUi;

	private Action? drawFrame;

	private CameraFrameSink? frameSink;

	private long lastFrameAt;

	private const long FrameGap = 25L;

	private bool CircleShowing
	{
		get
		{
			if (visible && !Follower && mode == IslandMode.Big)
			{
				return state.BigTab == BigTab.Need;
			}
			return false;
		}
	}

	public IslandShapeChoice Shape { get; set; }

	public string MonitorChoice { get; set; } = "primary";

	public string Device => monitor?.Device ?? "";

	public IslandBody? BodyNow => island?.Body;

	public bool Follower { get; private set; }

	public Action<IslandWindow>? PointerCame { get; set; }

	public Action<Spring>? Applied { get; set; }

	private IslandMode StateMode
	{
		get
		{
			if (!Follower)
			{
				return state.Mode;
			}
			return state.ClosedMode;
		}
	}

	public bool HideInFullScreen { get; set; } = true;

	public Func<double, double> PositionAt { get; set; } = (double _) => 0.0;

	public bool Dragging => dragging != Drag.None;

	public bool Holding
	{
		get
		{
			if (!Dragging)
			{
				return draggingOut;
			}
			return true;
		}
	}

	private bool Untouchable
	{
		get
		{
			if (!(state.Headphones != null))
			{
				return state.Lock != LockIndicator.None;
			}
			return true;
		}
	}

	private double Now => clock.Elapsed.TotalSeconds;

	internal MonitorInfo? PlacedOn => monitor;

	public bool Visible => visible;

	public Action<IslandWindow>? Placed { get; set; }

	public Action? DragEnded { get; set; }

	public GlassLensSwitch? Lens { get; set; }

	public bool HiddenByFullScreen
	{
		get
		{
			if (fullScreen)
			{
				return HideInFullScreen;
			}
			return false;
		}
	}

	public Action? VisibilityChanged { get; set; }

	public Action? OnCaptionClicked { get; set; }

	public Action<string>? OnCommand { get; set; }

	private static double Seconds => (double)Environment.TickCount64 / 1000.0;

	public static event Action<nint>? Raised;

	private bool CircleCommand(string what)
	{
		if (!(what == "circle.tap"))
		{
			if (what == "circle.placed")
			{
				CircleTip();
				return true;
			}
			return what.StartsWith("circle.", StringComparison.Ordinal);
		}
		CircleTap();
		return true;
	}

	private void CircleTap()
	{
		if (circleClicks == null)
		{
			circleClicks = new CircleClicks(GetDoubleClickTime());
		}
		long tickCount = Environment.TickCount64;
		switch (circleClicks.Click(tickCount, view?.CircleTurning ?? false))
		{
		case CircleClick.Double:
			circleWait?.Stop();
			TurnCircle();
			return;
		case CircleClick.SingleThenWait:
			CircleSingle();
			break;
		}
		ArmCircleWait(tickCount);
	}

	private void ArmCircleWait(long now)
	{
		long? num = circleClicks?.Due;
		if (num.HasValue)
		{
			long valueOrDefault = num.GetValueOrDefault();
			if ((object)circleWait == null)
			{
				circleWait = OneShot(TimeSpan.FromMilliseconds(500L), delegate
				{
					CircleClicks? obj = circleClicks;
					if (obj != null && obj.Elapsed(Environment.TickCount64))
					{
						CircleSingle();
					}
					else
					{
						CircleClicks? obj2 = circleClicks;
						if (obj2 != null && obj2.Due.HasValue)
						{
							ArmCircleWait(Environment.TickCount64);
						}
					}
				});
			}
			circleWait.Stop();
			circleWait.Interval = TimeSpan.FromMilliseconds(Math.Max(1L, valueOrDefault - now));
			circleWait.Start();
		}
		else
		{
			circleWait?.Stop();
		}
	}

	private void CircleSingle()
	{
		if (view != null && CircleShowing && !view.CircleTurning)
		{
			if (state.Face == CircleFace.Mirror)
			{
				MirrorClick();
				return;
			}
			state.Readout = Readouts.Next(Readouts.Shown(state.Readout, state.Hardware), state.Hardware);
			view.CircleReadoutChanged();
			OnCommand?.Invoke("circle");
			CircleTipText();
		}
	}

	private void TurnCircle()
	{
		if (view != null && CircleShowing)
		{
			MirrorOff("the circle flipped");
			view.TurnCircle();
			OnCommand?.Invoke("circle");
			UpdateHardware();
			CircleTipText();
		}
	}

	private void CircleShown()
	{
		if (!CircleShowing)
		{
			circleClicks?.Cancel();
			circleWait?.Stop();
			CircleTip(remove: true);
			MirrorOff((visible && mode == IslandMode.Big) ? "another tab" : "the island closed");
		}
		UpdateHardware();
	}

	private void CircleGone()
	{
		circleWait?.Stop();
		MirrorGone();
		hardware.Dispose();
		if (tip != 0)
		{
			DestroyWindow(tip);
		}
		tip = 0;
	}

	private void UpdateHardware()
	{
		bool flag = CircleShowing && state.Face == CircleFace.Hardware;
		if (flag == hardware.Running)
		{
			return;
		}
		if (!flag)
		{
			hardware.Stop();
			hardwareRun++;
			state.Hardware = null;
			return;
		}
		int run = ++hardwareRun;
		hardware.Start(delegate(HardwareSnapshot snapshot, SampleCost _)
		{
			queue.TryEnqueue(delegate
			{
				Guard.Run("island: a hardware sample", delegate
				{
					if (run == hardwareRun && hardware.Running)
					{
						state.Hardware = snapshot;
						view?.CircleSample();
						CircleTipText();
					}
				});
			});
		});
	}

	private void CircleTip(bool remove = false)
	{
		if (!remove && CircleShowing)
		{
			Rect? rect = view?.CircleArea;
			if (rect.HasValue)
			{
				Rect valueOrDefault = rect.GetValueOrDefault();
				if (tip == 0)
				{
					INITCOMMONCONTROLSEX icc = new INITCOMMONCONTROLSEX
					{
						dwSize = 8u,
						dwICC = 255u
					};
					InitCommonControlsEx(ref icc);
					tip = Native.CreateWindowEx(8u, "tooltips_class32", "", 2147483651u, 0, 0, 0, 0, base.Handle, 0, 0, 0);
					if (tip == 0)
					{
						Log.Warn("island: the circle's tooltip couldn't be made");
						return;
					}
					SendMessageW(tip, 1048u, 0, 320);
				}
				Tool(tipAdded ? 1076u : 1074u, valueOrDefault);
				tipAdded = true;
				CircleTipText();
				return;
			}
		}
		if (tip != 0 && tipAdded)
		{
			Tool(1075u, null);
		}
		tipAdded = false;
	}

	private void CircleTipText()
	{
		if (tip != 0 && tipAdded)
		{
			Tool(1081u, null);
		}
	}

	private unsafe void Tool(uint message, Rect? area)
	{
		fixed (char* lpszText = CircleText.Tip(state.Face, Readouts.Shown(state.Readout, state.Hardware), state.Hardware, state.Mirror, state.MirrorTrouble))
		{
			TOOLINFOW tOOLINFOW = new TOOLINFOW
			{
				cbSize = TOOLINFOW_V2_SIZE,
				uFlags = 16u,
				hwnd = base.Handle,
				uId = 1u,
				lpszText = (nint)lpszText
			};
			if (area.HasValue)
			{
				Rect valueOrDefault = area.GetValueOrDefault();
				double scale = monitor.Scale;
				double num = (double)(WinW / 2f) - CurrentSize().Width / 2.0;
				tOOLINFOW.rect = new Native.RECT
				{
					Left = (int)Math.Floor((num + valueOrDefault.X) * scale),
					Top = (int)Math.Floor((geometry.Top + valueOrDefault.Y) * scale),
					Right = (int)Math.Ceiling((num + valueOrDefault.X + valueOrDefault.Width) * scale),
					Bottom = (int)Math.Ceiling((geometry.Top + valueOrDefault.Y + valueOrDefault.Height) * scale)
				};
			}
			SendMessageW(tip, message, 0, (nint)(&tOOLINFOW));
		}
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private unsafe static bool InitCommonControlsEx(ref INITCOMMONCONTROLSEX icc)
	{
		int num;
		fixed (INITCOMMONCONTROLSEX* _icc_native = &icc)
		{
			num = __PInvoke(_icc_native);
		}
		return num != 0;
		[DllImport("comctl32.dll", EntryPoint = "InitCommonControlsEx", ExactSpelling = true)]
		static extern unsafe int __PInvoke(INITCOMMONCONTROLSEX* __icc_native);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint SendMessageW(nint hwnd, uint msg, nint wParam, nint lParam);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool DestroyWindow(nint hwnd)
	{
		return __PInvoke(hwnd) != 0;
		[DllImport("user32.dll", EntryPoint = "DestroyWindow", ExactSpelling = true)]
		static extern int __PInvoke(nint __hwnd_native);
	}

	public IslandWindow(Graphics graphics, Fonts fonts, IslandState state)
	{
		IslandWindow islandWindow = this;
		this.graphics = graphics;
		this.fonts = fonts;
		this.state = state;
		queue = DispatcherQueue.GetForCurrentThread();
		peekTimer = OneShot(Melora.Island.Island.PeekDelay, delegate
		{
			if (!state.Hovered)
			{
				state.Hovered = true;
				islandWindow.Apply(Melora.Island.Island.Peek);
				islandWindow.Seen?.Invoke("hover");
			}
		});
		closeTimer = OneShot(Melora.Island.Island.CloseDelay, delegate
		{
			if ((state.Hovered || state.Open) && islandWindow.dragging == Drag.None && !state.NotesEditing)
			{
				IslandWindow islandWindow2 = islandWindow;
				IFormatProvider inv = Inv;
				DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(23, 2, inv);
				handler.AppendLiteral("the pointer left ");
				handler.AppendFormatted(islandWindow.closeTimer.Interval.TotalSeconds, "0.#");
				handler.AppendLiteral(" s ago");
				handler.AppendFormatted(islandWindow.PointerNow());
				islandWindow2.SayClosing(string.Create(inv, ref handler));
				state.Hovered = false;
				state.Open = false;
				state.ShowDevices = false;
				islandWindow.Apply(Melora.Island.Island.Close);
			}
		});
		settleTimer = OneShot(TimeSpan.FromSeconds(0.6), delegate
		{
			islandWindow.SetRegion(final: true);
		});
		pickedTimer = OneShot(TimeSpan.FromSeconds(0.35), delegate
		{
			if (state.ShowDevices && islandWindow.mode == IslandMode.Player)
			{
				state.ShowDevices = false;
				islandWindow.view?.DevicesChanged(animated: true);
				islandWindow.Apply(Melora.Island.Island.Ease);
			}
		});
		secondTimer = queue.CreateTimer();
		secondTimer.Interval = TimeSpan.FromSeconds(1L);
		secondTimer.Tick += delegate
		{
			Guard.Run("island: the time label", delegate
			{
				if (islandWindow.dragging != Drag.Scrub)
				{
					islandWindow.view?.UpdateProgress();
				}
			});
		};
		heldTimer = OneShot(TimeSpan.FromSeconds(5L), delegate
		{
			if (state.Open && !state.NotesEditing && islandWindow.dragging == Drag.None && !islandWindow.PointerOnIsland())
			{
				islandWindow.SayClosing("held open, and the pointer didn't come");
				state.Hovered = false;
				state.Open = false;
				state.ShowDevices = false;
				islandWindow.Apply(Melora.Island.Island.Close);
			}
		});
		tapTimer = OneShot(TimeSpan.FromSeconds(0.25), Toggle);
		Create("Melora.Island", 136839304u, 2147483648u, 0, 0, 1, 1);
		SetLayeredWindowAttributes(base.Handle, 0u, byte.MaxValue, 2u);
		fullScreenWatch = FullScreenWatch.Join(delegate
		{
			islandWindow.CheckFullScreen(frontChanged: true);
		}, delegate
		{
			islandWindow.CheckFullScreen(frontChanged: false);
		});
		StartFileDrop();
	}

	private DispatcherQueueTimer OneShot(TimeSpan after, Action tick)
	{
		DispatcherQueueTimer t = queue.CreateTimer();
		t.Interval = after;
		t.IsRepeating = false;
		t.Tick += delegate
		{
			t.Stop();
			Guard.Run("island timer", tick);
		};
		return t;
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern uint GetDoubleClickTime();

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern int GetMessageTime();

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern int GetSystemMetrics(int index);

	private double DoubleClickSlack()
	{
		return (double)Math.Max(GetSystemMetrics(36), GetSystemMetrics(37)) / 2.0 / (monitor?.Scale ?? 1.0);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool SetLayeredWindowAttributes(nint h, uint key, byte alpha, uint flags)
	{
		return __PInvoke(h, key, alpha, flags) != 0;
		[DllImport("user32.dll", EntryPoint = "SetLayeredWindowAttributes", ExactSpelling = true)]
		static extern int __PInvoke(nint __h_native, uint __key_native, byte __alpha_native, uint __flags_native);
	}

	private bool PointerOnIsland()
	{
		if (monitor == null || !Native.GetCursorPos(out var p))
		{
			return false;
		}
		double scale = monitor.Scale;
		double x = (double)(p.X - origin.X) / scale;
		double y = (double)(p.Y - origin.Y) / scale;
		if (!Within(PointerSize(), x, y))
		{
			Size? size = tabHold;
			if (size.HasValue)
			{
				Size valueOrDefault = size.GetValueOrDefault();
				return Within(valueOrDefault, x, y);
			}
			return false;
		}
		return true;
	}

	private void SayClosing(string why)
	{
		if (state.Open)
		{
			Log.Info($"island: closes, {why} ({mode})");
		}
	}

	private string PointerNow()
	{
		if (monitor == null || !Native.GetCursorPos(out var p))
		{
			return "";
		}
		double scale = monitor.Scale;
		double num = (double)(p.X - origin.X) / scale;
		double num2 = (double)(p.Y - origin.Y) / scale;
		int num3;
		if (!Within(PointerSize(), num, num2))
		{
			Size? size = tabHold;
			if (size.HasValue)
			{
				Size valueOrDefault = size.GetValueOrDefault();
				num3 = (Within(valueOrDefault, num, num2) ? 1 : 0);
			}
			else
			{
				num3 = 0;
			}
		}
		else
		{
			num3 = 1;
		}
		bool flag = (byte)num3 != 0;
		IFormatProvider inv = Inv;
		DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(12, 3, inv);
		handler.AppendLiteral(", now at ");
		handler.AppendFormatted(num, "0");
		handler.AppendLiteral(", ");
		handler.AppendFormatted(num2, "0");
		handler.AppendLiteral(" ");
		handler.AppendFormatted(flag ? "on the island" : "off it");
		return string.Create(inv, ref handler);
	}

	private unsafe static string WindowUnder(Native.POINT p)
	{
		nint num = LockNative.WindowFromPoint(p);
		if (num == 0)
		{
			return "no window";
		}
		char* ptr = stackalloc char[128];
		int classNameW = GetClassNameW(num, ptr, 128);
		return ((classNameW > 0) ? new string(ptr, 0, classNameW) : "a window") + " of " + Native.ProcessNameOf(num);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private unsafe static extern int GetClassNameW(nint hwnd, char* name, int max);

	private Size PointerSize()
	{
		Size result = CurrentSize();
		if (Follower || mode != IslandMode.Level || !state.Open)
		{
			return result;
		}
		Size size = CurrentSize(state.UnderPanel);
		return new Size(Math.Max(result.Width, size.Width), Math.Max(result.Height, size.Height));
	}

	private bool Within(Size s, double x, double y)
	{
		if (Math.Abs(x - (double)(WinW / 2f)) <= s.Width / 2.0 + 4.0 && y >= geometry.Top - 4.0)
		{
			return y <= geometry.Top + s.Height + 4.0;
		}
		return false;
	}

	private void EndTabHold()
	{
		if (tabHold.HasValue)
		{
			tabHold = null;
			if (monitor != null)
			{
				SetRegion(!settleTimer.IsRunning);
			}
		}
	}

	public void HoldOpen(TimeSpan seconds)
	{
		heldTimer.Stop();
		heldTimer.Interval = seconds;
		heldTimer.Start();
	}

	public void OpenForTour()
	{
		if (!state.BigStyle && !state.HasMusic)
		{
			return;
		}
		Track track = this.track;
		if ((object)track == null || !track.NotMusic)
		{
			if (!state.Open)
			{
				state.Hovered = true;
				state.Open = true;
				Apply(Melora.Island.Island.Open);
			}
			HoldOpen(TimeSpan.FromMinutes(10L));
		}
	}

	public void CloseForTour()
	{
		heldTimer.Stop();
		if (dragging == Drag.None && (state.Open || state.Hovered))
		{
			SayClosing("the tour went on");
			CloseFromOutside();
		}
	}

	public void HoldOpenOn(IslandPage page, TimeSpan seconds)
	{
		if (state.Open && state.Mode != IslandMode.Big && mode != IslandMode.Big)
		{
			TurnTo(page);
		}
		else if (!state.Open)
		{
			state.Hovered = true;
			state.Open = true;
			state.Page = page;
			Apply(Melora.Island.Island.Open);
		}
		else if (state.Mode != mode)
		{
			state.Page = page;
			Apply(Melora.Island.Island.Ease);
		}
		HoldOpen(seconds);
	}

	public void BringToFront()
	{
		Native.SetWindowPos(base.Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
	}

	public int[] SheetAnchor()
	{
		MonitorInfo monitorInfo = ((visible && monitor != null) ? monitor : Monitors.Pick(MonitorChoice));
		int num = (int)Math.Round(NotchGeometry.ClassicNotch.Width * monitorInfo.Scale);
		int num2 = (int)Math.Round(NotchGeometry.ClassicNotch.Height * monitorInfo.Scale);
		return new int[4]
		{
			monitorInfo.Bounds.Left + (monitorInfo.Bounds.Width - num) / 2,
			monitorInfo.Bounds.Top + monitorInfo.TopTaskbar,
			num,
			num2
		};
	}

	public void Move(bool fadeIn)
	{
		bool flag = visible;
		if (fadeIn)
		{
			visible = false;
		}
		Place(reuse: true);
		if (HiddenByFullScreen)
		{
			peekTimer.Stop();
			closeTimer.Stop();
			if (shown)
			{
				TakeOff();
			}
		}
		else if (fadeIn && flag)
		{
			SetVisible(show: true);
		}
	}

	public void Place()
	{
		Place(reuse: false);
	}

	private void Place(bool reuse)
	{
		placing = true;
		try
		{
			PlaceNow(reuse);
		}
		finally
		{
			placing = false;
		}
		Placed?.Invoke(this);
	}

	private void PlaceNow(bool reuse)
	{
		string device = Device;
		MonitorInfo monitorInfo = Monitors.Pick(MonitorChoice);
		double scale = monitorInfo.Scale;
		NotchGeometry notchGeometry = NotchGeometry.For((double)monitorInfo.Bounds.Width / scale, Shape, (double)monitorInfo.TopTaskbar / scale);
		int num2;
		if (reuse && root != null && island != null && view != null)
		{
			(double, NotchGeometry) tuple = builtFor;
			double num = scale;
			NotchGeometry notchGeometry2 = notchGeometry;
			if (tuple.Item1 == num && tuple.Item2 == notchGeometry2)
			{
				num2 = ((mode == StateMode) ? 1 : 0);
				goto IL_009c;
			}
		}
		num2 = 0;
		goto IL_009c;
		IL_009c:
		monitor = monitorInfo;
		geometry = notchGeometry with
		{
			Notch = notchGeometry.Notch with
			{
				X = (double)(WinW / 2f) - notchGeometry.Notch.Width / 2.0
			}
		};
		int num3 = (int)Math.Ceiling((double)WinW * scale);
		int cy = (int)Math.Ceiling(((double)WinH + geometry.Top) * scale);
		int num4 = monitor.Bounds.Left + (monitor.Bounds.Width - num3) / 2;
		origin = (X: num4, Y: monitor.Bounds.Top);
		if (num2 != 0)
		{
			root.StopAnimation("Opacity");
			root.Opacity = (visible ? 1 : 0);
			Native.SetWindowPos(base.Handle, Native.HWND_TOPMOST, num4, monitor.Bounds.Top, num3, cy, 16u);
			SetRegion(final: true);
			Log.Info($"island moved: {Shape} to {monitor.Device} ({monitor.Bounds.Width}x{monitor.Bounds.Height}, x{scale:0.##}), the same tree");
		}
		else
		{
			Native.SetWindowPos(base.Handle, Native.HWND_TOPMOST, num4, monitor.Bounds.Top, num3, cy, 16u);
			Build(scale);
			builtFor = (Scale: scale, Geometry: notchGeometry);
		}
		if (device.Length > 0 && !string.Equals(device, monitor.Device, StringComparison.OrdinalIgnoreCase))
		{
			FullScreenHere();
		}
	}

	private void Build(double scale)
	{
		mode = StateMode;
		Compositor compositor = graphics.Compositor;
		root = compositor.CreateContainerVisual();
		root.Scale = new Vector3((float)scale, (float)scale, 1f);
		root.Opacity = (visible ? 1 : 0);
		island = new IslandVisual(compositor, WinW, WinH + (float)geometry.Top, geometry, mode, (float)scale);
		island.SetLook(look.Glass, look.Tint);
		ApplyLens();
		Painter paint = new Painter(graphics, fonts)
		{
			Scale = (float)scale
		};
		view = new IslandView(island, paint, geometry, state, () => Now)
		{
			Glass = look.Glass,
			PositionAt = PositionAt,
			OnPlayPause = delegate
			{
				OnPlayPause?.Invoke();
			},
			OnNext = delegate
			{
				OnNext?.Invoke();
			},
			OnPrevious = delegate
			{
				OnPrevious?.Invoke();
			},
			OnTitle = delegate
			{
				OnTitle?.Invoke();
			},
			OnToggleCover = ToggleCover,
			OnCaption = CaptionClicked,
			OnToggleDevices = ToggleDevices
		};
		WireM9(view);
		view.SetArtwork(artwork);
		view.SetAppIcon(appIcon);
		view.SetTrack(track);
		island.Set(view.Targets(mode, CurrentSize()));
		view.ModeChanged(mode, animated: false);
		root.Children.InsertAtTop(island.Root);
		if (Follower)
		{
			followerSize = CurrentSize();
		}
		if ((object)target == null)
		{
			target = CompositionHost.Attach(compositor, base.Handle, root);
		}
		target.Root = root;
		SetRegion(final: true);
		Log.Info($"island placed: {Shape} on {monitor.Device} ({monitor.Bounds.Width}x{monitor.Bounds.Height}, x{scale:0.##}), mode {mode}");
	}

	private void FullScreenHere()
	{
		bool flag = Monitors.FullScreenInFront(monitor.Handle, monitor.Device);
		if (flag == fullScreen)
		{
			return;
		}
		fullScreen = flag;
		Log.Info(flag ? "a full-screen app is in front on the island's new monitor: it steps aside" : "no full screen on the island's new monitor");
		queue.TryEnqueue(delegate
		{
			Guard.Run("island: full screen on its new monitor", delegate
			{
				if (root != null)
				{
					VisibilityChanged?.Invoke();
				}
			});
		});
	}

	private void TakeOff()
	{
		Native.ShowWindow(base.Handle, 0);
		shown = false;
		IslandVisual.Shown();
	}

	public void SetLook(bool glass, double tint)
	{
		look = (Glass: glass, Tint: tint);
		island?.SetLook(glass, tint);
		ApplyLens();
		if (view != null)
		{
			view.Glass = glass;
		}
	}

	private void ApplyLens()
	{
		if (island == null)
		{
			return;
		}
		bool flag = look.Glass && (Lens?.On ?? false);
		if (flag && !hostBackdrop && !hostBackdropRefused)
		{
			hostBackdrop = Native.DwmSetWindowAttribute(base.Handle, 17, 1, 4) >= 0;
			hostBackdropRefused = !hostBackdrop;
			if (hostBackdropRefused)
			{
				Log.Warn("glass: Windows refused the host backdrop: no lens");
			}
		}
		Compositor c = graphics.Compositor;
		island.SetLens((flag && hostBackdrop) ? ((Func<CompositionBrush>)(() => c.CreateHostBackdropBrush())) : null);
	}

	public void SetTrack(Track? t)
	{
		bool num = t?.Video ?? false;
		bool flag = t?.NotMusic ?? false;
		bool flag2 = track?.Video ?? false;
		bool flag3 = track?.NotMusic ?? false;
		bool flag4 = num != flag2 || flag != flag3;
		Dictionary<string, double> before = ((flag4 && island != null && view != null) ? view.Targets(mode, CurrentSize()) : null);
		track = t;
		view?.SetTrack(t);
		if (before != null)
		{
			double value;
			Dictionary<string, double> dictionary = (from n in view.Targets(mode, CurrentSize())
				where !before.TryGetValue(n.Key, out value) || value != n.Value
				select n).ToDictionary();
			if (dictionary.Count > 0)
			{
				island.Animate(dictionary, Melora.Island.Island.Ease, Now);
			}
		}
		UpdateSecondTimer();
	}

	public void SetAppIcon(Artwork? icon)
	{
		appIcon = icon;
		view?.SetAppIcon(icon);
		if (island != null && view != null)
		{
			island.Set(view.Targets(mode, CurrentSize()));
		}
	}

	public void SetArtwork(Artwork? art)
	{
		artwork = art;
		view?.SetArtwork(art);
	}

	public void SetVisible(bool show, TimeSpan? duration = null)
	{
		show &= !fullScreen || !HideInFullScreen;
		if (show == visible || root == null)
		{
			return;
		}
		visible = show;
		if (show && !shown)
		{
			Native.ShowWindow(base.Handle, 4);
			shown = true;
			KeepOnTop();
			IslandVisual.Shown();
		}
		Compositor compositor = graphics.Compositor;
		CompositionScopedBatch compositionScopedBatch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = compositor.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, show ? 1 : 0);
		scalarKeyFrameAnimation.Duration = duration ?? Melora.Island.Island.FadeDuration;
		root.StartAnimation("Opacity", scalarKeyFrameAnimation);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			if (!visible && shown)
			{
				TakeOff();
			}
		};
		if (!show)
		{
			peekTimer.Stop();
			closeTimer.Stop();
			if (!Follower && (state.Hovered || state.Open))
			{
				state.Hovered = false;
				state.Open = false;
				state.ShowDevices = false;
				Apply(Melora.Island.Island.Close);
			}
		}
	}

	private void KeepOnTop()
	{
		if (shown && (!fullScreen || !HideInFullScreen) && base.Handle != 0)
		{
			Native.SetWindowPos(base.Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
			IslandWindow.Raised?.Invoke(base.Handle);
		}
	}

	private void CheckFullScreen(bool frontChanged)
	{
		bool flag = Monitors.FullScreenInFront(monitor?.Handle ?? 0, monitor?.Device);
		if (flag == fullScreen)
		{
			if (frontChanged)
			{
				KeepOnTop();
			}
			return;
		}
		fullScreen = flag;
		Log.Info(flag ? "a full-screen app is in front: the island steps aside" : "full screen ended");
		VisibilityChanged?.Invoke();
		if (!flag)
		{
			KeepOnTop();
		}
	}

	public void Apply(Spring spring)
	{
		if (island == null || view == null)
		{
			return;
		}
		if (Follower)
		{
			IslandMode closedMode = state.ClosedMode;
			if (closedMode != mode || !(CurrentSize(closedMode) == followerSize))
			{
				mode = closedMode;
				followerSize = CurrentSize();
				double num = island.Animate(view.Targets(mode, followerSize), spring, Now);
				view.ModeChanged(mode, animated: true);
				SetRegion(final: false);
				settleTimer.Stop();
				settleTimer.Interval = TimeSpan.FromSeconds(num + 0.02);
				settleTimer.Start();
			}
			return;
		}
		if (wasOpen != state.Open)
		{
			wasOpen = state.Open;
			away = false;
			saidUnder = null;
			secondClick.Cancel();
			if (!state.Open)
			{
				state.Page = IslandPage.Home;
				state.PageSlide = false;
				state.ForceHeadphones = false;
				state.LeyPeek = false;
				state.CompactPreview = false;
				heldTimer.Stop();
				view.ResetLey();
			}
			else
			{
				state.CalendarDay = DateTime.Today;
				queue.TryEnqueue(delegate
				{
					Guard.Run("island: opened", delegate
					{
						OnCommand?.Invoke("opened");
					});
				});
			}
		}
		IslandMode islandMode = mode;
		mode = state.Mode;
		if (mode != IslandMode.Big && !state.Paged)
		{
			tabHold = null;
		}
		ModeLeft(islandMode, mode);
		Size size = CurrentSize();
		double num2 = island.Animate(view.Targets(mode, size), spring, Now);
		view.ModeChanged(mode, animated: true);
		SetRegion(final: false);
		settleTimer.Stop();
		settleTimer.Interval = TimeSpan.FromSeconds(num2 + 0.02);
		settleTimer.Start();
		UpdateSecondTimer();
		WatchPresses();
		Applied?.Invoke(spring);
	}

	private void UpdateSecondTimer()
	{
		bool flag = visible && (mode == IslandMode.Player || (mode == IslandMode.Big && state.BigTab == BigTab.Need)) && (track?.Playing ?? false);
		if (flag && !secondTimer.IsRunning)
		{
			secondTimer.Start();
		}
		else if (!flag && secondTimer.IsRunning)
		{
			secondTimer.Stop();
		}
	}

	private Size CurrentSize()
	{
		return CurrentSize(mode);
	}

	private Size CurrentSize(IslandMode m)
	{
		return Melora.Island.Island.Size(geometry.NotchSize, m, state.PickerRows, state.BigTab, state.Bare, state.Scale, view?.CaptionRow() ?? 0.0);
	}

	public void Rescaled()
	{
		if (view != null)
		{
			view.RebuildLayer();
			view.RedrawCover();
			Apply(Melora.Island.Island.Ease);
		}
	}

	internal void StepDown()
	{
		if (!Follower)
		{
			peekTimer.Stop();
			closeTimer.Stop();
			heldTimer.Stop();
			tapTimer.Stop();
			pickedTimer.Stop();
			if (state.Hovered || state.Open || state.ShowDevices)
			{
				SayClosing("the pointer went to another monitor's island");
				state.Hovered = false;
				state.Open = false;
				state.ShowDevices = false;
				Apply(Melora.Island.Island.Close);
			}
			Follower = true;
			followerSize = CurrentSize();
			away = false;
			WatchPresses();
		}
	}

	internal void StepUp()
	{
		if (Follower)
		{
			Follower = false;
			wasOpen = state.Open;
			mode = state.Mode;
		}
	}

	internal void Follow()
	{
		Follower = true;
	}

	private void SetRegion(bool final)
	{
		if (Untouchable != clickThrough)
		{
			clickThrough = Untouchable;
			long num = Native.GetWindowLongPtr(base.Handle, -20);
			Native.SetWindowLongPtr(base.Handle, -20, (nint)(clickThrough ? (num | 0x20) : (num & -33)));
		}
		Size size = PointerSize();
		Size? size2 = tabHold;
		if (size2.HasValue)
		{
			Size valueOrDefault = size2.GetValueOrDefault();
			size = new Size(Math.Max(size.Width, valueOrDefault.Width), Math.Max(size.Height, valueOrDefault.Height));
		}
		double num2 = Math.Max(Melora.Island.Island.Flare(mode, geometry.HasNotch), 4.0);
		double num3 = (double)(WinW / 2f) - size.Width / 2.0 - num2;
		double num4 = (double)(WinW / 2f) + size.Width / 2.0 + num2;
		double num5 = geometry.Top + size.Height + 4.0;
		if (!final && region.r > 0.0)
		{
			double num6 = Math.Min(num3, region.l);
			double num7 = Math.Max(num4, region.r);
			num5 = Math.Max(num5, region.b);
			num4 = num7;
			num3 = num6;
		}
		region = (l: num3, r: num4, b: num5);
		double scale = monitor.Scale;
		Native.SetWindowRgn(base.Handle, Native.CreateRectRgn((int)Math.Floor(num3 * scale), 0, (int)Math.Ceiling(num4 * scale), (int)Math.Ceiling(num5 * scale)), redraw: true);
	}

	private (double x, double y) Body(double x, double y)
	{
		return (x: x - ((double)(WinW / 2f) - CurrentSize().Width / 2.0), y: y - geometry.Top);
	}

	private void Pointer(double? x, double y)
	{
		if (Untouchable && dragging == Drag.None)
		{
			peekTimer.Stop();
			if (!x.HasValue)
			{
				state.Hovered = false;
			}
			WatchPresses();
			return;
		}
		int num;
		if (x.HasValue)
		{
			double valueOrDefault = x.GetValueOrDefault();
			num = (Within(PointerSize(), valueOrDefault, y) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool flag = (byte)num != 0;
		if (flag)
		{
			EndTabHold();
		}
		int num2;
		if (x.HasValue)
		{
			double valueOrDefault2 = x.GetValueOrDefault();
			Size? size = tabHold;
			if (size.HasValue)
			{
				Size valueOrDefault3 = size.GetValueOrDefault();
				num2 = (Within(valueOrDefault3, valueOrDefault2, y) ? 1 : 0);
				goto IL_009b;
			}
		}
		num2 = 0;
		goto IL_009b;
		IL_009b:
		bool flag2 = (byte)num2 != 0;
		if (dragging != Drag.None || flag || flag2)
		{
			heldTimer.Stop();
			closeTimer.Stop();
			if (!state.Hovered && !peekTimer.IsRunning)
			{
				peekTimer.Start();
			}
			away = false;
		}
		else
		{
			peekTimer.Stop();
			if ((state.Hovered || state.Open) && !closeTimer.IsRunning)
			{
				closeTimer.Interval = Melora.Island.Island.CloseAfter(state.Open);
				closeTimer.Start();
			}
			away = state.Open;
		}
		WatchPresses();
	}

	private void WatchPresses()
	{
		bool flag = !Follower && OutsideClick.Watch(state.Open, away, Untouchable || !visible);
		if (flag == (elsewhere?.On ?? false))
		{
			return;
		}
		if (elsewhere == null)
		{
			elsewhere = new MousePressHook(delegate(int px, int py)
			{
				queue.TryEnqueue(delegate
				{
					Guard.Run("island: a click elsewhere", delegate
					{
						PressedElsewhere(px, py);
					});
				});
			});
		}
		elsewhere.On = flag;
	}

	private void PressedElsewhere(int px, int py)
	{
		if (monitor == null || Follower)
		{
			return;
		}
		double scale = monitor.Scale;
		double num = (double)(px - origin.X) / scale;
		double num2 = (double)(py - origin.Y) / scale;
		int num3;
		if ((!(num >= region.l) || !(num <= region.r) || !(num2 >= 0.0) || !(num2 <= region.b)) && !Within(PointerSize(), num, num2))
		{
			Size? size = tabHold;
			if (size.HasValue)
			{
				Size valueOrDefault = size.GetValueOrDefault();
				num3 = (Within(valueOrDefault, num, num2) ? 1 : 0);
			}
			else
			{
				num3 = 0;
			}
		}
		else
		{
			num3 = 1;
		}
		bool onIsland = (byte)num3 != 0;
		bool flag = dragging != Drag.None || state.FileDrag || (fileDrop?.Ignoring ?? false);
		OutsidePress outsidePress = OutsideClick.Judge(state.Open, onIsland, flag, state.NotesEditing, Untouchable || !visible);
		if (outsidePress != OutsidePress.Ignore)
		{
			IFormatProvider inv = Inv;
			DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(33, 3, inv);
			handler.AppendLiteral("a press at ");
			handler.AppendFormatted(num, "0");
			handler.AppendLiteral(", ");
			handler.AppendFormatted(num2, "0");
			handler.AppendLiteral(" off the island, on ");
			handler.AppendFormatted(WindowUnder(new Native.POINT
			{
				X = px,
				Y = py
			}));
			SayClosing(string.Create(inv, ref handler));
		}
		switch (outsidePress)
		{
		case OutsidePress.EndTypingAndClose:
			EndTyping();
			CloseFromOutside();
			break;
		case OutsidePress.Close:
			CloseFromOutside();
			break;
		}
	}

	private void CloseFromOutside()
	{
		closeTimer.Stop();
		peekTimer.Stop();
		state.Hovered = false;
		state.Open = false;
		state.ShowDevices = false;
		Apply(Melora.Island.Island.Close);
	}

	private void OpenPlayer()
	{
		if (state.BigStyle || state.HasMusic || state.HeadphonesFirst || state.WeatherFirst)
		{
			state.Hovered = true;
			state.Open = true;
			Apply(Melora.Island.Island.Open);
			Seen?.Invoke("open");
		}
	}

	private void ClosePlayer()
	{
		state.Open = false;
		state.ShowDevices = false;
		Apply(Melora.Island.Island.Close);
	}

	private void TapIsland()
	{
		if (!state.PinnedHeadphones || !state.HasMusic)
		{
			Toggle();
			return;
		}
		tapTimer.Stop();
		long tickCount = Environment.TickCount64;
		if (tickCount - lastTap <= GetDoubleClickTime())
		{
			lastTap = 0L;
			state.PinnedHeadphones = false;
			state.Open = false;
			state.ShowDevices = false;
			Apply(Melora.Island.Island.Ease);
		}
		else
		{
			lastTap = tickCount;
			tapTimer.Start();
		}
	}

	private void Toggle()
	{
		switch (mode)
		{
		case IslandMode.Caption:
			CaptionClicked();
			break;
		case IslandMode.Player:
		case IslandMode.HeadphonesOpen:
		case IslandMode.WeatherOpen:
		case IslandMode.TimerOpen:
		case IslandMode.NotesOpen:
			ClosePlayer();
			break;
		default:
			OpenPlayer();
			break;
		case IslandMode.Big:
		case IslandMode.Notice:
			break;
		}
	}

	private void ToggleCover()
	{
		state.BigVinyl = !state.BigVinyl;
		OnCoverChanged?.Invoke();
		view?.RebuildLayer();
		Apply(Melora.Island.Island.Ease);
	}

	public void SetAudio(IReadOnlyList<OutputDevice> outputs, string? current, double volume, IReadOnlyList<AppAudio> apps)
	{
		bool listChanged = !outputs.SequenceEqual(state.Outputs) || current != state.CurrentOutput || !apps.Select(Row).SequenceEqual(state.PickerApps.Select(Row));
		int pickerRows = state.PickerRows;
		state.Outputs = outputs;
		state.CurrentOutput = current;
		if (dragging != Drag.Volume)
		{
			state.OutputVolume = volume;
		}
		state.PickerApps = apps;
		if (view != null && mode == IslandMode.Player)
		{
			view.AudioChanged(listChanged);
			if (dragging == Drag.Volume)
			{
				view.DragVolume(dragging: true, dragLevel);
			}
			if (dragging == Drag.App)
			{
				view.DragApp(dragApp, dragLevel);
			}
			if (state.PickerRows != pickerRows)
			{
				Apply(Melora.Island.Island.Ease);
			}
		}
		static (string, string, string?) Row(AppAudio a)
		{
			return (a.Key, a.Name, a.IconPath);
		}
	}

	private void ToggleDevices()
	{
		pickedTimer.Stop();
		state.ShowDevices = !state.ShowDevices;
		view?.DevicesChanged(animated: true);
		Apply(Melora.Island.Island.Ease);
	}

	private void PickOutput(string id)
	{
		if (id != state.CurrentOutput)
		{
			OnPickOutput?.Invoke(id);
			state.CurrentOutput = id;
			view?.AudioChanged(listChanged: true);
		}
		pickedTimer.Stop();
		pickedTimer.Start();
	}

	private void SetVolume(double level)
	{
		level = Math.Clamp(level, 0.0, 1.0);
		state.OutputVolume = level;
		OnSetVolume?.Invoke(level);
	}

	private void Wheel(double notches)
	{
		if (LeyWheel(notches) || mode != IslandMode.Player || !state.ShowDevices || view == null || dragging != Drag.None)
		{
			return;
		}
		var (x, y) = Body(lastX, lastY);
		switch (view.HitTest(x, y)?.Name)
		{
		case "list":
			view.ScrollList(notches);
			break;
		case "volume":
		case "volume-row":
			if (state.HasVolume)
			{
				SetVolume(state.OutputVolume + notches * (1.0 / 30.0));
				view.DragVolume(dragging: false, state.OutputVolume);
			}
			break;
		}
	}

	private void CaptionClicked()
	{
		OnCaptionClicked?.Invoke();
	}

	private double ScrubFraction(double bodyX)
	{
		Rect? rect = view?.Hits.FirstOrDefault((Hit h) => h.Name == "scrub")?.Area;
		if (rect.HasValue)
		{
			Rect valueOrDefault = rect.GetValueOrDefault();
			return Math.Clamp((bodyX - valueOrDefault.X) / valueOrDefault.Width, 0.0, 1.0);
		}
		return 0.0;
	}

	private void TrackLeave()
	{
		if (!tracking)
		{
			Native.TRACKMOUSEEVENT e = new Native.TRACKMOUSEEVENT
			{
				cbSize = Marshal.SizeOf<Native.TRACKMOUSEEVENT>(),
				dwFlags = 2u,
				hwndTrack = base.Handle
			};
			tracking = Native.TrackMouseEvent(ref e);
		}
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		bool flag = Follower;
		if (flag)
		{
			bool flag2 = ((msg - 512 <= 2 || msg == 522 || msg == 526) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			PointerCame?.Invoke(this);
			if (Follower)
			{
				return 0;
			}
		}
		nint? num = M9Message(msg, wParam, lParam);
		if (num.HasValue)
		{
			return num.GetValueOrDefault();
		}
		double num2 = monitor?.Scale ?? 1.0;
		double num3 = (double)Native.LoWord(lParam) / num2;
		double num4 = (double)Native.HiWord(lParam) / num2;
		switch (msg)
		{
		case 33u:
			return 3;
		case 512u:
		{
			TrackLeave();
			double num5 = num3;
			double num6 = num4;
			lastX = num5;
			lastY = num6;
			pointerPx = (X: origin.X + Native.LoWord(lParam), Y: origin.Y + Native.HiWord(lParam));
			Pointer(num3, num4);
			LeyPointer(Body(num3, num4).x, Body(num3, num4).y);
			if (dragging == Drag.None && !Untouchable)
			{
				view?.HoverAt(Body(num3, num4).x, Body(num3, num4).y);
			}
			Drag drag = dragging;
			if ((uint)(drag - 4) <= 1u)
			{
				CoverMoved(Native.LoWord(lParam), Native.HiWord(lParam));
			}
			else if (dragging == Drag.FilePress)
			{
				FileMoved(Native.LoWord(lParam), Native.HiWord(lParam));
			}
			else
			{
				DragTo(Body(num3, num4).x);
			}
			return 0;
		}
		case 675u:
		{
			tracking = false;
			if (state.Open && dragging == Drag.None && PointerOnIsland() && Native.GetCursorPos(out var p))
			{
				string text4 = WindowUnder(p);
				if (text4 != saidUnder)
				{
					saidUnder = text4;
					Log.Info($"island: the pointer is on the open island, but {text4} has it ({mode})");
				}
			}
			if (dragging == Drag.None)
			{
				press.Lost();
			}
			Pointer(null, 0.0);
			LeyPointer(null, 0.0);
			view?.HoverAt(null, 0.0);
			return 0;
		}
		case 526u:
			LeyWheel((double)(-Native.HiWord(wParam)) / 120.0);
			return 0;
		case 513u:
		{
			if (Untouchable)
			{
				return 0;
			}
			TrackLeave();
			(double x, double y) tuple = Body(num3, num4);
			double item = tuple.x;
			double item2 = tuple.y;
			uint messageTime = (uint)GetMessageTime();
			string text = secondClick.Ignore(messageTime, item, item2);
			if (text != null)
			{
				Log.Info($"island: the second click of a double-click on {text} left alone ({mode})");
				press.Lost();
				pressed = null;
				return 0;
			}
			press.Pressed();
			pressTime = messageTime;
			pressed = view?.HitTest(item, item2);
			pressedOutput = null;
			Visual visual = pressed?.Pressed;
			if ((object)visual != null)
			{
				view.SetPressed(visual, pressed: true);
			}
			if (pressed?.Name == "scrub")
			{
				Track? obj = track;
				if ((object)obj == null || obj.Controls)
				{
					StartDrag(Drag.Scrub, item);
					goto IL_06a1;
				}
			}
			if (pressed?.Name == "volume" && state.HasVolume)
			{
				StartDrag(Drag.Volume, item);
			}
			else if (pressed?.Name == "alarm.volume")
			{
				StartDrag(Drag.Alarm, item);
			}
			else
			{
				if (pressed?.Name == "list")
				{
					(string, bool, double?)? tuple2 = view?.RowAt(item, item2);
					if (tuple2.HasValue)
					{
						(string, bool, double?) valueOrDefault = tuple2.GetValueOrDefault();
						if (valueOrDefault.Item2 && valueOrDefault.Item3.HasValue)
						{
							(dragApp, _, _) = valueOrDefault;
							StartDrag(Drag.App, item);
						}
						else if (!valueOrDefault.Item2)
						{
							(pressedOutput, _, _) = valueOrDefault;
						}
						goto IL_06a1;
					}
				}
				if (!PressFile(pressed, Native.LoWord(lParam), Native.HiWord(lParam)) && CoverCanLift(pressed))
				{
					dragging = Drag.CoverPress;
					coverPress = (X: Native.LoWord(lParam), Y: Native.HiWord(lParam));
					coverFrom = pressed.Area;
					Native.SetCapture(base.Handle);
				}
			}
			goto IL_06a1;
		}
		case 514u:
		{
			if (Untouchable && dragging == Drag.None)
			{
				press.Lost();
				return 0;
			}
			(double x, double y) tuple5 = Body(num3, num4);
			double item3 = tuple5.x;
			double item4 = tuple5.y;
			Hit hit = view?.HitTest(item3, item4);
			pointerPx = (X: origin.X + Native.LoWord(lParam), Y: origin.Y + Native.HiWord(lParam));
			Visual visual2 = pressed?.Pressed;
			if ((object)visual2 != null)
			{
				view.SetPressed(visual2, pressed: false);
			}
			bool flag3 = press.Released();
			if (dragging == Drag.FilePress)
			{
				FileReleased();
				pressed = null;
				return 0;
			}
			if (dragging == Drag.CoverPress)
			{
				dragging = Drag.None;
				Native.ReleaseCapture();
				DragEnded?.Invoke();
			}
			if (dragging == Drag.Cover)
			{
				EndDrag(item3);
				pressed = null;
				Pointer(num3, num4);
				return 0;
			}
			if (dragging != Drag.None)
			{
				EndDrag(item3);
				Pointer(num3, num4);
			}
			else if (flag3)
			{
				string text2 = pressed?.Name;
				if ((text2 == "list" || text2 == "volume") ? true : false)
				{
					string text3 = pressedOutput;
					if (text3 != null)
					{
						(string, bool, double?)? tuple2 = view?.RowAt(item3, item4);
						if (tuple2.HasValue)
						{
							(string, bool, double?) valueOrDefault2 = tuple2.GetValueOrDefault();
							if (!valueOrDefault2.Item2 && valueOrDefault2.Item1 == text3)
							{
								PickOutput(text3);
							}
						}
					}
				}
				else if (pressed != null && hit?.Name == pressed.Name)
				{
					if (SecondClick.Swaps(pressed.Name))
					{
						secondClick.Swapped(pressed.Name, pressTime, pressed.Area.Inflate(DoubleClickSlack()), GetDoubleClickTime());
					}
					if (pressed.Tap != null)
					{
						pressed.Tap();
					}
					else
					{
						TapIsland();
					}
				}
				else if (pressed == null && hit == null)
				{
					if (state.Open)
					{
						IFormatProvider inv = Inv;
						DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(37, 3, inv);
						handler.AppendLiteral("island: a click on no button at ");
						handler.AppendFormatted(item3, "0");
						handler.AppendLiteral(", ");
						handler.AppendFormatted(item4, "0");
						handler.AppendLiteral(" (");
						handler.AppendFormatted(mode);
						handler.AppendLiteral(")");
						Log.Info(string.Create(inv, ref handler));
					}
					TapIsland();
				}
				else if (state.Open)
				{
					Log.Info($"island: pressed on {pressed?.Name ?? "no button"}, let go on {hit?.Name ?? "no button"} ({mode}): no click");
				}
			}
			pressed = null;
			return 0;
		}
		case 533u:
			if (dragging != Drag.None && lParam != base.Handle)
			{
				EndDrag(Body(lastX, lastY).x, cancelled: true);
				return 0;
			}
			break;
		case 522u:
			Wheel((double)Native.HiWord(wParam) / 120.0);
			return 0;
		case 736u:
			{
				if (!placing)
				{
					Place();
				}
				return 0;
			}
			IL_06a1:
			return 0;
		}
		return null;
	}

	private void StartDrag(Drag what, double bodyX)
	{
		dragging = what;
		Native.SetCapture(base.Handle);
		DragTo(bodyX);
	}

	private void DragTo(double bodyX)
	{
		if (view != null)
		{
			switch (dragging)
			{
			case Drag.Scrub:
				view.UpdateProgress(ScrubFraction(bodyX));
				break;
			case Drag.Volume:
				dragLevel = view.VolumeAt(bodyX);
				view.DragVolume(dragging: true, dragLevel);
				SetVolume(dragLevel);
				break;
			case Drag.Alarm:
				state.AlarmVolume = view.AlarmVolumeAt(bodyX);
				view.DragAlarm(dragging: true, state.AlarmVolume);
				break;
			case Drag.App:
				dragLevel = view.AppLineAt(dragApp, bodyX) ?? dragLevel;
				view.DragApp(dragApp, dragLevel);
				OnSetAppVolume?.Invoke(dragApp, dragLevel);
				break;
			case Drag.CoverPress:
			case Drag.Cover:
			case Drag.FilePress:
				break;
			}
		}
	}

	private void EndDrag(double bodyX, bool cancelled = false)
	{
		Drag drag = dragging;
		dragging = Drag.None;
		Native.ReleaseCapture();
		switch (drag)
		{
		case Drag.Scrub:
			if (!cancelled)
			{
				OnSeek?.Invoke(ScrubFraction(bodyX) * Math.Max(track?.Duration ?? 0.0, 0.0));
			}
			view?.UpdateProgress();
			break;
		case Drag.Volume:
			view?.DragVolume(dragging: false, state.OutputVolume);
			break;
		case Drag.Cover:
			DropCover(cancelled);
			break;
		case Drag.Alarm:
			view?.DragAlarm(dragging: false, state.AlarmVolume);
			OnCommand?.Invoke("alarm.volume");
			break;
		}
		DragEnded?.Invoke();
	}

	private bool CoverCanLift(Hit? hit)
	{
		if (track != null && monitor != null)
		{
			if (!(hit?.Name == "cover") || mode != IslandMode.Player)
			{
				if (hit?.Name == "bigcover")
				{
					return mode == IslandMode.Big;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private void CoverMoved(int px, int py)
	{
		if (dragging == Drag.CoverPress)
		{
			double scale = monitor.Scale;
			if (CoverLift.IsDrag((double)(px - coverPress.X) / scale, (double)(py - coverPress.Y) / scale))
			{
				dragging = Drag.Cover;
				if (coverDrag == null)
				{
					coverDrag = new CoverDrag(graphics, queue)
					{
						OnLift = LiftCover
					};
				}
				coverDrag.Lift(artwork, ScreenRect(coverFrom), scale, origin.X + px, origin.Y + py);
			}
		}
		else
		{
			coverDrag?.PointerAt(origin.X + px, origin.Y + py);
		}
	}

	private void DropCover(bool cancelled)
	{
		if (coverDrag != null)
		{
			Size size = CurrentSize();
			Rect rect = ScreenRect(new Rect(0.0, 0.0, size.Width, size.Height));
			List<Rect> workAreas = (cancelled ? new List<Rect>() : (from m in Monitors.All()
				select new Rect(m.Work.Left, m.Work.Top, m.Work.Width, m.Work.Height)).ToList());
			if (coverDrag.Drop(pointerPx.X, pointerPx.Y, rect, workAreas))
			{
				OnCoverDropped?.Invoke(new Native.POINT
				{
					X = pointerPx.X,
					Y = pointerPx.Y
				});
				heldTimer.Stop();
				closeTimer.Stop();
				closeTimer.Interval = Melora.Island.Island.CloseAfter(open: false);
				closeTimer.Start();
			}
			if (cancelled)
			{
				Pointer(lastX, lastY);
			}
		}
	}

	private void LiftCover(bool lifted)
	{
		state.CoverLifted = lifted;
		if (island != null && view != null)
		{
			island.Set(new Dictionary<string, double> { ["ao"] = view.Targets(mode, CurrentSize())["ao"] });
			if (mode == IslandMode.Big)
			{
				view.RebuildLayer();
			}
		}
	}

	private Rect ScreenRect(Rect body)
	{
		double scale = monitor.Scale;
		double num = (double)(WinW / 2f) - CurrentSize().Width / 2.0;
		return new Rect((double)origin.X + (num + body.X) * scale, (double)origin.Y + (geometry.Top + body.Y) * scale, body.Width * scale, body.Height * scale);
	}

	public void Refresh()
	{
		view?.UpdateProgress();
	}

	public void RedrawLayer()
	{
		view?.RebuildLayer();
	}

	public void UpdateHud()
	{
		IslandView? islandView = view;
		if (islandView == null || !islandView.UpdateHud())
		{
			view?.RebuildLayer();
		}
	}

	public override void Dispose()
	{
		fullScreenWatch?.Dispose();
		fullScreenWatch = null;
		DispatcherQueueTimer[] array = new DispatcherQueueTimer[7] { peekTimer, closeTimer, settleTimer, secondTimer, pickedTimer, heldTimer, tapTimer };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Stop();
		}
		timerTick?.Stop();
		pageSlideEnd?.Stop();
		CircleGone();
		StopFileDrop();
		coverDrag?.Dispose();
		elsewhere?.Dispose();
		elsewhere = null;
		try
		{
			root?.Dispose();
			target?.Dispose();
		}
		catch (Exception ex)
		{
			Log.Warn("island: letting go of its visuals: " + ex.Message);
		}
		root = null;
		target = null;
		island = null;
		view = null;
		base.Dispose();
	}

	private void StartFileDrop()
	{
		fileDrop = new FileDrop(base.Handle)
		{
			Entered = delegate((int X, int Y) p)
			{
				bool taken = false;
				Guard.Run("ley: a drag came", delegate
				{
					taken = DragCame(p);
				});
				return taken;
			},
			Moved = delegate((int X, int Y) p)
			{
				Guard.Run("ley: a drag moved", delegate
				{
					DragMoved(p);
				});
			},
			Left = delegate
			{
				Guard.Run("ley: a drag left", DragWent);
			},
			Dropped = delegate(IReadOnlyList<string> paths, (int X, int Y) p)
			{
				Guard.Run("ley: a drop", delegate
				{
					Dropped(paths, p);
				});
			}
		};
	}

	private bool DragCame((int X, int Y) at)
	{
		if (!visible || Untouchable || state.ScreenLocked || state.Lock != LockIndicator.None || monitor == null)
		{
			return false;
		}
		if (Follower)
		{
			PointerCame?.Invoke(this);
			if (Follower)
			{
				return false;
			}
		}
		fileDragEnd?.Stop();
		if (!state.FileDrag)
		{
			EndTyping();
			state.FileDrag = true;
			state.BigTab = BigTab.Ley;
			state.Hovered = true;
			Log.Info("ley: a file came over the island");
			Apply(Melora.Island.Island.Open);
			view?.RebuildLayer();
			CircleShown();
		}
		DragMoved(at);
		return true;
	}

	private void DragMoved((int X, int Y) at)
	{
		if (!state.FileDrag || monitor == null)
		{
			return;
		}
		LeyZone leyZone = ZoneAt(at);
		if (leyZone != state.DropTarget)
		{
			state.DropTarget = leyZone;
			if (mode == IslandMode.Big)
			{
				view?.RebuildLayer();
			}
		}
	}

	private LeyZone ZoneAt((int X, int Y) at)
	{
		if (!((double)(at.X - origin.X) / monitor.Scale < (double)(WinW / 2f)))
		{
			return LeyZone.Share;
		}
		return LeyZone.Keep;
	}

	private void DragWent()
	{
		if (!state.FileDrag)
		{
			return;
		}
		if (state.DropTarget.HasValue)
		{
			state.DropTarget = null;
			if (mode == IslandMode.Big)
			{
				view?.RebuildLayer();
			}
		}
		if ((object)fileDragEnd == null)
		{
			fileDragEnd = OneShot(TimeSpan.FromSeconds(0.35), delegate
			{
				if (state.FileDrag)
				{
					state.FileDrag = false;
					state.DropTarget = null;
					if (!PointerOnIsland())
					{
						state.Hovered = false;
						state.Open = false;
					}
					Apply(Melora.Island.Island.Close);
					if (mode == IslandMode.Big)
					{
						view?.RebuildLayer();
					}
				}
			});
		}
		fileDragEnd.Stop();
		fileDragEnd.Start();
	}

	private void Dropped(IReadOnlyList<string> paths, (int X, int Y) at)
	{
		fileDragEnd?.Stop();
		LeyZone leyZone = ((monitor != null) ? ZoneAt(at) : LeyZone.Keep);
		Log.Info($"ley: {paths.Count} file(s) dropped on {((leyZone == LeyZone.Keep) ? "Keep Here" : "Share")}");
		if (leyZone == LeyZone.Keep)
		{
			state.Shelf?.Add(paths);
		}
		state.FileDrag = false;
		state.DropTarget = null;
		state.BigTab = BigTab.Ley;
		state.LeyPeek = !state.BigStyle;
		state.Hovered = true;
		state.Open = true;
		Apply(Melora.Island.Island.Open);
		view?.RebuildLayer();
		CircleShown();
		HoldOpen(TimeSpan.FromSeconds(3L));
		if (leyZone != LeyZone.Share)
		{
			return;
		}
		queue.TryEnqueue(delegate
		{
			Guard.Run("ley: share", delegate
			{
				Share(paths);
			});
		});
	}

	private void Share(IReadOnlyList<string> paths)
	{
		if (paths.Count != 0)
		{
			string title = ((paths.Count == 1) ? LeyShelf.NameOf(paths[0]) : Strings.Format("M9.Ley.Files", paths.Count));
			Native.SetForegroundWindow(base.Handle);
			ShellFiles.Share(base.Handle, paths, title);
		}
	}

	private bool LeyCommand(string what)
	{
		if (!(what == "ley.shareall"))
		{
			if (what == "ley.clear")
			{
				state.Shelf?.Clear();
				return true;
			}
			if (what.StartsWith("ley.remove.", StringComparison.Ordinal) && int.TryParse(what.Substring("ley.remove.".Length), out var result))
			{
				IReadOnlyList<string> leyFiles = state.LeyFiles;
				if (result >= 0 && result < leyFiles.Count)
				{
					state.Shelf?.Remove(leyFiles[result]);
				}
				return true;
			}
			return false;
		}
		Share(state.LeyFiles.ToList());
		return true;
	}

	public void LeyChanged()
	{
		if (mode == IslandMode.Big)
		{
			view?.RebuildLayer();
		}
	}

	private bool PressFile(Hit? hit, int px, int py)
	{
		if ((object)hit == null || !hit.Name.StartsWith("ley.file.", StringComparison.Ordinal) || !int.TryParse(hit.Name.Substring("ley.file.".Length), out var result))
		{
			return false;
		}
		IReadOnlyList<string> leyFiles = state.LeyFiles;
		if (result < 0 || result >= leyFiles.Count)
		{
			return false;
		}
		pressedFile = leyFiles[result];
		filePress = (X: px, Y: py);
		dragging = Drag.FilePress;
		Native.SetCapture(base.Handle);
		return true;
	}

	private void FileMoved(int px, int py)
	{
		string text = pressedFile;
		if (text == null || monitor == null)
		{
			return;
		}
		double scale = monitor.Scale;
		if (!CoverLift.IsDrag((double)(px - filePress.X) / scale, (double)(py - filePress.Y) / scale))
		{
			return;
		}
		dragging = Drag.None;
		pressedFile = null;
		press.Lost();
		Native.ReleaseCapture();
		if (fileDrop != null)
		{
			fileDrop.Ignoring = true;
		}
		Artwork artwork = LeyPictures.Of(text);
		draggingOut = true;
		try
		{
			nint handle = base.Handle;
			(int, int, byte[])? picture;
			if (artwork != null)
			{
				Artwork artwork2 = artwork;
				picture = (artwork2.Width, artwork2.Height, artwork2.Pixels);
			}
			else
			{
				picture = null;
			}
			ShellFiles.DragOut(handle, text, picture);
		}
		finally
		{
			draggingOut = false;
			if (fileDrop != null)
			{
				fileDrop.Ignoring = false;
			}
		}
		state.Shelf?.Refresh();
		DragEnded?.Invoke();
	}

	private void FileReleased()
	{
		dragging = Drag.None;
		Native.ReleaseCapture();
		DragEnded?.Invoke();
		string text = pressedFile;
		if (text != null)
		{
			pressedFile = null;
			long tickCount = Environment.TickCount64;
			if (text == lastFile && tickCount - lastFileClick <= GetDoubleClickTime())
			{
				lastFile = null;
				ShellFiles.Open(text);
			}
			else
			{
				lastFile = text;
				lastFileClick = tickCount;
			}
		}
	}

	private bool LeyWheel(double notches)
	{
		if (mode != IslandMode.Big || state.BigTab != BigTab.Ley || view == null)
		{
			return false;
		}
		var (x, y) = Body(lastX, lastY);
		return view.ScrollLey(x, y, notches);
	}

	private void LeyPointer(double? bx, double by)
	{
		if (mode == IslandMode.Big && state.BigTab == BigTab.Ley && !state.FileDrag)
		{
			view?.LeyPointer(bx, by);
		}
	}

	private void StopFileDrop()
	{
		fileDragEnd?.Stop();
		fileDrop?.Dispose();
		fileDrop = null;
	}

	private void WireM9(IslandView v)
	{
		v.OnM9 = Do;
		v.OnToggleStyle = ToggleStyle;
		v.Hour24 = WeatherPlatform.Hour24;
		v.LeyPicture = LeyPictures.Of;
	}

	private void ToggleStyle()
	{
		bool flag = mode == IslandMode.WeatherOpen;
		Size before = CurrentSize();
		if (state.CompactPreview)
		{
			state.CompactPreview = false;
		}
		else
		{
			state.BigStyle = !state.BigStyle;
		}
		state.ShowDevices = false;
		state.ForceHeadphones = false;
		EndTyping();
		if (state.BigStyle)
		{
			state.BigTab = BigTab.Need;
		}
		if (state.BigStyle && flag)
		{
			state.Widget = BigWidget.Weather;
		}
		state.Hovered = true;
		state.Open = true;
		tabHold = Melora.Island.Island.TabHold(before, CurrentSize(state.Mode));
		Apply(Melora.Island.Island.Open);
		OnCommand?.Invoke("style");
	}

	private void TurnPage(int steps)
	{
		if (state.Open && !state.BigShown && state.Paged)
		{
			IslandPage? islandPage = state.PageAfter(steps);
			if (islandPage.HasValue)
			{
				IslandPage valueOrDefault = islandPage.GetValueOrDefault();
				Slide(valueOrDefault, steps > 0);
			}
		}
	}

	private void PickAlarm(string? sound)
	{
		if (sound != null && state.AlarmSoundsHere.Contains<string>(sound))
		{
			state.AlarmSound = sound;
			Redraw();
			OnCommand?.Invoke("alarm.sound");
		}
	}

	private void TurnToFirst()
	{
		if (state.Open && !state.BigShown && state.Paged && state.Page != state.Pages[0])
		{
			Slide(state.Pages[0], onward: false);
		}
	}

	private void TurnTo(IslandPage page)
	{
		if (state.Page != page)
		{
			List<IslandPage> list = state.Pages.ToList();
			Slide(page, Math.Max(0, list.IndexOf(page)) > Math.Max(0, list.IndexOf(state.Page)));
		}
	}

	private void Slide(IslandPage to, bool onward)
	{
		EndTyping();
		state.PageOnward = onward;
		state.PageSlide = true;
		state.Page = to;
		state.ShowDevices = false;
		state.AlarmOpen = false;
		Apply(Melora.Island.Island.Ease);
		if ((object)pageSlideEnd == null)
		{
			pageSlideEnd = OneShot(TimeSpan.FromSeconds(0.6), delegate
			{
				state.PageSlide = false;
			});
		}
		pageSlideEnd.Stop();
		pageSlideEnd.Start();
		UpdateTimerTick();
	}

	private void Do(string what)
	{
		switch (what)
		{
		case "page.cycle":
			if (state.PageAfter(1).HasValue)
			{
				TurnPage(1);
			}
			else
			{
				TurnToFirst();
			}
			return;
		case "big.need":
			SwitchTab(BigTab.Need);
			return;
		case "big.ley":
			SwitchTab(BigTab.Ley);
			return;
		case "timer.gear":
			state.AlarmOpen = true;
			Log.Info($"island: the alarm's settings open ({mode})");
			Redraw();
			return;
		case "alarm.done":
			state.AlarmOpen = false;
			Log.Info("island: the alarm's settings shut");
			Redraw();
			return;
		}
		if (what.StartsWith("alarm.family.", StringComparison.Ordinal))
		{
			PickAlarm(AlarmSounds.Switch(state.AlarmSound, what.Substring("alarm.family.".Length), state.AlarmSoundsHere));
			return;
		}
		string text = what;
		if (!text.StartsWith("alarm.sound.", StringComparison.Ordinal))
		{
			if (!(what == "notes.edit"))
			{
				if (what == "task.new")
				{
					StartTyping();
					return;
				}
				if (CircleCommand(what))
				{
					return;
				}
				if (what.StartsWith("widget.", StringComparison.Ordinal))
				{
					state.Widget = BigWidgets.Parse(what.Substring("widget.".Length));
					EndTyping();
					OnCommand?.Invoke("widget");
					Redraw();
					UpdateTimerTick();
				}
				else if (!LeyCommand(what))
				{
					OnCommand?.Invoke(what);
					if (what.StartsWith("timer.", StringComparison.Ordinal))
					{
						UpdateTimerTick();
					}
				}
			}
			else
			{
				StartTyping();
			}
		}
		else
		{
			PickAlarm(text.Substring("alarm.sound.".Length));
		}
	}

	private void SwitchTab(BigTab tab)
	{
		if (state.BigTab == tab)
		{
			return;
		}
		Size size = CurrentSize();
		state.BigTab = tab;
		EndTyping();
		view?.RebuildLayer();
		CircleShown();
		Size size2 = CurrentSize();
		if (size2 == size)
		{
			return;
		}
		Size? size3 = Melora.Island.Island.TabHold(size, size2);
		if (size3.HasValue)
		{
			Size valueOrDefault = size3.GetValueOrDefault();
			Size? size4 = tabHold;
			if (size4.HasValue)
			{
				Size valueOrDefault2 = size4.GetValueOrDefault();
				size3 = new Size(Math.Max(valueOrDefault.Width, valueOrDefault2.Width), Math.Max(valueOrDefault.Height, valueOrDefault2.Height));
			}
		}
		tabHold = size3;
		Apply(Melora.Island.Island.Ease);
	}

	public void Redraw()
	{
		if (view != null)
		{
			Size size = CurrentSize();
			view.RebuildLayer();
			if (CurrentSize() != size)
			{
				Apply(Melora.Island.Island.Ease);
			}
		}
	}

	public void TasksGone(IReadOnlyCollection<string> ids)
	{
		if (view != null && (!visible || !view.TasksLeave(ids, Redraw)))
		{
			Redraw();
		}
	}

	public void Update(bool open = false)
	{
		Apply(open ? Melora.Island.Island.Open : Melora.Island.Island.Ease);
	}

	public void UpdateTimerTick()
	{
		int num;
		if (visible)
		{
			if (mode == IslandMode.TimerOpen)
			{
				num = 1;
				goto IL_0043;
			}
			if (mode == IslandMode.Big && state.BigTab == BigTab.Need)
			{
				num = ((state.Widget == BigWidget.Timer) ? 1 : 0);
				if (num != 0)
				{
					goto IL_0043;
				}
			}
			else
			{
				num = 0;
			}
		}
		else
		{
			num = 0;
		}
		int num2 = 0;
		goto IL_005d;
		IL_0043:
		num2 = ((state.Timer?.Running ?? false) ? 1 : 0);
		goto IL_005d;
		IL_005d:
		bool flag = (byte)num2 != 0;
		if (timerTick == null)
		{
			timerTick = queue.CreateTimer();
			timerTick.Interval = TimeSpan.FromSeconds(1L);
			timerTick.Tick += delegate
			{
				Guard.Run("island: the timer's second", delegate
				{
					IslandTimer? timer = state.Timer;
					if (timer != null && timer.Running)
					{
						view?.RebuildLayer();
					}
					else
					{
						timerTick?.Stop();
					}
				});
			};
		}
		if (flag && !timerTick.IsRunning)
		{
			timerTick.Start();
		}
		else if (!flag && timerTick.IsRunning)
		{
			timerTick.Stop();
		}
		if (num != 0)
		{
			view?.RebuildLayer();
		}
	}

	private void StartTyping()
	{
		typingInto = ((mode == IslandMode.Big && state.Widget == BigWidget.Tasks) ? "task" : "notes");
		state.NotesEditing = true;
		if (typingInto == "task")
		{
			view.TaskDraft = "";
		}
		Native.SetForegroundWindow(base.Handle);
		view?.RebuildLayer();
	}

	private void EndTyping()
	{
		if (state.NotesEditing)
		{
			state.NotesEditing = false;
			if (typingInto == "notes")
			{
				OnCommand?.Invoke("notes");
			}
			view?.RebuildLayer();
		}
	}

	private void Typed(char ch)
	{
		if (!state.NotesEditing || view == null)
		{
			return;
		}
		if (typingInto == "task")
		{
			switch (ch)
			{
			case '\r':
				if (view.TaskDraft.Trim().Length > 0)
				{
					OnCommand?.Invoke("task.add:" + view.TaskDraft.Trim());
				}
				view.TaskDraft = "";
				break;
			case '\b':
				if (view.TaskDraft.Length > 0)
				{
					IslandView? islandView = view;
					string taskDraft = view.TaskDraft;
					islandView.TaskDraft = taskDraft.Substring(0, taskDraft.Length - 1);
				}
				break;
			default:
				if (!char.IsControl(ch))
				{
					view.TaskDraft += ch;
				}
				break;
			}
		}
		else
		{
			switch (ch)
			{
			case '\b':
				if (state.Notes.Length > 0)
				{
					IslandState islandState = state;
					string taskDraft = state.Notes;
					islandState.Notes = taskDraft.Substring(0, taskDraft.Length - 1);
				}
				break;
			case '\r':
				state.Notes += "\n";
				break;
			default:
				if (!char.IsControl(ch))
				{
					state.Notes += ch;
				}
				break;
			}
		}
		view.RebuildLayer();
	}

	private nint? M9Message(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 526u:
			if (Swipe(Native.HiWord(wParam)))
			{
				return 0;
			}
			return null;
		case 522u:
		{
			if (((ulong)Native.LoWord(wParam) & 4uL) != 0L)
			{
				if (Swipe(-Native.HiWord(wParam)))
				{
					return 0;
				}
				return null;
			}
			if (view == null)
			{
				break;
			}
			(double x, double y) tuple = Body(lastX, lastY);
			double item = tuple.x;
			double item2 = tuple.y;
			int steps = -Math.Sign(Native.HiWord(wParam));
			(int, int)? tuple2 = view.TimerUnitAt(item, item2);
			if (tuple2.HasValue)
			{
				(int, int) valueOrDefault = tuple2.GetValueOrDefault();
				IslandTimer timer = state.Timer;
				if (timer != null)
				{
					timer.Turn(valueOrDefault.Item1, valueOrDefault.Item2, steps);
					OnCommand?.Invoke("timer.set");
					view.RebuildLayer();
					return 0;
				}
			}
			Hit? hit = view.HitTest(item, item2);
			if ((object)hit != null && hit.Name.StartsWith("calendar.day", StringComparison.Ordinal))
			{
				OnCommand?.Invoke("calendar.day." + steps);
				return 0;
			}
			return null;
		}
		case 258u:
			if (state.NotesEditing)
			{
				Typed((char)wParam);
				return 0;
			}
			break;
		case 256u:
			if (state.NotesEditing && wParam == 27)
			{
				EndTyping();
				return 0;
			}
			break;
		case 8u:
			if (state.NotesEditing)
			{
				EndTyping();
				if (state.Open && dragging == Drag.None && !PointerOnIsland())
				{
					SayClosing("another window took the keys");
					CloseFromOutside();
				}
				return null;
			}
			break;
		}
		return null;
	}

	private bool Swipe(int delta)
	{
		if (!state.Open || state.BigShown || state.Pages.Count < 2 || !state.Paged)
		{
			return false;
		}
		int num = swipe.Add(delta, DateTimeOffset.Now);
		if (num != 0)
		{
			TurnPage(num);
		}
		return true;
	}

	private void ModeLeft(IslandMode from, IslandMode to)
	{
		if (from != to)
		{
			if (state.NotesEditing)
			{
				EndTyping();
			}
			bool flag = (uint)to <= 1u;
			if (flag && state.TickedTasks.Count > 0)
			{
				OnCommand?.Invoke("tasks.clear");
			}
			UpdateTimerTick();
			if ((uint)to <= 1u)
			{
				state.Face = CircleFace.Hardware;
			}
			CircleShown();
		}
	}

	private void MirrorClick()
	{
		Mirror(mirror.Click(), "a click");
	}

	public void MirrorOff(string why)
	{
		Mirror(mirror.Off(), why);
	}

	private void Mirror(MirrorDo step, string why)
	{
		if (step.HasFlag(MirrorDo.Stop))
		{
			StopCamera(why);
		}
		if (step.HasFlag(MirrorDo.Start))
		{
			StartCamera(mirror.Run);
		}
		if (step != MirrorDo.None)
		{
			state.Mirror = mirror.Look;
			state.MirrorTrouble = mirror.Trouble;
			view?.MirrorChanged();
			CircleTipText();
			ArmNoAccessEnd();
		}
	}

	private void StartCamera(int run)
	{
		int px = view?.MirrorPixels ?? 208;
		Task before = cameraChain;
		cameraChain = Guard.RunAsync("mirror: the camera on", () => OpenCamera(run, px, before));
	}

	private async Task OpenCamera(int run, int px, Task before)
	{
		await before;
		if (run != mirror.Run || mirror.Look != MirrorLook.Starting)
		{
			return;
		}
		CameraOpening cameraOpening;
		try
		{
			cameraOpening = await MirrorCamera.OpenAsync(px);
		}
		catch (Exception ex)
		{
			Log.Error("mirror: opening the camera", ex);
			cameraOpening = new CameraOpening(null, MirrorTrouble.Failed, ex.Message);
		}
		MirrorCamera cam = cameraOpening.Camera;
		if (cam == null)
		{
			Log.Warn($"mirror: no camera ({cameraOpening.Trouble}): {cameraOpening.Why}");
			Mirror(mirror.Failed(run, cameraOpening.Trouble, Seconds), "it couldn't be opened");
			return;
		}
		if (run != mirror.Run || mirror.Look != MirrorLook.Starting)
		{
			await cam.CloseAsync();
			return;
		}
		Log.Info("mirror: the camera is on — " + cameraOpening.Why);
		camera = cam;
		lastFrameAt = 0L;
		if (frameToUi == null)
		{
			frameToUi = delegate
			{
				drawFrame();
			};
		}
		if (drawFrame == null)
		{
			drawFrame = delegate
			{
				Guard.Run("mirror: a frame", DrawFrame);
			};
		}
		cam.Begin(delegate
		{
			queue.TryEnqueue(frameToUi);
		}, delegate(MirrorTrouble trouble, string why)
		{
			queue.TryEnqueue(delegate
			{
				Guard.Run("mirror: the camera went", delegate
				{
					if (camera == cam)
					{
						Log.Warn($"mirror: the camera went ({trouble}): {why}");
						Mirror(mirror.Failed(run, trouble, Seconds), $"the camera went ({trouble})");
					}
				});
			});
		});
		cameraAway = new CameraAway
		{
			Away = MirrorOff
		};
		Mirror(mirror.Started(run), "it opened");
	}

	private void StopCamera(string why)
	{
		MirrorCamera cam = camera;
		camera = null;
		lastFrameAt = 0L;
		CameraAway away = cameraAway;
		if (away != null)
		{
			cameraAway = null;
			away.Away = null;
			queue.TryEnqueue(delegate
			{
				Guard.Run("mirror: the lock watch", away.Dispose);
			});
		}
		if (cam != null)
		{
			cam.Quiet();
			Log.Info("mirror: the camera is off (" + why + ")");
			Task before = cameraChain;
			cameraChain = Guard.RunAsync("mirror: the camera off", async delegate
			{
				await before;
				await cam.CloseAsync();
			});
		}
	}

	private void DrawFrame()
	{
		MirrorCamera mirrorCamera = camera;
		if (mirrorCamera == null || !mirror.CameraWanted)
		{
			return;
		}
		if (state.Face != CircleFace.Mirror)
		{
			MirrorOff("the hardware face");
			return;
		}
		long tickCount = Environment.TickCount64;
		IslandView islandView = view;
		if (islandView != null)
		{
			(float, float)? mirrorSize = islandView.MirrorSize;
			if (mirrorSize.HasValue)
			{
				(float, float) valueOrDefault = mirrorSize.GetValueOrDefault();
				if (tickCount - lastFrameAt >= 25)
				{
					try
					{
						MirrorPicture mirrorPicture = this.mirrorPicture ?? (this.mirrorPicture = new MirrorPicture(graphics));
						mirrorPicture.Resize(valueOrDefault.Item1, valueOrDefault.Item2);
						if (frameSink == null)
						{
							frameSink = mirrorPicture.Frame;
						}
						if (mirrorCamera.TakeFrame(frameSink))
						{
							lastFrameAt = tickCount;
							islandView.MirrorShown(mirrorPicture);
						}
						return;
					}
					catch (Exception e)
					{
						Log.Error("mirror: drawing a frame", e);
						frameSink = null;
						MirrorPicture mirrorPicture2 = this.mirrorPicture;
						this.mirrorPicture = null;
						view?.MirrorShown(null);
						try
						{
							mirrorPicture2?.Dispose();
						}
						catch (Exception)
						{
						}
						Mirror(mirror.Failed(mirror.Run, MirrorTrouble.Lost, Seconds), "the picture failed");
						return;
					}
				}
			}
		}
		mirrorCamera.DropFrame();
	}

	private void ArmNoAccessEnd()
	{
		if (mirror.Look != MirrorLook.NoAccess)
		{
			noAccessEnd?.Stop();
			return;
		}
		if ((object)noAccessEnd == null)
		{
			noAccessEnd = OneShot(TimeSpan.FromSeconds(3.0), delegate
			{
				MirrorDo mirrorDo = mirror.Tick(Seconds);
				if (mirrorDo == MirrorDo.None)
				{
					ArmNoAccessEnd();
				}
				else
				{
					Mirror(mirrorDo, "no access shown");
				}
			});
		}
		noAccessEnd.Stop();
		noAccessEnd.Interval = TimeSpan.FromSeconds(Math.Max(0.05, mirror.NoAccessUntil - Seconds));
		noAccessEnd.Start();
	}

	private void MirrorGone()
	{
		if (mirror.Off() != MirrorDo.None)
		{
			state.Mirror = MirrorLook.Off;
			state.MirrorTrouble = null;
		}
		noAccessEnd?.Stop();
		MirrorCamera? mirrorCamera = camera;
		camera = null;
		cameraAway?.Dispose();
		cameraAway = null;
		mirrorCamera?.Dispose();
		frameSink = null;
		mirrorPicture?.Dispose();
		mirrorPicture = null;
	}
}
