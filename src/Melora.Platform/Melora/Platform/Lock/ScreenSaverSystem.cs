using System;
using System.CodeDom.Compiler;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Security;
using Microsoft.Win32;
using Melora.Diagnostics;
using Melora.ScreenSaver;

namespace Melora.Platform.Lock;

public sealed partial class ScreenSaverSystem : IScreenSaverSystem
{
	private const string Desktop = "Control Panel\\Desktop";

	private const string Policy = "Software\\Policies\\Microsoft\\Windows\\Control Panel\\Desktop";

	private const uint SPI_GETSCREENSAVETIMEOUT = 14u;

	private const uint SPI_SETSCREENSAVETIMEOUT = 15u;

	private const uint SPI_GETSCREENSAVEACTIVE = 16u;

	private const uint SPI_SETSCREENSAVEACTIVE = 17u;

	private const uint SPI_GETSCREENSAVESECURE = 118u;

	private const uint SPI_SETSCREENSAVESECURE = 119u;

	private const uint SPIF_UPDATEINIFILE = 1u;

	private const uint SPIF_SENDCHANGE = 2u;

	public string? Get(string name)
	{
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Control Panel\\Desktop");
		object obj = registryKey?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
		return (obj != null) ? Convert.ToString(obj, CultureInfo.InvariantCulture) : null;
	}

	public void Set(string name, string? value)
	{
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Control Panel\\Desktop", writable: true);
		if (value == null)
		{
			registryKey.DeleteValue(name, throwOnMissingValue: false);
		}
		else
		{
			registryKey.SetValue(name, value, RegistryValueKind.String);
		}
	}

	public unsafe ScreenSaverLive Live()
	{
		int num = 0;
		int timeOutSeconds = 0;
		int num2 = 0;
		SystemParametersInfo(16u, 0u, (nint)(&num), 0u);
		SystemParametersInfo(14u, 0u, (nint)(&timeOutSeconds), 0u);
		SystemParametersInfo(118u, 0u, (nint)(&num2), 0u);
		return new ScreenSaverLive(num != 0, timeOutSeconds, num2 != 0);
	}

	public bool SetLive(ScreenSaverLive live, bool persist, bool broadcast)
	{
		uint num = (persist ? 1u : 0u);
		bool flag = SystemParametersInfo(15u, (uint)Math.Max(1, live.TimeOutSeconds), 0, num);
		bool flag2 = SystemParametersInfo(119u, live.Secure ? 1u : 0u, 0, num);
		bool flag3 = SystemParametersInfo(17u, live.Active ? 1u : 0u, 0, num | (uint)(broadcast ? 2 : 0));
		if (!(flag && flag2 && flag3))
		{
			Log.Warn($"screen saver: SystemParametersInfo refused{(flag ? "" : " the timeout")}{(flag2 ? "" : " the password")}{(flag3 ? "" : " the switch")} (error {Marshal.GetLastPInvokeError()})");
		}
		return flag && flag2 && flag3;
	}

	public string ShortPath(string path)
	{
		if (!path.Contains(' '))
		{
			return path;
		}
		char[] array = new char[1024];
		uint shortPathName = GetShortPathName(path, array, (uint)array.Length);
		string obj = ((shortPathName != 0 && shortPathName < array.Length) ? new string(array, 0, (int)shortPathName) : path);
		if (obj.Contains(' '))
		{
			Log.Warn("screen saver: Melora's folder has a space and no short name; the long path is used");
		}
		return obj;
	}

	public bool PolicySets(string name)
	{
		if (!PolicyIn(Registry.CurrentUser, name))
		{
			return PolicyIn(Registry.LocalMachine, name);
		}
		return true;
	}

	private static bool PolicyIn(RegistryKey hive, string name)
	{
		try
		{
			using RegistryKey registryKey = hive.OpenSubKey("Software\\Policies\\Microsoft\\Windows\\Control Panel\\Desktop");
			return registryKey?.GetValue(name) != null;
		}
		catch (Exception ex) when (((ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException) ? 1 : 0) != 0)
		{
			return false;
		}
	}

	[DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", ExactSpelling = true, SetLastError = true)]
	private static extern bool SystemParametersInfo(uint action, uint uiParam, nint pvParam, uint winIni);


	[SkipLocalsInit]
	private static unsafe uint GetShortPathName(string longPath, [Out] char[] shortPath, uint size)
	{
		uint result;
		fixed (char* ptr = &ArrayMarshaller<char, char>.ManagedToUnmanagedIn.GetPinnableReference(shortPath))
		{
			void* _shortPath_native = ptr;
			fixed (char* ptr2 = &Utf16StringMarshaller.GetPinnableReference(longPath))
			{
				void* _longPath_native = ptr2;
				result = __PInvoke((ushort*)_longPath_native, (char*)_shortPath_native, size);
			}
		}
		return result;
		[DllImport("kernel32.dll", EntryPoint = "GetShortPathNameW", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(ushort* __longPath_native, char* __shortPath_native, uint __size_native);
	}
}
