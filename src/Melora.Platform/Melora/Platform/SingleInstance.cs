using System;
using System.Security.Principal;
using System.Threading;

namespace Melora.Platform;

public sealed class SingleInstance : IDisposable
{
	public enum QuitAsker
	{
		Command,
		Uninstall,
		Update
	}

	private readonly Mutex mutex;

	public static readonly uint ShowMessage = Native.RegisterWindowMessage("Melora.ShowYourself");

	public static readonly uint QuitMessage = Native.RegisterWindowMessage("Melora.Quit");

	public static readonly uint ScreenSaverMessage = Native.RegisterWindowMessage("Melora.ScreenSaver");

	public static readonly uint WeatherDemoMessage = Native.RegisterWindowMessage("Melora.WeatherDemo");

	public const string WeatherDemoArg = "--weather-demo";

	public bool IsFirst { get; }

	private static string MutexName => "Local\\Melora.Instance." + (WindowsIdentity.GetCurrent().User?.Value ?? Environment.UserName);

	public SingleInstance()
	{
		mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
		IsFirst = createdNew;
	}

	public static bool WaitForTheOtherToEnd(TimeSpan timeout)
	{
		using Mutex mutex = new Mutex(initiallyOwned: false, MutexName);
		bool flag;
		try
		{
			flag = mutex.WaitOne(timeout);
		}
		catch (AbandonedMutexException)
		{
			flag = true;
		}
		if (flag)
		{
			mutex.ReleaseMutex();
		}
		return flag;
	}

	public static bool WakeTheOther(string windowClass, bool quit = false, QuitAsker asker = QuitAsker.Command)
	{
		nint num = Native.FindWindow(windowClass, null);
		if (num != 0 && !quit)
		{
			HandForegroundTo(num);
		}
		if (num != 0)
		{
			return Native.PostMessage(num, quit ? QuitMessage : ShowMessage, (nint)(quit ? asker : QuitAsker.Command), 0);
		}
		return false;
	}

	private static void HandForegroundTo(nint other)
	{
		Native.GetWindowThreadProcessId(other, out var processId);
		if (processId != 0)
		{
			Native.AllowSetForegroundWindow(processId);
		}
		Native.AllowSetForegroundWindow(-1);
	}

	public static bool AskWeatherDemo(string windowClass)
	{
		nint num = Native.FindWindow(windowClass, null);
		if (num != 0)
		{
			return Native.PostMessage(num, WeatherDemoMessage, 0, 0);
		}
		return false;
	}

	public static bool AskScreenSaver(string windowClass, int what, int pid)
	{
		nint num = Native.FindWindow(windowClass, null);
		if (num != 0 && what == 2)
		{
			HandForegroundTo(num);
		}
		if (num != 0)
		{
			return Native.PostMessage(num, ScreenSaverMessage, what, pid);
		}
		return false;
	}

	public static string QuitReason(nint wParam)
	{
		return (QuitAsker)wParam switch
		{
			QuitAsker.Uninstall => "another Melora asked (uninstalling)", 
			QuitAsker.Update => "another Melora asked (the updater, before swapping the folder)", 
			_ => "another Melora asked (Melora.exe --quit)", 
		};
	}

	public void Dispose()
	{
		if (IsFirst)
		{
			mutex.ReleaseMutex();
		}
		mutex.Dispose();
	}
}
