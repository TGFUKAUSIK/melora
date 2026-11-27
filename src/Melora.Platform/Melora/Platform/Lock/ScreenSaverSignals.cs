using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;
using System.Threading;
using Melora.ScreenSaver;

namespace Melora.Platform.Lock;

public sealed class ScreenSaverSignals : IDisposable
{
	private readonly EventWaitHandle shown;

	private readonly EventWaitHandle gone;

	public ScreenSaverSignals()
	{
		string userSid = WindowsIdentity.GetCurrent().User?.Value ?? Environment.UserName;
		shown = new EventWaitHandle(initialState: false, EventResetMode.ManualReset, ScreenSaverProtocol.ShownEvent(userSid));
		gone = new EventWaitHandle(initialState: false, EventResetMode.ManualReset, ScreenSaverProtocol.GoneEvent(userSid));
	}

	public void Shown()
	{
		shown.Set();
	}

	public void Gone()
	{
		gone.Set();
	}

	public static bool Alive(int pid)
	{
		if (pid <= 0)
		{
			return true;
		}
		try
		{
			using Process process = Process.GetProcessById(pid);
			return !process.HasExited;
		}
		catch (ArgumentException)
		{
			return false;
		}
		catch (Exception ex2) when (((ex2 is InvalidOperationException || ex2 is Win32Exception) ? 1 : 0) != 0)
		{
			return true;
		}
	}

	public void Dispose()
	{
		shown.Dispose();
		gone.Dispose();
	}
}
