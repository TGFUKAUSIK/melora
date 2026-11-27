using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Melora.Platform.Lock;

public static class LockNative
{
	public struct KBDLLHOOKSTRUCT
	{
		public uint vkCode;

		public uint scanCode;

		public uint flags;

		public uint time;

		public nuint dwExtraInfo;
	}

	public struct MSLLHOOKSTRUCT
	{
		public Native.POINT pt;

		public uint mouseData;

		public uint flags;

		public uint time;

		public nuint dwExtraInfo;
	}

	public delegate nint HookProc(int code, nint wParam, nint lParam);

	public struct KEYBDINPUT
	{
		public ushort wVk;

		public ushort wScan;

		public uint dwFlags;

		public uint time;

		public nuint dwExtraInfo;
	}

	public struct MOUSEINPUT
	{
		public int dx;

		public int dy;

		public uint mouseData;

		public uint dwFlags;

		public uint time;

		public nuint dwExtraInfo;
	}

	[StructLayout(LayoutKind.Explicit)]
	public struct INPUTUNION
	{
		[FieldOffset(0)]
		public MOUSEINPUT mi;

		[FieldOffset(0)]
		public KEYBDINPUT ki;
	}

	public struct INPUT
	{
		public uint type;

		public INPUTUNION u;
	}

	public struct LASTINPUTINFO
	{
		public uint cbSize;

		public uint dwTime;
	}

	public const int WH_KEYBOARD_LL = 13;

	public const int WH_MOUSE_LL = 14;

	public const uint WM_KEYDOWN = 256u;

	public const uint WM_KEYUP = 257u;

	public const uint WM_SYSKEYDOWN = 260u;

	public const uint WM_SYSKEYUP = 261u;

	public const uint WM_LBUTTONDOWN = 513u;

	public const uint WM_LBUTTONUP = 514u;

	public const uint WM_RBUTTONDOWN = 516u;

	public const uint WM_RBUTTONUP = 517u;

	public const uint WM_MBUTTONDOWN = 519u;

	public const uint WM_MBUTTONUP = 520u;

	public const uint WM_MOUSEWHEEL = 522u;

	public const uint WM_XBUTTONDOWN = 523u;

	public const uint WM_XBUTTONUP = 524u;

	public const uint WM_MOUSEHWHEEL = 526u;

	public const uint WM_QUIT = 18u;

	public const uint LLKHF_INJECTED = 16u;

	public const nuint MaskMarker = 1313622833u;

	public const uint INPUT_KEYBOARD = 1u;

	public const uint KEYEVENTF_KEYUP = 2u;

	public const uint EVENT_SYSTEM_FOREGROUND = 3u;

	public const uint WINEVENT_OUTOFCONTEXT = 0u;

	public const uint WINEVENT_SKIPOWNPROCESS = 2u;

	public const int SM_CXDOUBLECLK = 36;

	public const int SM_CYDOUBLECLK = 37;

	public const uint WM_WTSSESSION_CHANGE = 689u;

	public const uint WTS_SESSION_LOCK = 7u;

	public const uint WTS_SESSION_UNLOCK = 8u;

	public const uint WM_ENDSESSION = 22u;

	public const uint ES_CONTINUOUS = 2147483648u;

	public const uint ES_DISPLAY_REQUIRED = 2u;

	public const uint SND_ASYNC = 1u;

	public const uint SND_NODEFAULT = 2u;

	public const uint SND_MEMORY = 4u;

	[SkipLocalsInit]
	public static unsafe uint SendInput(uint count, INPUT* inputs, int size)
	{
		Marshal.SetLastSystemError(0);
		uint result = __PInvoke(count, inputs, size);
		Marshal.SetLastPInvokeError(Marshal.GetLastSystemError());
		return result;
		[DllImport("user32.dll", EntryPoint = "SendInput", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(uint __count_native, INPUT* __inputs_native, int __size_native);
	}

	[DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", ExactSpelling = true, SetLastError = true)]
	public static extern nint SetWindowsHookEx(int id, HookProc proc, nint module, uint thread);


	[DllImport("user32.dll", EntryPoint = "UnhookWindowsHookEx", ExactSpelling = true)]
	public static extern bool UnhookWindowsHookEx(nint hook);


	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern short GetAsyncKeyState(int vk);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint WindowFromPoint(Native.POINT p);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern nint GetAncestor(nint hwnd, uint flags);

	[DllImport("user32.dll", EntryPoint = "PostThreadMessageW", ExactSpelling = true)]
	public static extern bool PostThreadMessage(uint thread, uint msg, nint w, nint l);


	[DllImport("kernel32.dll", ExactSpelling = true)]
	public static extern uint GetCurrentThreadId();

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern uint GetDoubleClickTime();

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool GetLastInputInfo(ref LASTINPUTINFO info)
	{
		int num;
		fixed (LASTINPUTINFO* _info_native = &info)
		{
			num = __PInvoke(_info_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "GetLastInputInfo", ExactSpelling = true)]
		static extern unsafe int __PInvoke(LASTINPUTINFO* __info_native);
	}

	[DllImport("kernel32.dll", ExactSpelling = true)]
	public static extern ulong GetTickCount64();

	public unsafe static TimeSpan IdleTime()
	{
		LASTINPUTINFO info = new LASTINPUTINFO
		{
			cbSize = (uint)sizeof(LASTINPUTINFO)
		};
		if (!GetLastInputInfo(ref info))
		{
			return TimeSpan.Zero;
		}
		return TimeSpan.FromMilliseconds((uint)((int)GetTickCount64() - (int)info.dwTime));
	}

	[DllImport("wtsapi32.dll", EntryPoint = "WTSRegisterSessionNotification", ExactSpelling = true)]
	public static extern bool WTSRegisterSessionNotification(nint hwnd, uint flags);


	[DllImport("wtsapi32.dll", EntryPoint = "WTSUnRegisterSessionNotification", ExactSpelling = true)]
	public static extern bool WTSUnRegisterSessionNotification(nint hwnd);


	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool WTSQuerySessionInformation(nint server, int session, int infoClass, out nint buffer, out uint bytes)
	{
		buffer = 0;
		bytes = 0u;
		int num;
		fixed (uint* _bytes_native = &bytes)
		{
			fixed (nint* _buffer_native = &buffer)
			{
				num = __PInvoke(server, session, infoClass, _buffer_native, _bytes_native);
			}
		}
		return num != 0;
		[DllImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __server_native, int __session_native, int __infoClass_native, nint* __buffer_native, uint* __bytes_native);
	}

	[DllImport("wtsapi32.dll", ExactSpelling = true)]
	public static extern void WTSFreeMemory(nint memory);

	public static bool? SessionIsLocked()
	{
		if (!WTSQuerySessionInformation(0, -1, 25, out var buffer, out var bytes) || buffer == 0)
		{
			return null;
		}
		try
		{
			if (bytes < 20 || Marshal.ReadInt32(buffer) != 1)
			{
				return null;
			}
			return Marshal.ReadInt32(buffer, 16) switch
			{
				0 => true, 
				1 => false, 
				_ => null, 
			};
		}
		finally
		{
			WTSFreeMemory(buffer);
		}
	}

	[DllImport("kernel32.dll", ExactSpelling = true)]
	public static extern uint SetThreadExecutionState(uint flags);

	[DllImport("winmm.dll", EntryPoint = "PlaySoundW", ExactSpelling = true)]
	public static extern bool PlaySound(nint sound, nint module, uint flags);

}
