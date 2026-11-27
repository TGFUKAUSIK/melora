using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Melora.Diagnostics;
using Melora.Localization;
using Melora.Taskbar;

namespace Melora.Platform;

public sealed class TrayIcon : NativeWindow
{
	private struct NOTIFYICONIDENTIFIER
	{
		public int cbSize;

		public nint hWnd;

		public uint uID;

		public Guid guidItem;
	}

	public const string WindowClass = "Melora.Tray";

	public const uint MeloraId = 1u;

	public const uint MixerId = 2u;

	private const uint CallbackMessage = 32769u;

	private const uint MixerCallbackMessage = 32770u;

	private const uint WallpaperMessage = 32771u;

	private readonly QueuedStep wallpaperStep = new QueuedStep();

	private const nuint DisplayTimer = 1u;

	private const uint DisplaySettle = 300u;

	private static readonly uint TaskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");

	private nint icon;

	private nint mixerIcon;

	private bool mixerShown;

	private readonly TrayIconSlot Melora = new TrayIconSlot();

	private readonly TrayIconSlot mixer = new TrayIconSlot();

	private bool? taskbarDark;

	public Func<IReadOnlyList<MenuItem>> BuildMenu { get; set; } = () => Array.Empty<MenuItem>();

	public Action? LeftClick { get; set; }

	public Func<int, bool, nint>? MixerGlyph { get; set; }

	public string MixerTip { get; set; } = "";

	public Action? MixerClick { get; set; }

	public Action? MixerHover { get; set; }

	public Func<IReadOnlyList<MenuItem>> BuildMixerMenu { get; set; } = () => Array.Empty<MenuItem>();

	public bool MixerShown
	{
		get
		{
			return mixerShown;
		}
		set
		{
			mixerShown = value;
			if (value)
			{
				ShowMixer();
			}
			else
			{
				RemoveMixer();
			}
		}
	}

	public Action? Hover { get; set; }

	public Action? MiddleClick { get; set; }

	public Action? WokenUp { get; set; }

	public Action? DisplayChanged { get; set; }

	public Action? WallpaperChanged { get; set; }

	public Action? ExplorerRestarted { get; set; }

	public Action? ClockChanged { get; set; }

	public Action<nint, nint>? ScreenSaverAsked { get; set; }

	public Action? WeatherDemo { get; set; }

	public Action? SessionEnding { get; set; }

	public bool? TaskbarDark
	{
		get
		{
			return taskbarDark;
		}
		set
		{
			if (value != taskbarDark)
			{
				taskbarDark = value;
				if (base.Handle != 0)
				{
					Refresh();
				}
			}
		}
	}

	public TrayIcon()
	{
		Create("Melora.Tray", 0u, 0u, 0, 0, 0, 0, "Melora tray");
		ShowMelora();
	}

	private (int Size, bool Light) Look()
	{
		uint dpiForWindow = Native.GetDpiForWindow(base.Handle);
		return (Size: Native.GetSystemMetricsForDpi(49, (dpiForWindow == 0) ? 96u : dpiForWindow), Light: TaskbarIsLight());
	}

	private void Refresh()
	{
		ShowMelora();
		if (mixerShown)
		{
			ShowMixer();
		}
	}

	private void ShowMelora()
	{
		(int Size, bool Light) tuple = Look();
		int item = tuple.Size;
		bool item2 = tuple.Light;
		TrayStep trayStep = Melora.Want(item, item2);
		if (trayStep != TrayStep.Nothing)
		{
			nint hIcon = VinylGlyph.CreateIcon(item, item2);
			Native.NOTIFYICONDATAW d = Data();
			d.uFlags = 7u;
			d.uCallbackMessage = 32769u;
			d.hIcon = hIcon;
			SetTip(ref d, Strings.Get("App.Name"));
			string value = Put(Melora, ref d, trayStep, item, item2);
			if (icon != 0)
			{
				Native.DestroyIcon(icon);
			}
			icon = hIcon;
			Log.Info($"tray icon {value} ({item} px, {(item2 ? "light" : "dark")} taskbar)");
		}
	}

	private void ShowMixer()
	{
		if (MixerGlyph == null || base.Handle == 0)
		{
			return;
		}
		(int Size, bool Light) tuple = Look();
		int item = tuple.Size;
		bool item2 = tuple.Light;
		TrayStep trayStep = mixer.Want(item, item2);
		if (trayStep == TrayStep.Nothing)
		{
			return;
		}
		nint num;
		try
		{
			num = MixerGlyph(item, item2);
		}
		catch (Exception e)
		{
			Log.Error("tray: the mixer's icon", e);
			return;
		}
		if (num != 0)
		{
			Native.NOTIFYICONDATAW d = Data(2u);
			d.uFlags = 7u;
			d.uCallbackMessage = 32770u;
			d.hIcon = num;
			SetTip(ref d, MixerTip);
			string value = Put(mixer, ref d, trayStep, item, item2);
			if (mixerIcon != 0)
			{
				Native.DestroyIcon(mixerIcon);
			}
			mixerIcon = num;
			Log.Info($"tray: the mixer's icon {value} ({item} px, {(item2 ? "light" : "dark")} taskbar)");
		}
	}

	private static string Put(TrayIconSlot slot, ref Native.NOTIFYICONDATAW data, TrayStep step, int size, bool light)
	{
		bool flag = step == TrayStep.Modify;
		if (flag)
		{
			if (Native.Shell_NotifyIcon(1u, in data))
			{
				slot.Put(size, light);
				return "redrawn";
			}
			slot.Lost();
		}
		bool flag2 = Native.Shell_NotifyIcon(0u, in data);
		if (!flag2 && !Native.Shell_NotifyIcon(1u, in data))
		{
			return "failed";
		}
		data.uVersion = 4u;
		Native.Shell_NotifyIcon(4u, in data);
		slot.Put(size, light);
		if (flag2)
		{
			if (!flag)
			{
				return "added";
			}
			return "added again (the tray had lost it)";
		}
		return "was there already, updated";
	}

	private void RemoveMixer()
	{
		if (mixer.In)
		{
			Native.Shell_NotifyIcon(2u, Data(2u));
		}
		mixer.Lost();
	}

	public unsafe bool OnTaskbar(uint id)
	{
		NOTIFYICONIDENTIFIER id2 = new NOTIFYICONIDENTIFIER
		{
			cbSize = sizeof(NOTIFYICONIDENTIFIER),
			hWnd = base.Handle,
			uID = id
		};
		if (Shell_NotifyIconGetRect(ref id2, out var rect) != 0 || rect.Width <= 0 || rect.Height <= 0)
		{
			return false;
		}
		int[] array = new int[4] { rect.Left, rect.Top, rect.Width, rect.Height };
		return TrayAnchor.Check(array, Screens()) == array;
	}

	private static List<TrayScreen> Screens()
	{
		return (from m in Monitors.All()
			select new TrayScreen(m.Bounds.Left, m.Bounds.Top, m.Bounds.Right, m.Bounds.Bottom, m.Work.Left, m.Work.Top, m.Work.Right, m.Work.Bottom, m.Scale, m.Primary)).ToList();
	}

	[DllImport("shell32.dll")]
	private static extern int Shell_NotifyIconGetRect(ref NOTIFYICONIDENTIFIER id, out Native.RECT rect);

	public unsafe int[] IconRect(uint which = 1u)
	{
		NOTIFYICONIDENTIFIER id = new NOTIFYICONIDENTIFIER
		{
			cbSize = sizeof(NOTIFYICONIDENTIFIER),
			hWnd = base.Handle,
			uID = which
		};
		int[] array;
		if (Shell_NotifyIconGetRect(ref id, out var rect) == 0 && rect.Width > 0 && rect.Height > 0)
		{
			array = new int[4] { rect.Left, rect.Top, rect.Width, rect.Height };
		}
		else
		{
			int[] array2 = NotificationArea();
			if (array2 != null)
			{
				array = array2;
			}
			else
			{
				Native.GetCursorPos(out var p);
				array = new int[4] { p.X, p.Y, 1, 1 };
			}
		}
		int[] array3 = TrayAnchor.Check(array, Screens());
		if (array3 != array)
		{
			Log.Info("tray icon at " + string.Join(',', array) + " is off the taskbar: popovers open by the tray's corner");
		}
		return array3;
	}

	private static int[]? NotificationArea()
	{
		nint num = Native.FindWindow("Shell_TrayWnd", null);
		nint num2 = ((num != 0) ? FindWindowEx(num, 0, "TrayNotifyWnd", null) : 0);
		if (num2 == 0)
		{
			return null;
		}
		nint num3 = FindWindowEx(num2, 0, "Button", null);
		Native.RECT r = default(Native.RECT);
		if ((num3 != 0 && IsWindowVisible(num3) && GetWindowRect(num3, out r) && r.Width > 0) || (GetWindowRect(num2, out r) && r.Width > 0))
		{
			return new int[4] { r.Left, r.Top, r.Width, r.Height };
		}
		return null;
	}

	private static void CloseOverflow()
	{
		Version version = Environment.OSVersion.Version;
		if (version.Major == 10 && version.Build < 22000)
		{
			nint num = Native.FindWindow("NotifyIconOverflowWindow", null);
			if (num != 0 && IsWindowVisible(num) && GetWindowRect(num, out var r) && Native.GetCursorPos(out var p) && p.X >= r.Left && p.X < r.Right && p.Y >= r.Top && p.Y < r.Bottom)
			{
				Native.PostMessage(num, 256u, 27, 65537);
				Native.PostMessage(num, 257u, 27, unchecked((nint)3221291009u));
				Log.Info("tray: the ^ overflow closed after a click on Melora's icon in it");
			}
		}
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowExW")]
	private static extern nint FindWindowEx(nint parent, nint after, string? cls, string? name);

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(nint h, out Native.RECT r);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(nint h);

	private unsafe Native.NOTIFYICONDATAW Data(uint id = 1u)
	{
		return new Native.NOTIFYICONDATAW
		{
			cbSize = sizeof(Native.NOTIFYICONDATAW),
			hWnd = base.Handle,
			uID = id
		};
	}

	private unsafe static void SetTip(ref Native.NOTIFYICONDATAW d, string tip)
	{
		fixed (char* szTip = d.szTip)
		{
			Span<char> destination = new Span<char>(szTip, 128);
			destination.Clear();
			tip.AsSpan(0, Math.Min(tip.Length, 127)).CopyTo(destination);
		}
	}

	private bool TaskbarIsLight()
	{
		bool? flag = taskbarDark;
		if (flag.HasValue)
		{
			bool valueOrDefault = flag == true;
			return !valueOrDefault;
		}
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
		return registryKey?.GetValue("SystemUsesLightTheme") is int num && num == 1;
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 32769u:
			switch ((uint)Native.LoWord(lParam))
			{
			case 514u:
				Native.SetForegroundWindow(base.Handle);
				LeftClick?.Invoke();
				CloseOverflow();
				break;
			case 512u:
			case 1030u:
				Hover?.Invoke();
				break;
			case 520u:
				Native.SetForegroundWindow(base.Handle);
				MiddleClick?.Invoke();
				CloseOverflow();
				break;
			case 123u:
			case 517u:
				ShowMenu(BuildMenu());
				break;
			}
			return 0;
		case 32770u:
			switch ((uint)Native.LoWord(lParam))
			{
			case 514u:
				Native.SetForegroundWindow(base.Handle);
				MixerClick?.Invoke();
				CloseOverflow();
				break;
			case 512u:
			case 1030u:
				MixerHover?.Invoke();
				break;
			case 123u:
			case 517u:
				ShowMenu(BuildMixerMenu());
				break;
			}
			return 0;
		default:
			if (msg == TaskbarCreated)
			{
				Melora.Lost();
				mixer.Lost();
				Refresh();
				ExplorerRestarted?.Invoke();
				return 0;
			}
			if (msg == 32771)
			{
				if (wallpaperStep.Take())
				{
					WallpaperChanged?.Invoke();
				}
				return 0;
			}
			if (msg == SingleInstance.ShowMessage)
			{
				WokenUp?.Invoke();
				return 0;
			}
			if (msg == SingleInstance.QuitMessage)
			{
				Quitting.Now(SingleInstance.QuitReason(wParam));
				return 0;
			}
			if (msg == SingleInstance.ScreenSaverMessage)
			{
				ScreenSaverAsked?.Invoke(wParam, lParam);
				return 0;
			}
			if (msg == SingleInstance.WeatherDemoMessage)
			{
				WeatherDemo?.Invoke();
				return 0;
			}
			switch (msg)
			{
			case 26u:
				if (wParam == 20)
				{
					Post(wallpaperStep, 32771u);
				}
				else if (lParam != 0 && Marshal.PtrToStringUni(lParam) == "intl")
				{
					ClockChanged?.Invoke();
				}
				Refresh();
				return null;
			case 126u:
			case 736u:
				if (SetTimer(base.Handle, 1u, 300u, 0) == 0)
				{
					Log.Warn("tray: no timer for the monitors' change — rebuilt at once");
					DisplaySettled();
				}
				return null;
			case 275u:
				if (wParam == 1)
				{
					KillTimer(base.Handle, 1u);
					DisplaySettled();
					return 0;
				}
				break;
			case 30u:
				ClockChanged?.Invoke();
				return null;
			case 536u:
			{
				long num2 = wParam;
				if ((num2 == 7 || num2 == 18) ? true : false)
				{
					ClockChanged?.Invoke();
					return null;
				}
				break;
			}
			case 22u:
				if (wParam != 0)
				{
					long num = lParam;
					if ((num & 1) != 0L)
					{
						Quitting.Now("an installer asked Melora to close (Restart Manager)");
					}
					else
					{
						Quitting.Say(((num & 0x80000000u) != 0L) ? "Windows is signing out" : "Windows is shutting down");
						SessionEnding?.Invoke();
					}
					return 0;
				}
				break;
			}
			return null;
		}
	}

	private void DisplaySettled()
	{
		DisplayChanged?.Invoke();
		Refresh();
	}

	private void Post(QueuedStep step, uint message)
	{
		if (step.Ask() && !Native.PostMessage(base.Handle, message, 0, 0))
		{
			step.Take();
			Log.Warn("tray: couldn't queue the wallpaper's change");
		}
	}

	[DllImport("user32.dll")]
	private static extern nuint SetTimer(nint h, nuint id, uint ms, nint proc);

	[DllImport("user32.dll")]
	private static extern bool KillTimer(nint h, nuint id);

	private void ShowMenu(IReadOnlyList<MenuItem> items)
	{
		if (items.Count == 0)
		{
			return;
		}
		nint menu = Native.CreatePopupMenu();
		for (int i = 0; i < items.Count; i++)
		{
			MenuItem menuItem = items[i];
			uint num = ((menuItem.Text == null) ? 2048u : ((menuItem.Action == null) ? 1u : 0u));
			if (menuItem.Checked)
			{
				num |= 8;
			}
			Native.AppendMenu(menu, num, (nuint)(i + 1), menuItem.Text?.Replace("&", "&&"));
		}
		Native.GetCursorPos(out var at);
		Native.SetForegroundWindow(base.Handle);
		int num2 = UiStalls.Modal(() => Native.TrackPopupMenuEx(menu, 288u, at.X, at.Y, base.Handle, 0));
		Native.PostMessage(base.Handle, 0u, 0, 0);
		Native.DestroyMenu(menu);
		if (num2 > 0 && num2 <= items.Count)
		{
			items[num2 - 1].Action?.Invoke();
		}
	}

	public unsafe void Notify(string title, string text, bool warning = true)
	{
		Native.NOTIFYICONDATAW data = Data();
		data.uFlags = 16u;
		data.dwInfoFlags = ((!warning) ? 1u : 2u);
		Span<char> destination = new Span<char>(data.szInfo, 256);
		destination.Clear();
		text.AsSpan(0, Math.Min(text.Length, 255)).CopyTo(destination);
		Span<char> destination2 = new Span<char>(data.szInfoTitle, 64);
		destination2.Clear();
		title.AsSpan(0, Math.Min(title.Length, 63)).CopyTo(destination2);
		Native.Shell_NotifyIcon(1u, in data);
	}

	public override void Dispose()
	{
		if (Melora.In)
		{
			Native.Shell_NotifyIcon(2u, Data());
		}
		Melora.Lost();
		RemoveMixer();
		if (icon != 0)
		{
			Native.DestroyIcon(icon);
		}
		if (mixerIcon != 0)
		{
			Native.DestroyIcon(mixerIcon);
		}
		base.Dispose();
	}

	public unsafe static nint IconFromPixels(int size, byte[] bgra)
	{
		if (bgra.Length < size * size * 4)
		{
			return 0;
		}
		void* bits;
		nint num = Native.CreateDIBSection(0, new Native.BITMAPV5HEADER
		{
			bV5Size = sizeof(Native.BITMAPV5HEADER),
			bV5Width = size,
			bV5Height = -size,
			bV5Planes = 1,
			bV5BitCount = 32,
			bV5Compression = 3u,
			bV5RedMask = 16711680u,
			bV5GreenMask = 65280u,
			bV5BlueMask = 255u,
			bV5AlphaMask = 4278190080u
		}, 0u, out bits, 0, 0u);
		if (num == 0)
		{
			return 0;
		}
		Marshal.Copy(bgra, 0, (nint)bits, size * size * 4);
		nint num2 = Native.CreateBitmap(size, size, 1u, 1u, null);
		Native.ICONINFO info = new Native.ICONINFO
		{
			fIcon = 1,
			hbmMask = num2,
			hbmColor = num
		};
		nint result = Native.CreateIconIndirect(in info);
		Native.DeleteObject(num);
		Native.DeleteObject(num2);
		return result;
	}
}
