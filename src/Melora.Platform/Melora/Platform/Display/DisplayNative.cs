using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Melora.Platform.Display;

internal static class DisplayNative
{
	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	public struct PHYSICAL_MONITOR
	{
		public nint hPhysicalMonitor;

		public unsafe fixed char szPhysicalMonitorDescription[128];
	}

	public struct POWERBROADCAST_SETTING
	{
		public Guid PowerSetting;

		public uint DataLength;

		public byte Data;
	}

	public struct LASTINPUTINFO
	{
		public uint cbSize;

		public uint dwTime;
	}

	public delegate int EnumWindowsProc(nint hwnd, nint data);

	public const uint WM_POWERBROADCAST = 536u;

	public const nint PBT_APMRESUMESUSPEND = 7;

	public const nint PBT_APMRESUMEAUTOMATIC = 18;

	public const nint PBT_POWERSETTINGCHANGE = 32787;

	public const int SW_MINIMIZE = 6;

	public const int SW_RESTORE = 9;

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool GetNumberOfPhysicalMonitorsFromHMONITOR(nint monitor, out uint count)
	{
		count = 0u;
		int num;
		fixed (uint* _count_native = &count)
		{
			num = __PInvoke(monitor, _count_native);
		}
		return num != 0;
		[DllImport("dxva2.dll", EntryPoint = "GetNumberOfPhysicalMonitorsFromHMONITOR", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __monitor_native, uint* __count_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool GetPhysicalMonitorsFromHMONITOR(nint monitor, uint count, PHYSICAL_MONITOR* monitors)
	{
		return __PInvoke(monitor, count, monitors) != 0;
		[DllImport("dxva2.dll", EntryPoint = "GetPhysicalMonitorsFromHMONITOR", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __monitor_native, uint __count_native, PHYSICAL_MONITOR* __monitors_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool DestroyPhysicalMonitors(uint count, PHYSICAL_MONITOR* monitors)
	{
		return __PInvoke(count, monitors) != 0;
		[DllImport("dxva2.dll", EntryPoint = "DestroyPhysicalMonitors", ExactSpelling = true)]
		static extern unsafe int __PInvoke(uint __count_native, PHYSICAL_MONITOR* __monitors_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool GetMonitorBrightness(nint physical, out uint min, out uint current, out uint max)
	{
		min = 0u;
		current = 0u;
		max = 0u;
		int num;
		fixed (uint* _max_native = &max)
		{
			fixed (uint* _current_native = &current)
			{
				fixed (uint* _min_native = &min)
				{
					num = __PInvoke(physical, _min_native, _current_native, _max_native);
				}
			}
		}
		return num != 0;
		[DllImport("dxva2.dll", EntryPoint = "GetMonitorBrightness", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __physical_native, uint* __min_native, uint* __current_native, uint* __max_native);
	}

	[DllImport("dxva2.dll", EntryPoint = "SetMonitorBrightness", ExactSpelling = true)]
	public static extern bool SetMonitorBrightness(nint physical, uint value);


	[SkipLocalsInit]
	public static unsafe nint RegisterPowerSettingNotification(nint recipient, in Guid setting, uint flags)
	{
		nint result;
		fixed (Guid* _setting_native = &setting)
		{
			result = __PInvoke(recipient, _setting_native, flags);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "RegisterPowerSettingNotification", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(nint __recipient_native, Guid* __setting_native, uint __flags_native);
	}

	[DllImport("user32.dll", EntryPoint = "UnregisterPowerSettingNotification", ExactSpelling = true)]
	public static extern bool UnregisterPowerSettingNotification(nint handle);


	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern short GetAsyncKeyState(int key);

	[DllImport("user32.dll", ExactSpelling = true)]
	public static extern int GetSystemMetrics(int index);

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
	public static extern uint GetTickCount();

	[DllImport("user32.dll", EntryPoint = "EnumWindows", ExactSpelling = true)]
	public static extern bool EnumWindows(EnumWindowsProc proc, nint data);


	[SkipLocalsInit]
	public static unsafe nint FindWindowEx(nint parent, nint after, string? cls, string? name)
	{
		nint result;
		fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(name))
		{
			void* _name_native = ptr;
			fixed (char* ptr2 = &Utf16StringMarshaller.GetPinnableReference(cls))
			{
				void* _cls_native = ptr2;
				result = __PInvoke(parent, after, (ushort*)_cls_native, (ushort*)_name_native);
			}
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "FindWindowExW", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(nint __parent_native, nint __after_native, ushort* __cls_native, ushort* __name_native);
	}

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

	[DllImport("user32.dll", EntryPoint = "IsWindow", ExactSpelling = true)]
	public static extern bool IsWindow(nint hwnd);


	[DllImport("user32.dll", EntryPoint = "IsIconic", ExactSpelling = true)]
	public static extern bool IsIconic(nint hwnd);


	public unsafe static string ClassOf(nint hwnd)
	{
		char* ptr = stackalloc char[64];
		int className = GetClassName(hwnd, ptr, 64);
		if (className <= 0)
		{
			return "";
		}
		return new string(ptr, 0, className);
	}
}
