using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using Melora.Diagnostics;
using Melora.Launch;
using Melora.Platform;
using Melora.Platform.Audio;
using Melora.Platform.Lock;
using Melora.Platform.Taskbar;
using Melora.ScreenSaver;
using Melora.Settings;
using Melora.Storage;
using Melora.Wallpapers;
using Velopack;
using Velopack.Locators;

namespace Melora.App;

internal static class Program
{
	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool AttachConsole(int processId)
	{
		return __PInvoke(processId) != 0;
		[DllImport("kernel32.dll", EntryPoint = "AttachConsole", ExactSpelling = true)]
		static extern int __PInvoke(int __processId_native);
	}

	[STAThread]
	private static int Main(string[] args)
	{
		int? num = CoverEnlarger.Helper(args);
		if (num.HasValue)
		{
			int valueOrDefault = num.GetValueOrDefault();
			Console.Out.Flush();
			TerminateProcess(GetCurrentProcess(), (uint)valueOrDefault);
			return valueOrDefault;
		}
		num = ScreenSaverProtocol.HostPid(args);
		if (num.HasValue)
		{
			int valueOrDefault2 = num.GetValueOrDefault();
			ScreenSaverHost.Run(valueOrDefault2);
			TerminateProcess(GetCurrentProcess(), 0u);
			return 0;
		}
		if (args.Any((string a) => a.StartsWith("--veloapp-", StringComparison.Ordinal)))
		{
			if ((((ReadOnlySpan<string>)args).Contains("--veloapp-install") || ((ReadOnlySpan<string>)args).Contains("--veloapp-updated")) && SingleInstance.WaitForTheOtherToEnd(TimeSpan.Zero))
			{
				MoveData("installer step");
			}
			Log.Info("installer step: " + string.Join(' ', args));
		}
		bool restartedByUpdater = false;
		VelopackApp.Build().SetAutoApplyOnStartup(autoApply: false).OnRestarted(delegate
		{
			restartedByUpdater = true;
		})
			.OnBeforeUninstallFastCallback(delegate
			{
				SingleInstance.WakeTheOther("Melora.Tray", quit: true, SingleInstance.QuitAsker.Uninstall);
				if (!SingleInstance.WaitForTheOtherToEnd(TimeSpan.FromSeconds(10L)))
				{
					Log.Warn("uninstall: the running Melora didn't end within 10 s");
				}
				try
				{
					LoginItem.Set(on: false, "");
				}
				catch (Exception e)
				{
					Log.Error("uninstall: login item", e);
				}
				HashSet<string> keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				App.RestoreSpanForUninstall();
				WallpaperForUninstall(keep);
				if (XamlTaskbar.CleanCopies(all: true).Count == 0)
				{
					Log.Info("uninstall: the taskbar's XAML part copies are gone");
				}
				TrayPromote.Restore();
				App.RestoreScreenSaverForUninstall();
				LockScreenPictureForUninstall(keep);
				DeleteData(keep);
			})
			.OnBeforeUpdateFastCallback(delegate
			{
				SingleInstance.WakeTheOther("Melora.Tray", quit: true, SingleInstance.QuitAsker.Update);
			})
			.Run();
		if (((ReadOnlySpan<string>)args).Contains("--audio-probe"))
		{
			if (!Console.IsOutputRedirected)
			{
				AttachConsole(-1);
			}
			Log.ConsoleOnly = true;
			try
			{
				Console.WriteLine(AudioProbe.Describe());
			}
			catch (Exception value)
			{
				Console.Error.WriteLine($"audio probe failed: {value}");
				return 1;
			}
			return 0;
		}
		if (((ReadOnlySpan<string>)args).Contains("--weather-demo"))
		{
			if (!Console.IsOutputRedirected)
			{
				AttachConsole(-1);
			}
			Log.ConsoleOnly = true;
			bool num2 = SingleInstance.AskWeatherDemo("Melora.Tray");
			Console.WriteLine(num2 ? "weather demo: asked the running Melora — rain for 15 s, then snow for 15 s" : "weather demo: Melora isn't running, so there's nothing to show it on");
			return (!num2) ? 1 : 0;
		}
		num = LyricsHost.Check(args);
		if (num.HasValue)
		{
			return num.GetValueOrDefault();
		}
		num = RenderCli.CoverCheck(args);
		if (num.HasValue)
		{
			return num.GetValueOrDefault();
		}
		int num3 = Array.FindIndex(args, (string a) => ((ReadOnlySpan<string>)RenderCli.Flags).Contains(a));
		if (num3 >= 0)
		{
			Log.ConsoleOnly = true;
			if (num3 + 1 >= args.Length)
			{
				Console.Error.WriteLine("usage: Melora.exe " + args[num3] + " <folder> [--demo]");
				return 2;
			}
			return RenderCli.Run(args[num3], args[num3 + 1], ((ReadOnlySpan<string>)args).Contains("--demo"));
		}
		bool flag = ((ReadOnlySpan<string>)args).Contains("--quit");
		bool flag2 = ((ReadOnlySpan<string>)args).Contains("--screen-saver-settings");
		StartKind startKind = StartKinds.Of(args, restartedByUpdater);
		using SingleInstance singleInstance = new SingleInstance();
		if (!singleInstance.IsFirst || flag)
		{
			if (!flag && flag2)
			{
				return (!SingleInstance.AskScreenSaver("Melora.Tray", 2, 0)) ? 1 : 0;
			}
			if (!flag && !StartKinds.Opens(startKind))
			{
				Log.Info($"started again ({startKind}) while running: nothing to show");
				return 0;
			}
			return (!(SingleInstance.WakeTheOther("Melora.Tray", flag) || flag)) ? 1 : 0;
		}
		MoveData("start");
		Log.Info($"Melora {typeof(Program).Assembly.GetName().Version} starting on Windows {Environment.OSVersion.Version}");
		AppDomain.CurrentDomain.UnhandledException += delegate(object _, UnhandledExceptionEventArgs e)
		{
			Log.Error((e.ExceptionObject is Exception e2) ? ("unhandled (" + Log.Where(e2) + ")") : "unhandled", e.ExceptionObject as Exception);
		};
		Log.Info($"started: {startKind}");
		new App(((ReadOnlySpan<string>)args).Contains("--demo"))
		{
			ScreenSaverSettingsAtStart = flag2,
			Start = startKind
		}.Run();
		string reason = Quitting.Reason;
		Log.Info((reason != null) ? ("quit (" + reason + "): everything put back") : "quitting: the message loop ended with no reason given");
		singleInstance.Dispose();
		if (App.RestartAfterQuit)
		{
			try
			{
				using (Process.Start(new ProcessStartInfo(Environment.ProcessPath, "--restarted")
				{
					UseShellExecute = false,
					WorkingDirectory = AppContext.BaseDirectory
				}))
				{
				}
				Log.Info("graphics: a new Melora started in this one's place");
			}
			catch (Exception e)
			{
				Log.Error("graphics: the new Melora didn't start", e);
			}
		}
		TerminateProcess(GetCurrentProcess(), 0u);
		return 0;
	}

	[DllImport("kernel32.dll")]
	private static extern nint GetCurrentProcess();

	[DllImport("kernel32.dll")]
	private static extern bool TerminateProcess(nint process, uint code);

	private static void MoveData(string when)
	{
		DataMove.Result result;
		try
		{
			result = DataMove.Run(MeloraData.OldRoot, MeloraData.Root, MeloraData.Items);
		}
		catch (Exception e)
		{
			Log.Error("data: not brought over", e);
			return;
		}
		if (result.Done.Count > 0 || result.Failed.Count > 0)
		{
			Log.Info($"data ({when}): {result} — from {MeloraData.OldRoot} to {MeloraData.Root}");
		}
		string text = Melora.Platform.DesktopWallpaper.RecordedPicture();
		string text2 = ((text.Length > 0) ? MeloraData.Follow(text) : text);
		bool flag = text2 != text && File.Exists(text2);
		if (!result.Moved && !flag)
		{
			return;
		}
		try
		{
			Log.Info("data: the desktop's picture — " + Melora.Platform.DesktopWallpaper.FollowMovedPictures((string p) => DataMove.Follow(result.Done, p)));
		}
		catch (Exception e2)
		{
			Log.Error("data: the desktop's picture", e2);
		}
	}

	private static List<string> MeloraFolders()
	{
		List<string> list = new List<string>
		{
			MeloraData.Root,
			MeloraData.OldRoot
		};
		try
		{
			string root = VelopackLocator.Current.RootAppDir;
			if (root != null && root.Length > 0 && !list.Any((string f) => string.Equals(Path.GetFullPath(f), Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase)))
			{
				list.Add(root);
			}
		}
		catch (Exception ex)
		{
			Log.Warn("uninstall: Velopack's folder not known (" + ex.Message + ")");
		}
		return list;
	}

	private static void LockScreenPictureForUninstall(HashSet<string> keep)
	{
		try
		{
			MeloraSettings kept = new SettingsStore(SettingsStore.DefaultPath, readOnly: true).Load();
			string text = MeloraData.Locate(Text("lockScreenOriginal"), File.Exists);
			var (text2, flag) = LockScreenBackground.PutBackForUninstall(text, Text("lockScreenChanged") == "1", WallpaperRescue.KeepFolder);
			Log.Info("uninstall: the lock screen's picture — " + text2);
			if (!flag)
			{
				KeepHolding(keep, new global::_003C_003Ez__ReadOnlySingleElementList<string>(text));
			}
			string? Text(string key)
			{
				Dictionary<string, JsonElement>? other = kept.Other;
				if (other == null || !other.TryGetValue(key, out var value) || value.ValueKind != JsonValueKind.String)
				{
					return null;
				}
				return value.GetString();
			}
		}
		catch (Exception e)
		{
			Log.Error("uninstall: the lock screen's picture", e);
			keep.Add("LockScreen");
		}
	}

	private static void WallpaperForUninstall(HashSet<string> keep)
	{
		try
		{
			var (text, paths) = Melora.Platform.DesktopWallpaper.KeepPicturesOutOf(MeloraFolders(), WallpaperRescue.KeepFolder);
			Log.Info("uninstall: wallpaper — " + text);
			KeepHolding(keep, paths);
		}
		catch (Exception e)
		{
			Log.Error("uninstall: wallpaper", e);
			keep.Add("Wallpapers");
		}
	}

	private static void KeepHolding(HashSet<string> keep, IEnumerable<string?> paths)
	{
		foreach (string path in paths)
		{
			string text = MeloraData.ItemHolding(path);
			if (text != null)
			{
				keep.Add(text);
			}
		}
	}

	private static void DeleteData(IReadOnlySet<string> keep)
	{
		string root = MeloraData.Root;
		if (!Path.IsPathFullyQualified(root) || !string.Equals(Path.GetFileName(root), "Melora.Data", StringComparison.OrdinalIgnoreCase))
		{
			Log.Warn("uninstall: the data folder's path looks wrong (" + root + "): left alone");
		}
		else
		{
			if (!Directory.Exists(root))
			{
				return;
			}
			if (keep.Count == 0)
			{
				Log.Info("uninstall: " + root + " goes");
			}
			else
			{
				Log.Warn($"uninstall: {root} goes but for {string.Join(", ", keep)}, which holds a picture kept nowhere else");
			}
			Log.ConsoleOnly = true;
			int num = 1;
			while (true)
			{
				try
				{
					if (keep.Count == 0)
					{
						Directory.Delete(root, recursive: true);
						break;
					}
					string[] fileSystemEntries = Directory.GetFileSystemEntries(root);
					foreach (string path in fileSystemEntries)
					{
						if (!keep.Contains(Path.GetFileName(path)))
						{
							if (Directory.Exists(path))
							{
								Directory.Delete(path, recursive: true);
							}
							else
							{
								File.Delete(path);
							}
						}
					}
					break;
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
					if (num >= 5)
					{
						Console.Error.WriteLine($"uninstall: {root} not deleted ({ex.Message})");
						break;
					}
					Thread.Sleep(400);
				}
				num++;
			}
		}
	}
}
