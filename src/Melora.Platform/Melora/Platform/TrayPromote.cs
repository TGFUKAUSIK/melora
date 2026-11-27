using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Melora.Diagnostics;
using Melora.Taskbar;

namespace Melora.Platform;

public static class TrayPromote
{
	private const string Settings = "Control Panel\\NotifyIconSettings";

	private const string Record = "Software\\Melora\\TrayIcons";

	public static bool Supported
	{
		get
		{
			if (Environment.OSVersion.Version.Build < 22000)
			{
				return false;
			}
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Control Panel\\NotifyIconSettings");
				return registryKey != null;
			}
			catch (Exception)
			{
				return false;
			}
		}
	}

	public static int Promote(string exe)
	{
		try
		{
			List<NotifyIconEntry> entries = Entries();
			HashSet<string> done = Done();
			foreach (var (text, value) in TrayPromotion.ToPromote(entries, exe, done, KnownFolder))
			{
				using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Melora\\TrayIcons", writable: true);
				registryKey.SetValue(text, value, RegistryValueKind.String);
				using RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("Control Panel\\NotifyIconSettings\\" + text, writable: true);
				if (registryKey2 != null)
				{
					registryKey2.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
					Log.Info($"tray: icon {text} put on the taskbar (was {value})");
				}
			}
			return TrayPromotion.CountMelora(entries, exe, KnownFolder);
		}
		catch (Exception ex)
		{
			Log.Warn("tray: can't put the icons on the taskbar (" + ex.Message + ")");
			return 0;
		}
	}

	public static void Restore()
	{
		try
		{
			using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Melora\\TrayIcons"))
			{
				if (registryKey == null)
				{
					return;
				}
				string[] valueNames = registryKey.GetValueNames();
				foreach (string text in valueNames)
				{
					try
					{
						using RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("Control Panel\\NotifyIconSettings\\" + text, writable: true);
						if (registryKey2 != null)
						{
							int? num = TrayPromotion.Before((registryKey.GetValue(text) as string) ?? "absent");
							if (num.HasValue)
							{
								int valueOrDefault = num.GetValueOrDefault();
								registryKey2.SetValue("IsPromoted", valueOrDefault, RegistryValueKind.DWord);
							}
							else
							{
								registryKey2.DeleteValue("IsPromoted", throwOnMissingValue: false);
							}
						}
					}
					catch (Exception ex)
					{
						Log.Warn($"tray: icon {text} not put back ({ex.Message})");
					}
				}
			}
			Registry.CurrentUser.DeleteSubKey("Software\\Melora\\TrayIcons", throwOnMissingSubKey: false);
		}
		catch (Exception ex2)
		{
			Log.Warn("tray: icons not put back (" + ex2.Message + ")");
		}
	}

	private static List<NotifyIconEntry> Entries()
	{
		List<NotifyIconEntry> list = new List<NotifyIconEntry>();
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Control Panel\\NotifyIconSettings");
		if (registryKey == null)
		{
			return list;
		}
		string[] subKeyNames = registryKey.GetSubKeyNames();
		foreach (string text in subKeyNames)
		{
			try
			{
				using RegistryKey registryKey2 = registryKey.OpenSubKey(text);
				if (registryKey2 != null)
				{
					list.Add(new NotifyIconEntry(text, registryKey2.GetValue("ExecutablePath") as string, (registryKey2.GetValue("IsPromoted") is int value) ? new int?(value) : ((int?)null)));
				}
			}
			catch (Exception)
			{
			}
		}
		return list;
	}

	private static HashSet<string> Done()
	{
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Melora\\TrayIcons");
		if (registryKey == null)
		{
			return new HashSet<string>();
		}
		HashSet<string> hashSet = new HashSet<string>();
		string[] valueNames = registryKey.GetValueNames();
		foreach (string item in valueNames)
		{
			hashSet.Add(item);
		}
		return hashSet;
	}

	private static string? KnownFolder(Guid id)
	{
		if (SHGetKnownFolderPath(in id, 0u, 0, out var path) != 0)
		{
			if (path != 0)
			{
				Marshal.FreeCoTaskMem(path);
			}
			return null;
		}
		try
		{
			return Marshal.PtrToStringUni(path);
		}
		finally
		{
			Marshal.FreeCoTaskMem(path);
		}
	}

	[SkipLocalsInit]
	private static unsafe int SHGetKnownFolderPath(in Guid id, uint flags, nint token, out nint path)
	{
		path = 0;
		int result;
		fixed (nint* _path_native = &path)
		{
			fixed (Guid* _id_native = &id)
			{
				result = __PInvoke(_id_native, flags, token, _path_native);
			}
		}
		return result;
		[DllImport("shell32.dll", EntryPoint = "SHGetKnownFolderPath", ExactSpelling = true)]
		static extern unsafe int __PInvoke(Guid* __id_native, uint __flags_native, nint __token_native, nint* __path_native);
	}
}
