using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using Microsoft.Win32;
using Melora.Diagnostics;

namespace Melora.Platform.Lock;

public static class ScreenSaverLink
{
	private const uint DESKTOP_READOBJECTS = 1u;

	private const uint DESKTOP_WRITEOBJECTS = 128u;

	private const int UOI_NAME = 2;

	public static string? ThisDesktop()
	{
		try
		{
			return Name(GetThreadDesktop(GetCurrentThreadId()));
		}
		catch (Exception ex) when (((ex is DllNotFoundException || ex is EntryPointNotFoundException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	private static string? Name(nint handle)
	{
		if (handle == 0)
		{
			return null;
		}
		char[] array = new char[256];
		if (!GetUserObjectInformation(handle, 2, array, array.Length * 2, out var _))
		{
			return null;
		}
		int num = Array.IndexOf(array, '\0');
		return new string(array, 0, (num < 0) ? array.Length : num);
	}

	public static object? GracePeriod()
	{
		try
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
			using RegistryKey registryKey2 = registryKey.OpenSubKey("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Winlogon");
			return registryKey2?.GetValue("ScreenSaverGracePeriod");
		}
		catch (Exception ex) when (((ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public static bool Tell(int what)
	{
		return Tell(what, Environment.ProcessId, "screen saver host");
	}

	public static bool Tell(int what, int pid, string who)
	{
		uint message = RegisterWindowMessage("Melora.ScreenSaver");
		nint desktop = OpenDesktop("Default", 0u, inherit: false, 129u);
		if (desktop == 0)
		{
			Log.Warn($"{who}: the Default desktop can't be opened (error {Marshal.GetLastPInvokeError()}) — the word goes from this desktop");
		}
		bool sent = false;
		Thread thread = new Thread((ThreadStart)delegate
		{
			sent = Post(desktop, message, what, pid, who);
		});
		thread.IsBackground = true;
		thread.Name = "Melora screen saver word";
		thread.Start();
		bool num = thread.Join(TimeSpan.FromSeconds(1L));
		if (!num)
		{
			Log.Warn($"{who}: the word {what} not sent in 1 s");
		}
		else if (desktop != 0)
		{
			CloseDesktop(desktop);
		}
		return num && sent;
	}

	private static bool Post(nint desktop, uint message, int what, int pid, string who)
	{
		try
		{
			if (desktop != 0 && !SetThreadDesktop(desktop))
			{
				Log.Warn($"{who}: couldn't join the Default desktop (error {Marshal.GetLastPInvokeError()}) — the word goes from this desktop");
			}
			nint num = FindWindow("Melora.Tray", null);
			if (num == 0)
			{
				return false;
			}
			if (PostMessage(num, message, what, pid))
			{
				return true;
			}
			Log.Warn($"{who}: Melora didn't take the word {what} (error {Marshal.GetLastPInvokeError()})");
			return false;
		}
		catch (Exception e)
		{
			Log.Error(who + ": the word to Melora", e);
			return false;
		}
	}

	[DllImport("user32.dll")]
	private static extern nint GetThreadDesktop(uint threadId);

	[DllImport("kernel32.dll")]
	private static extern uint GetCurrentThreadId();

	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetUserObjectInformationW", SetLastError = true)]
	private static extern bool GetUserObjectInformation(nint handle, int index, [Out] char[] info, int length, out int needed);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "OpenDesktopW", SetLastError = true)]
	private static extern nint OpenDesktop(string name, uint flags, bool inherit, uint access);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool SetThreadDesktop(nint desktop);

	[DllImport("user32.dll")]
	private static extern bool CloseDesktop(nint desktop);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegisterWindowMessageW")]
	private static extern uint RegisterWindowMessage(string name);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowW")]
	private static extern nint FindWindow(string? className, string? windowName);

	[DllImport("user32.dll", EntryPoint = "PostMessageW", SetLastError = true)]
	private static extern bool PostMessage(nint window, uint message, nint wParam, nint lParam);
}
