using System;
using System.CodeDom.Compiler;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Melora.Platform.Taskbar;

internal static class TaskbarNative
{
	public struct ACCENT_POLICY
	{
		public int AccentState;

		public int AccentFlags;

		public uint GradientColor;

		public int AnimationId;
	}

	public struct WINDOWCOMPOSITIONATTRIBDATA
	{
		public int Attrib;

		public unsafe void* pvData;

		public nuint cbData;
	}

	public delegate int EnumWindowsProc(nint hwnd, nint data);

	public const uint WINEVENT_OUTOFCONTEXT = 0u;

	public const uint WINEVENT_SKIPOWNPROCESS = 2u;

	public const uint EVENT_SYSTEM_FOREGROUND = 3u;

	public const uint EVENT_SYSTEM_MOVESIZEEND = 11u;

	public const uint EVENT_SYSTEM_MINIMIZESTART = 22u;

	public const uint EVENT_SYSTEM_MINIMIZEEND = 23u;

	public const uint EVENT_OBJECT_DESTROY = 32769u;

	public const uint EVENT_OBJECT_SHOW = 32770u;

	public const uint EVENT_OBJECT_HIDE = 32771u;

	public const uint EVENT_OBJECT_LOCATIONCHANGE = 32779u;

	public const uint EVENT_OBJECT_CLOAKED = 32791u;

	public const uint EVENT_OBJECT_UNCLOAKED = 32792u;

	public const int OBJID_WINDOW = 0;

	public const int CHILDID_SELF = 0;

	public const int DWMWA_CLOAKED = 14;

	public const uint WS_VISIBLE = 268435456u;

	public const uint WS_CHILD = 1073741824u;

	public const int WCA_ACCENT_POLICY = 19;

	public const uint PROCESS_QUERY_LIMITED_INFORMATION = 4096u;

	[DllImport("user32.dll", EntryPoint = "EnumWindows", ExactSpelling = true)]
	public static extern bool EnumWindows(EnumWindowsProc proc, nint data);


	[DllImport("user32.dll", EntryPoint = "GetClassNameW", ExactSpelling = true)]
	public unsafe static extern int GetClassName(nint hwnd, char* name, int max);

	[SkipLocalsInit]
	public static unsafe uint GetWindowThreadProcessId(nint hwnd, out uint processId)
	{
		processId = 0u;
		uint result;
		fixed (uint* _processId_native = &processId)
		{
			result = __PInvoke(hwnd, _processId_native);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(nint __hwnd_native, uint* __processId_native);
	}

	[DllImport("user32.dll", EntryPoint = "IsWindowVisible", ExactSpelling = true)]
	public static extern bool IsWindowVisible(nint hwnd);


	[DllImport("user32.dll", EntryPoint = "IsIconic", ExactSpelling = true)]
	public static extern bool IsIconic(nint hwnd);


	[DllImport("user32.dll", EntryPoint = "IsZoomed", ExactSpelling = true)]
	public static extern bool IsZoomed(nint hwnd);


	[DllImport("user32.dll", EntryPoint = "IsWindow", ExactSpelling = true)]
	public static extern bool IsWindow(nint hwnd);


	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool GetWindowRect(nint hwnd, out Native.RECT rect)
	{
		rect = default(Native.RECT);
		int num;
		fixed (Native.RECT* _rect_native = &rect)
		{
			num = __PInvoke(hwnd, _rect_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "GetWindowRect", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __hwnd_native, Native.RECT* __rect_native);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint MonitorFromWindow(nint hwnd, uint flags);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint GetAncestor(nint hwnd, uint flags);

	[SkipLocalsInit]
	public static unsafe int DwmGetWindowAttribute(nint hwnd, int attr, out int value, int size)
	{
		value = 0;
		int result;
		fixed (int* _value_native = &value)
		{
			result = __PInvoke(hwnd, attr, _value_native, size);
		}
		return result;
		[DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __hwnd_native, int __attr_native, int* __value_native, int __size_native);
	}

	[SkipLocalsInit]
	public static unsafe nint SendMessageTimeout(nint hwnd, uint msg, nint wParam, string lParam, uint flags, uint timeout, out nint result)
	{
		result = 0;
		nint result2;
		fixed (nint* _result_native = &result)
		{
			fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(lParam))
			{
				void* _lParam_native = ptr;
				result2 = __PInvoke(hwnd, msg, wParam, (ushort*)_lParam_native, flags, timeout, _result_native);
			}
		}
		return result2;
		[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(nint __hwnd_native, uint __msg_native, nint __wParam_native, ushort* __lParam_native, uint __flags_native, uint __timeout_native, nint* __result_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool SetWindowCompositionAttribute(nint hwnd, ref WINDOWCOMPOSITIONATTRIBDATA data)
	{
		int num;
		fixed (WINDOWCOMPOSITIONATTRIBDATA* _data_native = &data)
		{
			num = __PInvoke(hwnd, _data_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "SetWindowCompositionAttribute", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __hwnd_native, WINDOWCOMPOSITIONATTRIBDATA* __data_native);
	}

	[SkipLocalsInit]
	public static nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint pid)
	{
		int _inherit_native = (inherit ? 1 : 0);
		return __PInvoke(access, _inherit_native, pid);
		[DllImport("kernel32.dll", EntryPoint = "OpenProcess", ExactSpelling = true)]
		static extern nint __PInvoke(uint __access_native, int __inherit_native, uint __pid_native);
	}

	[DllImport("kernel32.dll", EntryPoint = "CloseHandle", ExactSpelling = true)]
	public static extern bool CloseHandle(nint h);


	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool QueryFullProcessImageName(nint process, uint flags, char* name, ref int size)
	{
		int num;
		fixed (int* _size_native = &size)
		{
			num = __PInvoke(process, flags, name, _size_native);
		}
		return num != 0;
		[DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __process_native, uint __flags_native, char* __name_native, int* __size_native);
	}

	public unsafe static string ClassOf(nint hwnd)
	{
		char* ptr = stackalloc char[128];
		int className = GetClassName(hwnd, ptr, 128);
		if (className <= 0)
		{
			return "";
		}
		return new string(ptr, 0, className);
	}

	public unsafe static string ExeOf(uint pid)
	{
		nint num = OpenProcess(4096u, inherit: false, pid);
		if (num == 0)
		{
			return "";
		}
		try
		{
			char* ptr = stackalloc char[520];
			int size = 520;
			return QueryFullProcessImageName(num, 0u, ptr, ref size) ? Path.GetFileName(new string(ptr, 0, size)) : "";
		}
		finally
		{
			CloseHandle(num);
		}
	}

	public static bool Cloaked(nint hwnd)
	{
		if (DwmGetWindowAttribute(hwnd, 14, out var value, 4) == 0)
		{
			return value != 0;
		}
		return false;
	}
}
