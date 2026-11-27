using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Melora.Diagnostics;

namespace Melora.Platform.Audio;

public static class PlayerProcess
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct ProcessEntry
	{
		public uint dwSize;

		public uint cntUsage;

		public uint th32ProcessID;

		public nint th32DefaultHeapID;

		public uint th32ModuleID;

		public uint cntThreads;

		public uint th32ParentProcessID;

		public int pcPriClassBase;

		public uint dwFlags;

		public unsafe fixed char szExeFile[260];
	}

	private static readonly Dictionary<string, string> exes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["Spotify"] = "Spotify",
		["Chrome"] = "chrome",
		["Edge"] = "msedge",
		["Firefox"] = "firefox",
		["Brave"] = "brave",
		["Opera"] = "opera",
		["Vivaldi"] = "vivaldi",
		["Arc"] = "Arc",
		["VLC"] = "vlc",
		["foobar2000"] = "foobar2000",
		["MusicBee"] = "MusicBee",
		["AIMP"] = "AIMP",
		["iTunes"] = "iTunes",
		["Apple Music"] = "AppleMusic",
		["TIDAL"] = "TIDAL",
		["Deezer"] = "Deezer",
		["Amazon Music"] = "Amazon Music",
		["Yandex"] = "browser",
		["TelegramDesktop"] = "Telegram"
	};

	public static uint Find(string? aumid, string? app)
	{
		try
		{
			List<(uint, uint, string)> source = Snapshot();
			List<(uint, uint, string)> list = new List<(uint, uint, string)>();
			string exe = null;
			string value;
			if (aumid != null && aumid.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
			{
				exe = Path.GetFileName(aumid);
			}
			else if (app != null && exes.TryGetValue(app, out value))
			{
				exe = value + ".exe";
			}
			if (exe != null)
			{
				list = source.Where<(uint, uint, string)>(((uint pid, uint parent, string exe) p) => p.exe.Equals(exe, StringComparison.OrdinalIgnoreCase)).ToList();
			}
			if (list.Count == 0 && aumid != null && aumid.Contains('!'))
			{
				list = source.Where<(uint, uint, string)>(((uint pid, uint parent, string exe) p) => AppIdentity.KeyOf(p.pid) == aumid).ToList();
			}
			if (list.Count == 0)
			{
				return 0u;
			}
			HashSet<uint> ids = list.Select<(uint, uint, string), uint>(((uint pid, uint parent, string exe) p) => p.pid).ToHashSet();
			uint item = list.FirstOrDefault<(uint, uint, string)>(((uint pid, uint parent, string exe) p) => !ids.Contains(p.parent)).Item1;
			return (item != 0) ? item : list[0].Item1;
		}
		catch (Exception ex)
		{
			Log.Warn("beat: finding the player's process: " + ex.Message);
			return 0u;
		}
	}

	private unsafe static List<(uint pid, uint parent, string exe)> Snapshot()
	{
		List<(uint, uint, string)> list = new List<(uint, uint, string)>();
		nint num = CreateToolhelp32Snapshot(2u, 0u);
		if (num == -1)
		{
			return list;
		}
		try
		{
			ProcessEntry e = new ProcessEntry
			{
				dwSize = (uint)sizeof(ProcessEntry)
			};
			bool flag = Process32FirstW(num, ref e);
			while (flag)
			{
				list.Add((e.th32ProcessID, e.th32ParentProcessID, new string(e.szExeFile)));
				flag = Process32NextW(num, ref e);
			}
			return list;
		}
		finally
		{
			AudioNative.CloseHandle(num);
		}
	}

	[DllImport("kernel32.dll", ExactSpelling = true)]
	private static extern nint CreateToolhelp32Snapshot(uint flags, uint pid);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool Process32FirstW(nint snap, ref ProcessEntry e)
	{
		int num;
		fixed (ProcessEntry* _e_native = &e)
		{
			num = __PInvoke(snap, _e_native);
		}
		return num != 0;
		[DllImport("kernel32.dll", EntryPoint = "Process32FirstW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __snap_native, ProcessEntry* __e_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool Process32NextW(nint snap, ref ProcessEntry e)
	{
		int num;
		fixed (ProcessEntry* _e_native = &e)
		{
			num = __PInvoke(snap, _e_native);
		}
		return num != 0;
		[DllImport("kernel32.dll", EntryPoint = "Process32NextW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __snap_native, ProcessEntry* __e_native);
	}
}
