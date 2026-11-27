using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

internal static class AudioNative
{
	public const uint PROCESS_QUERY_LIMITED_INFORMATION = 4096u;

	public const uint SYNCHRONIZE = 1048576u;

	public const int APPMODEL_ERROR_NO_APPLICATION = 15703;

	public const int ERROR_INSUFFICIENT_BUFFER = 122;

	[SkipLocalsInit]
	public static unsafe int PropVariantClear(ref PropVariant value)
	{
		int result;
		fixed (PropVariant* _value_native = &value)
		{
			result = __PInvoke(_value_native);
		}
		return result;
		[DllImport("ole32.dll", EntryPoint = "PropVariantClear", ExactSpelling = true)]
		static extern unsafe int __PInvoke(PropVariant* __value_native);
	}

	[SkipLocalsInit]
	public static nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint processId)
	{
		int _inherit_native = (inherit ? 1 : 0);
		Marshal.SetLastSystemError(0);
		nint result = __PInvoke(access, _inherit_native, processId);
		Marshal.SetLastPInvokeError(Marshal.GetLastSystemError());
		return result;
		[DllImport("kernel32.dll", EntryPoint = "OpenProcess", ExactSpelling = true)]
		static extern nint __PInvoke(uint __access_native, int __inherit_native, uint __processId_native);
	}

	[DllImport("kernel32.dll", EntryPoint = "CloseHandle", ExactSpelling = true)]
	public static extern bool CloseHandle(nint handle);


	[DllImport("kernel32.dll", ExactSpelling = true)]
	public static extern uint WaitForSingleObject(nint handle, uint milliseconds);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static unsafe bool QueryFullProcessImageName(nint process, uint flags, char* name, ref uint size)
	{
		int num;
		int lastSystemError;
		fixed (uint* _size_native = &size)
		{
			Marshal.SetLastSystemError(0);
			num = __PInvoke(process, flags, name, _size_native);
			lastSystemError = Marshal.GetLastSystemError();
		}
		bool result = num != 0;
		Marshal.SetLastPInvokeError(lastSystemError);
		return result;
		[DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __process_native, uint __flags_native, char* __name_native, uint* __size_native);
	}

	[SkipLocalsInit]
	public static unsafe int GetApplicationUserModelId(nint process, ref uint length, char* aumid)
	{
		int result;
		fixed (uint* _length_native = &length)
		{
			result = __PInvoke(process, _length_native, aumid);
		}
		return result;
		[DllImport("kernel32.dll", EntryPoint = "GetApplicationUserModelId", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __process_native, uint* __length_native, char* __aumid_native);
	}

	[SkipLocalsInit]
	public static unsafe int WindowsCreateString(char* source, uint length, out nint hstring)
	{
		hstring = 0;
		int result;
		fixed (nint* _hstring_native = &hstring)
		{
			result = __PInvoke(source, length, _hstring_native);
		}
		return result;
		[DllImport("combase.dll", EntryPoint = "WindowsCreateString", ExactSpelling = true)]
		static extern unsafe int __PInvoke(char* __source_native, uint __length_native, nint* __hstring_native);
	}

	[DllImport("combase.dll", ExactSpelling = true)]
	public static extern int WindowsDeleteString(nint hstring);

	[SkipLocalsInit]
	public unsafe static char* WindowsGetStringRawBuffer(nint hstring, out uint length)
	{
		length = 0u;
		char* result;
		fixed (uint* _length_native = &length)
		{
			result = __PInvoke(hstring, _length_native);
		}
		return result;
		[DllImport("combase.dll", EntryPoint = "WindowsGetStringRawBuffer", ExactSpelling = true)]
		static extern unsafe char* __PInvoke(nint __hstring_native, uint* __length_native);
	}

	[SkipLocalsInit]
	public static unsafe int RoGetActivationFactory(nint classId, in Guid iid, out nint factory)
	{
		factory = 0;
		int result;
		fixed (nint* _factory_native = &factory)
		{
			fixed (Guid* _iid_native = &iid)
			{
				result = __PInvoke(classId, _iid_native, _factory_native);
			}
		}
		return result;
		[DllImport("combase.dll", EntryPoint = "RoGetActivationFactory", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __classId_native, Guid* __iid_native, nint* __factory_native);
	}
}
