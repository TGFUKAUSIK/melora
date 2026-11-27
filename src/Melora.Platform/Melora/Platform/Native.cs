using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Melora.Platform;

public static class Native
{
	public delegate nint WndProc(nint hwnd, uint msg, nint wParam, nint lParam);

	public struct POINT
	{
		public int X;

		public int Y;
	}

	public struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;

		public readonly int Width => Right - Left;

		public readonly int Height => Bottom - Top;
	}

	public struct MSG
	{
		public nint hwnd;

		public uint message;

		public nint wParam;

		public nint lParam;

		public uint time;

		public POINT pt;
	}

	public struct MONITORINFOEX
	{
		public int cbSize;

		public RECT rcMonitor;

		public RECT rcWork;

		public uint dwFlags;

		public unsafe fixed char szDevice[32];
	}

	public struct TRACKMOUSEEVENT
	{
		public int cbSize;

		public uint dwFlags;

		public nint hwndTrack;

		public uint dwHoverTime;
	}

	public struct WNDCLASSEXW
	{
		public int cbSize;

		public uint style;

		public nint lpfnWndProc;

		public int cbClsExtra;

		public int cbWndExtra;

		public nint hInstance;

		public nint hIcon;

		public nint hCursor;

		public nint hbrBackground;

		public unsafe char* lpszMenuName;

		public unsafe char* lpszClassName;

		public nint hIconSm;
	}

	public struct NOTIFYICONDATAW
	{
		public int cbSize;

		public nint hWnd;

		public uint uID;

		public uint uFlags;

		public uint uCallbackMessage;

		public nint hIcon;

		public unsafe fixed char szTip[128];

		public uint dwState;

		public uint dwStateMask;

		public unsafe fixed char szInfo[256];

		public uint uVersion;

		public unsafe fixed char szInfoTitle[64];

		public uint dwInfoFlags;

		public Guid guidItem;

		public nint hBalloonIcon;
	}

	public struct APPBARDATA
	{
		public int cbSize;

		public nint hWnd;

		public uint uCallbackMessage;

		public uint uEdge;

		public RECT rc;

		public nint lParam;
	}

	public struct ICONINFO
	{
		public int fIcon;

		public int xHotspot;

		public int yHotspot;

		public nint hbmMask;

		public nint hbmColor;
	}

	public struct BITMAPV5HEADER
	{
		public int bV5Size;

		public int bV5Width;

		public int bV5Height;

		public short bV5Planes;

		public short bV5BitCount;

		public uint bV5Compression;

		public uint bV5SizeImage;

		public int bV5XPelsPerMeter;

		public int bV5YPelsPerMeter;

		public uint bV5ClrUsed;

		public uint bV5ClrImportant;

		public uint bV5RedMask;

		public uint bV5GreenMask;

		public uint bV5BlueMask;

		public uint bV5AlphaMask;

		public uint bV5CSType;

		public unsafe fixed int bV5Endpoints[9];

		public uint bV5GammaRed;

		public uint bV5GammaGreen;

		public uint bV5GammaBlue;

		public uint bV5Intent;

		public uint bV5ProfileData;

		public uint bV5ProfileSize;

		public uint bV5Reserved;
	}

	public struct SYSTEM_POWER_STATUS
	{
		public byte ACLineStatus;

		public byte BatteryFlag;

		public byte BatteryLifePercent;

		public byte SystemStatusFlag;

		public int BatteryLifeTime;

		public int BatteryFullLifeTime;
	}

	public struct MINMAXINFO
	{
		public POINT ptReserved;

		public POINT ptMaxSize;

		public POINT ptMaxPosition;

		public POINT ptMinTrackSize;

		public POINT ptMaxTrackSize;
	}

	public unsafe delegate int MonitorEnumProc(nint monitor, nint hdc, RECT* rect, nint data);

	public delegate void WinEventProc(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time);

	public struct DispatcherQueueOptions
	{
		public int dwSize;

		public int threadType;

		public int apartmentType;
	}

	public const int GWL_STYLE = -16;

	public const int GWL_EXSTYLE = -20;

	public const uint WS_POPUP = 2147483648u;

	public const uint WS_EX_TOOLWINDOW = 128u;

	public const uint WS_EX_NOACTIVATE = 134217728u;

	public const uint WS_EX_TOPMOST = 8u;

	public const uint WS_EX_NOREDIRECTIONBITMAP = 2097152u;

	public const uint WS_EX_TRANSPARENT = 32u;

	public const uint WS_EX_LAYERED = 524288u;

	public const uint SWP_NOSIZE = 1u;

	public const uint SWP_NOMOVE = 2u;

	public const uint SWP_NOZORDER = 4u;

	public const uint SWP_NOACTIVATE = 16u;

	public const uint SWP_SHOWWINDOW = 64u;

	public const uint SWP_HIDEWINDOW = 128u;

	public static readonly nint HWND_TOPMOST = -1;

	public static readonly nint HWND_NOTOPMOST = -2;

	public const int SW_HIDE = 0;

	public const int SW_SHOWNOACTIVATE = 4;

	public const uint WM_DESTROY = 2u;

	public const uint WM_SETTINGCHANGE = 26u;

	public const uint WM_DISPLAYCHANGE = 126u;

	public const uint WM_NCHITTEST = 132u;

	public const uint WM_COMMAND = 273u;

	public const uint WM_TIMER = 275u;

	public const uint WM_MOUSEMOVE = 512u;

	public const uint WM_LBUTTONDOWN = 513u;

	public const uint WM_LBUTTONUP = 514u;

	public const uint WM_RBUTTONUP = 517u;

	public const uint WM_MOUSEWHEEL = 522u;

	public const uint WM_MOUSEHWHEEL = 526u;

	public const uint WM_MOUSEACTIVATE = 33u;

	public const uint WM_MOUSELEAVE = 675u;

	public const uint WM_DPICHANGED = 736u;

	public const uint WM_CONTEXTMENU = 123u;

	public const uint WM_USER = 1024u;

	public const uint WM_APP = 32768u;

	public const int MA_NOACTIVATE = 3;

	public const uint GW_HWNDNEXT = 2u;

	public const uint GW_CHILD = 5u;

	public const uint WM_NCMOUSELEAVE = 674u;

	public const uint WM_GETMINMAXINFO = 36u;

	[SkipLocalsInit]
	public static unsafe ushort RegisterClassEx(in WNDCLASSEXW c)
	{
		ushort result;
		fixed (WNDCLASSEXW* _c_native = &c)
		{
			result = __PInvoke(_c_native);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "RegisterClassExW", ExactSpelling = true)]
		static extern unsafe ushort __PInvoke(WNDCLASSEXW* __c_native);
	}

	[SkipLocalsInit]
	public static unsafe nint CreateWindowEx(uint ex, string cls, string name, uint style, int x, int y, int w, int h, nint parent, nint menu, nint inst, nint param)
	{
		nint result;
		fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(name))
		{
			void* _name_native = ptr;
			fixed (char* ptr2 = &Utf16StringMarshaller.GetPinnableReference(cls))
			{
				void* _cls_native = ptr2;
				result = __PInvoke(ex, (ushort*)_cls_native, (ushort*)_name_native, style, x, y, w, h, parent, menu, inst, param);
			}
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "CreateWindowExW", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(uint __ex_native, ushort* __cls_native, ushort* __name_native, uint __style_native, int __x_native, int __y_native, int __w_native, int __h_native, nint __parent_native, nint __menu_native, nint __inst_native, nint __param_native);
	}

	[DllImport("user32.dll", EntryPoint = "DefWindowProcW", ExactSpelling = true)]
	public static extern nint DefWindowProc(nint h, uint m, nint w, nint l);

	[DllImport("user32.dll", EntryPoint = "DestroyWindow", ExactSpelling = true)]
	public static extern bool DestroyWindow(nint h);


	[DllImport("user32.dll", EntryPoint = "ShowWindow", ExactSpelling = true)]
	public static extern bool ShowWindow(nint h, int cmd);


	[DllImport("user32.dll", EntryPoint = "SetWindowPos", ExactSpelling = true)]
	public static extern bool SetWindowPos(nint h, nint after, int x, int y, int cx, int cy, uint flags);


	[SkipLocalsInit]
	public static unsafe int GetMessage(out MSG m, nint h, uint a, uint b)
	{
		m = default(MSG);
		int result;
		fixed (MSG* _m_native = &m)
		{
			result = __PInvoke(_m_native, h, a, b);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "GetMessageW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(MSG* __m_native, nint __h_native, uint __a_native, uint __b_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool TranslateMessage(in MSG m)
	{
		int num;
		fixed (MSG* _m_native = &m)
		{
			num = __PInvoke(_m_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "TranslateMessage", ExactSpelling = true)]
		static extern unsafe int __PInvoke(MSG* __m_native);
	}

	[SkipLocalsInit]
	public static unsafe nint DispatchMessage(in MSG m)
	{
		nint result;
		fixed (MSG* _m_native = &m)
		{
			result = __PInvoke(_m_native);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "DispatchMessageW", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(MSG* __m_native);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern void PostQuitMessage(int code);

	[DllImport("user32.dll", EntryPoint = "PostMessageW", ExactSpelling = true)]
	public static extern bool PostMessage(nint h, uint m, nint w, nint l);


	[SkipLocalsInit]
	public static unsafe uint RegisterWindowMessage(string name)
	{
		uint result;
		fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(name))
		{
			void* _name_native = ptr;
			result = __PInvoke((ushort*)_name_native);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(ushort* __name_native);
	}

	[SkipLocalsInit]
	public static unsafe nint FindWindow(string? cls, string? name)
	{
		nint result;
		fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(name))
		{
			void* _name_native = ptr;
			fixed (char* ptr2 = &Utf16StringMarshaller.GetPinnableReference(cls))
			{
				void* _cls_native = ptr2;
				result = __PInvoke((ushort*)_cls_native, (ushort*)_name_native);
			}
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "FindWindowW", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(ushort* __cls_native, ushort* __name_native);
	}

	[SkipLocalsInit]
	public static int SetWindowRgn(nint h, nint rgn, [MarshalAs(UnmanagedType.Bool)] bool redraw)
	{
		int _redraw_native = (redraw ? 1 : 0);
		return __PInvoke(h, rgn, _redraw_native);
		[DllImport("user32.dll", EntryPoint = "SetWindowRgn", ExactSpelling = true)]
		static extern int __PInvoke(nint __h_native, nint __rgn_native, int __redraw_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool TrackMouseEvent(ref TRACKMOUSEEVENT e)
	{
		int num;
		fixed (TRACKMOUSEEVENT* _e_native = &e)
		{
			num = __PInvoke(_e_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "TrackMouseEvent", ExactSpelling = true)]
		static extern unsafe int __PInvoke(TRACKMOUSEEVENT* __e_native);
	}

	[DllImport("user32.dll", EntryPoint = "LoadCursorW", ExactSpelling = true)]
	public static extern nint LoadCursor(nint inst, nint name);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint CreatePopupMenu();

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool AppendMenu(nint menu, uint flags, nuint id, string? text)
	{
		int num;
		fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(text))
		{
			void* _text_native = ptr;
			num = __PInvoke(menu, flags, id, (ushort*)_text_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "AppendMenuW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __menu_native, uint __flags_native, nuint __id_native, ushort* __text_native);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern int TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint hwnd, nint tpm);

	[DllImport("user32.dll", EntryPoint = "DestroyMenu", ExactSpelling = true)]
	public static extern bool DestroyMenu(nint menu);


	[DllImport("user32.dll", EntryPoint = "SetForegroundWindow", ExactSpelling = true)]
	public static extern bool SetForegroundWindow(nint h);


	[DllImport("user32.dll", EntryPoint = "AllowSetForegroundWindow", ExactSpelling = true)]
	public static extern bool AllowSetForegroundWindow(int processId);


	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint GetForegroundWindow();

	[SkipLocalsInit]
	public static unsafe uint GetWindowThreadProcessId(nint h, out int processId)
	{
		processId = 0;
		uint result;
		fixed (int* _processId_native = &processId)
		{
			result = __PInvoke(h, _processId_native);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(nint __h_native, int* __processId_native);
	}

	public static string ProcessNameOf(nint window)
	{
		if (window == 0)
		{
			return "no window";
		}
		try
		{
			GetWindowThreadProcessId(window, out var processId);
			using Process process = Process.GetProcessById(processId);
			return process.ProcessName;
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			return "another window";
		}
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool GetCursorPos(out POINT p)
	{
		p = default(POINT);
		int num;
		fixed (POINT* _p_native = &p)
		{
			num = __PInvoke(_p_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "GetCursorPos", ExactSpelling = true)]
		static extern unsafe int __PInvoke(POINT* __p_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s)
	{
		s = default(SYSTEM_POWER_STATUS);
		int num;
		fixed (SYSTEM_POWER_STATUS* _s_native = &s)
		{
			num = __PInvoke(_s_native);
		}
		return num != 0;
		[DllImport("kernel32.dll", EntryPoint = "GetSystemPowerStatus", ExactSpelling = true)]
		static extern unsafe int __PInvoke(SYSTEM_POWER_STATUS* __s_native);
	}

	public static bool HasBattery()
	{
		if (GetSystemPowerStatus(out var s) && s.BatteryFlag != 128)
		{
			return s.BatteryFlag != byte.MaxValue;
		}
		return false;
	}

	[SkipLocalsInit]
	public static unsafe nint CreateIconIndirect(in ICONINFO info)
	{
		nint result;
		fixed (ICONINFO* _info_native = &info)
		{
			result = __PInvoke(_info_native);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "CreateIconIndirect", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(ICONINFO* __info_native);
	}

	[DllImport("user32.dll", EntryPoint = "DestroyIcon", ExactSpelling = true)]
	public static extern bool DestroyIcon(nint icon);


	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern uint GetDpiForWindow(nint h);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern int GetSystemMetricsForDpi(int index, uint dpi);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint MonitorFromPoint(POINT p, uint flags);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint MonitorFromWindow(nint h, uint flags);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint GetWindow(nint h, uint cmd);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool GetWindowRect(nint h, out RECT r)
	{
		r = default(RECT);
		int num;
		fixed (RECT* _r_native = &r)
		{
			num = __PInvoke(h, _r_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "GetWindowRect", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __h_native, RECT* __r_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool GetClientRect(nint h, out RECT r)
	{
		r = default(RECT);
		int num;
		fixed (RECT* _r_native = &r)
		{
			num = __PInvoke(h, _r_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "GetClientRect", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __h_native, RECT* __r_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool ClientToScreen(nint h, ref POINT p)
	{
		int num;
		fixed (POINT* _p_native = &p)
		{
			num = __PInvoke(h, _p_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "ClientToScreen", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __h_native, POINT* __p_native);
	}

	[DllImport("user32.dll", EntryPoint = "IsIconic", ExactSpelling = true)]
	public static extern bool IsIconic(nint h);


	[DllImport("user32.dll", EntryPoint = "IsZoomed", ExactSpelling = true)]
	public static extern bool IsZoomed(nint h);


	[DllImport("user32.dll", EntryPoint = "IsWindow", ExactSpelling = true)]
	public static extern bool IsWindow(nint h);


	[DllImport("user32.dll", EntryPoint = "IsWindowVisible", ExactSpelling = true)]
	public static extern bool IsWindowVisible(nint h);


	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool SetWindowSubclass(nint h, delegate* unmanaged<nint, uint, nint, nint, nuint, nuint, nint> proc, nuint id, nuint data)
	{
		return __PInvoke(h, proc, id, data) != 0;
		[DllImport("comctl32.dll", EntryPoint = "SetWindowSubclass", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __h_native, delegate* unmanaged<nint, uint, nint, nint, nuint, nuint, nint> __proc_native, nuint __id_native, nuint __data_native);
	}

	[DllImport("comctl32.dll", ExactSpelling = true)]
	public static extern nint DefSubclassProc(nint h, uint msg, nint wParam, nint lParam);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool GetMonitorInfo(nint m, ref MONITORINFOEX mi)
	{
		int num;
		fixed (MONITORINFOEX* _mi_native = &mi)
		{
			num = __PInvoke(m, _mi_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __m_native, MONITORINFOEX* __mi_native);
	}

	[DllImport("user32.dll", EntryPoint = "EnumDisplayMonitors", ExactSpelling = true)]
	public static extern bool EnumDisplayMonitors(nint hdc, nint clip, MonitorEnumProc proc, nint data);


	[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", ExactSpelling = true)]
	public static extern nint GetWindowLongPtr(nint h, int i);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", ExactSpelling = true)]
	public static extern nint SetWindowLongPtr(nint h, int i, nint v);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint SetCapture(nint h);

	[DllImport("user32.dll", EntryPoint = "ReleaseCapture", ExactSpelling = true)]
	public static extern bool ReleaseCapture();


	[DllImport("user32.dll", EntryPoint = "SetWinEventHook", ExactSpelling = true)]
	public static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc proc, uint process, uint thread, uint flags);


	[DllImport("user32.dll", EntryPoint = "UnhookWinEvent", ExactSpelling = true)]
	public static extern bool UnhookWinEvent(nint hook);


	[DllImport("gdi32.dll", ExactSpelling = true)]
	public static extern nint CreateRectRgn(int l, int t, int r, int b);

	[SkipLocalsInit]
	public static unsafe nint CreateDIBSection(nint hdc, in BITMAPV5HEADER bmi, uint usage, out void* bits, nint section, uint offset)
	{
		bits = default(void*);
		nint result;
		fixed (void** _bits_native = &bits)
		{
			fixed (BITMAPV5HEADER* _bmi_native = &bmi)
			{
				result = __PInvoke(hdc, _bmi_native, usage, _bits_native, section, offset);
			}
		}
		return result;
		[DllImport("gdi32.dll", EntryPoint = "CreateDIBSection", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(nint __hdc_native, BITMAPV5HEADER* __bmi_native, uint __usage_native, void** __bits_native, nint __section_native, uint __offset_native);
	}

	[DllImport("gdi32.dll", ExactSpelling = true)]
	public unsafe static extern nint CreateBitmap(int w, int h, uint planes, uint bits, void* data);

	[DllImport("gdi32.dll", EntryPoint = "DeleteObject", ExactSpelling = true)]
	public static extern bool DeleteObject(nint o);


	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool Shell_NotifyIcon(uint message, in NOTIFYICONDATAW data)
	{
		int num;
		fixed (NOTIFYICONDATAW* _data_native = &data)
		{
			num = __PInvoke(message, _data_native);
		}
		return num != 0;
		[DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(uint __message_native, NOTIFYICONDATAW* __data_native);
	}

	[SkipLocalsInit]
	public static unsafe nuint SHAppBarMessage(uint message, ref APPBARDATA data)
	{
		nuint result;
		fixed (APPBARDATA* _data_native = &data)
		{
			result = __PInvoke(message, _data_native);
		}
		return result;
		[DllImport("shell32.dll", EntryPoint = "SHAppBarMessage", ExactSpelling = true)]
		static extern unsafe nuint __PInvoke(uint __message_native, APPBARDATA* __data_native);
	}

	[SkipLocalsInit]
	public static unsafe int SHQueryUserNotificationState(out int state)
	{
		state = 0;
		int result;
		fixed (int* _state_native = &state)
		{
			result = __PInvoke(_state_native);
		}
		return result;
		[DllImport("shell32.dll", EntryPoint = "SHQueryUserNotificationState", ExactSpelling = true)]
		static extern unsafe int __PInvoke(int* __state_native);
	}

	[SkipLocalsInit]
	public static unsafe int GetDpiForMonitor(nint monitor, int type, out uint dpiX, out uint dpiY)
	{
		dpiX = 0u;
		dpiY = 0u;
		int result;
		fixed (uint* _dpiY_native = &dpiY)
		{
			fixed (uint* _dpiX_native = &dpiX)
			{
				result = __PInvoke(monitor, type, _dpiX_native, _dpiY_native);
			}
		}
		return result;
		[DllImport("shcore.dll", EntryPoint = "GetDpiForMonitor", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __monitor_native, int __type_native, uint* __dpiX_native, uint* __dpiY_native);
	}

	[SkipLocalsInit]
	public static unsafe int DwmSetWindowAttribute(nint h, int attr, in int value, int size)
	{
		int result;
		fixed (int* _value_native = &value)
		{
			result = __PInvoke(h, attr, _value_native, size);
		}
		return result;
		[DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __h_native, int __attr_native, int* __value_native, int __size_native);
	}

	[SkipLocalsInit]
	public static unsafe nint GetModuleHandle(string? name)
	{
		nint result;
		fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(name))
		{
			void* _name_native = ptr;
			result = __PInvoke((ushort*)_name_native);
		}
		return result;
		[DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(ushort* __name_native);
	}

	[SkipLocalsInit]
	public static unsafe int CreateDispatcherQueueController(DispatcherQueueOptions o, out nint controller)
	{
		controller = 0;
		int result;
		fixed (nint* _controller_native = &controller)
		{
			result = __PInvoke(o, _controller_native);
		}
		return result;
		[DllImport("CoreMessaging.dll", EntryPoint = "CreateDispatcherQueueController", ExactSpelling = true)]
		static extern unsafe int __PInvoke(DispatcherQueueOptions __o_native, nint* __controller_native);
	}

	public static short LoWord(nint v)
	{
		return (short)(v & 0xFFFF);
	}

	public static short HiWord(nint v)
	{
		return (short)((v >> 16) & 0xFFFF);
	}
}
