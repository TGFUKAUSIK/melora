using System;
using System.IO;
using Microsoft.Win32;

namespace Melora.Platform;

public static class LoginItem
{
	private const string Key = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string Name = "Melora";

	private const string Approved = "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run";

	public static bool IsOn()
	{
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
		if (!(registryKey?.GetValue("Melora") is string))
		{
			return false;
		}
		using RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run");
		return !(registryKey2?.GetValue("Melora") is byte[] array) || array.Length <= 0 || (array[0] & 1) == 0;
	}

	public static void Set(bool on, string exe)
	{
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true);
		if (on)
		{
			registryKey.SetValue("Melora", "\"" + exe + "\" --login");
		}
		else
		{
			registryKey.DeleteValue("Melora", throwOnMissingValue: false);
		}
		using RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run", writable: true);
		registryKey2?.DeleteValue("Melora", throwOnMissingValue: false);
	}

	public static string? Follow(string exe)
	{
		if (!IsOn())
		{
			return null;
		}
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true);
		if (!(registryKey?.GetValue("Melora") is string text))
		{
			return null;
		}
		string text2 = "\"" + exe + "\" --login";
		if (string.Equals(text, text2, StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		registryKey.SetValue("Melora", text2);
		return text;
	}

	public static string StartPath()
	{
		string text = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "Melora.exe");
		string directoryName = Path.GetDirectoryName(Path.GetDirectoryName(text));
		if (directoryName != null && File.Exists(Path.Combine(directoryName, "Update.exe")) && File.Exists(Path.Combine(directoryName, "Melora.exe")))
		{
			return Path.Combine(directoryName, "Melora.exe");
		}
		return text;
	}
}
