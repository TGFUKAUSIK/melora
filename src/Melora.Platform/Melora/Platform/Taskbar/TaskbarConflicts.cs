using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using Melora.Diagnostics;

namespace Melora.Platform.Taskbar;

public static class TaskbarConflicts
{
	public static IReadOnlyList<string> Find()
	{
		List<string> list = new List<string>();
		try
		{
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
			if (Directory.Exists(Path.Combine(folderPath, "ExplorerPatcher")) || Key("HKEY_CURRENT_USER\\Software\\ExplorerPatcher"))
			{
				list.Add("ExplorerPatcher");
			}
			if (Directory.Exists(Path.Combine(folderPath, "StartAllBack")) || Key("HKEY_CURRENT_USER\\Software\\StartIsBack"))
			{
				list.Add("StartAllBack");
			}
			if (WindhawkTaskbarMod())
			{
				list.Add("Windhawk");
			}
			if (Process.GetProcessesByName("TranslucentTB").Length != 0)
			{
				list.Add("TranslucentTB");
			}
		}
		catch (Exception ex)
		{
			Log.Warn("taskbar: looking for other taskbar tools: " + ex.Message);
		}
		return list;
	}

	private static bool Key(string path)
	{
		int num = path.IndexOf('\\');
		using RegistryKey registryKey = ((path.Substring(0, num) == "HKEY_CURRENT_USER") ? Registry.CurrentUser : Registry.LocalMachine).OpenSubKey(path.Substring(num + 1));
		return registryKey != null;
	}

	private static bool WindhawkTaskbarMod()
	{
		RegistryView[] array = new RegistryView[2]
		{
			RegistryView.Registry64,
			RegistryView.Registry32
		};
		foreach (RegistryView view in array)
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
			using RegistryKey registryKey2 = registryKey.OpenSubKey("SOFTWARE\\Windhawk\\Engine\\Mods");
			if (registryKey2 == null)
			{
				continue;
			}
			string[] subKeyNames = registryKey2.GetSubKeyNames();
			foreach (string text in subKeyNames)
			{
				if (!text.Contains("taskbar", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				using RegistryKey registryKey3 = registryKey2.OpenSubKey(text);
				object obj = registryKey3?.GetValue("Disabled");
				if (obj is int && (int)obj != 0)
				{
					continue;
				}
				return true;
			}
		}
		string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Windhawk", "Engine", "Mods");
		if (Directory.Exists(path))
		{
			return Directory.EnumerateFiles(path, "*taskbar*", SearchOption.TopDirectoryOnly).Any();
		}
		return false;
	}
}
