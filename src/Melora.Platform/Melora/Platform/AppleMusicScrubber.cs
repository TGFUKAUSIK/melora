using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;
using Melora.Media;

namespace Melora.Platform;

public sealed class AppleMusicScrubber : IDisposable
{
	public readonly record struct Reading(double Position, DateTimeOffset Updated, bool Playing, double Length);

	public sealed record Request(double Seconds, double Length, Func<Reading?> Probe, Action Fallback);

	private const int Gap = 300;

	private const uint ConnectionTimeout = 2000u;

	private const uint TransactionTimeout = 3000u;

	private readonly object gate = new object();

	private readonly AutoResetEvent wake = new AutoResetEvent(initialState: false);

	private Request? pending;

	private Thread? worker;

	private bool disposed;

	private bool following;

	private IUIAutomation? automation;

	private nint condition;

	private IUIAutomationRangeValuePattern? scrubber;

	private nint scrubberWindow;

	private long lastMove = -4611686018427387904L;

	private DateTimeOffset movedAt;

	private readonly HashSet<string> said = new HashSet<string>();

	private static readonly Guid CUIAutomation = new Guid("ff48dba4-60ef-4201-aa87-54103eef594e");

	private static readonly Guid CUIAutomation8 = new Guid("e22ad333-b25f-460c-83d0-0581107395c9");

	private static readonly Guid IUIAutomation2 = new Guid("34723aff-0c9d-49d0-9896-7ab52df8cd8a");

	private const int AutomationIdProperty = 30011;

	private const int RangeValuePattern = 10003;

	private const int TreeScopeDescendants = 4;

	private const uint ClsctxInprocServer = 1u;

	private bool Disposed
	{
		get
		{
			lock (gate)
			{
				return disposed;
			}
		}
	}

	public void Seek(Request request)
	{
		lock (gate)
		{
			if (disposed)
			{
				return;
			}
			pending = request;
			if (worker == null)
			{
				worker = new Thread(Work)
				{
					IsBackground = true,
					Name = "Melora: Apple Music scrubber"
				};
				worker.SetApartmentState(ApartmentState.MTA);
				worker.Start();
			}
		}
		wake.Set();
	}

	public void Changed()
	{
		lock (gate)
		{
			if (!following)
			{
				return;
			}
		}
		wake.Set();
	}

	private Request? Take()
	{
		lock (gate)
		{
			Request? result = pending;
			pending = null;
			return result;
		}
	}

	private void Work()
	{
		try
		{
			while (!Disposed)
			{
				wake.WaitOne();
				while (!Disposed)
				{
					Request request = Take();
					if ((object)request == null)
					{
						break;
					}
					long num = Environment.TickCount64 - lastMove;
					if (num < 300 && wake.WaitOne((int)(300 - num)))
					{
						lock (gate)
						{
							if ((object)pending == null)
							{
								pending = request;
							}
						}
					}
					else
					{
						Handle(request);
					}
				}
			}
		}
		catch (Exception e)
		{
			Log.Warn("Apple Music's scrubber", e);
		}
		finally
		{
			Release();
		}
	}

	private void Handle(Request r)
	{
		try
		{
			double? num = Move(r);
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				Follow(r, valueOrDefault);
			}
			else
			{
				r.Fallback();
			}
		}
		catch (Exception ex)
		{
			Say("handle:" + ex.GetType().Name, "Apple Music's scrubber: " + ex.GetType().Name + ": " + ex.Message);
			try
			{
				r.Fallback();
			}
			catch (Exception)
			{
			}
		}
	}

	private void Follow(Request r, double target)
	{
		int num = 1;
		double target2 = target;
		DateTimeOffset dateTimeOffset = movedAt;
		lock (gate)
		{
			following = true;
		}
		try
		{
			while (true)
			{
				DateTimeOffset now = DateTimeOffset.Now;
				TimeSpan timeSpan = movedAt + AppleMusicSeek.Settle - now;
				TimeSpan timeSpan2 = ((timeSpan > TimeSpan.Zero) ? timeSpan : (movedAt + AppleMusicSeek.ArrivalWait - now));
				if (timeSpan2 > TimeSpan.Zero)
				{
					wake.WaitOne(timeSpan2);
				}
				if (Superseded())
				{
					break;
				}
				Reading? reading = r.Probe();
				if (!reading.HasValue)
				{
					break;
				}
				Reading valueOrDefault = reading.GetValueOrDefault();
				switch (AppleMusicSeek.Check(target, movedAt, valueOrDefault.Position, valueOrDefault.Updated, valueOrDefault.Playing, DateTimeOffset.Now))
				{
				case SeekCheck.Wait:
					continue;
				case SeekCheck.Arrived:
					return;
				}
				if (num >= 3)
				{
					Say("missed", $"Apple Music didn't go where its scrubber was put ({num} times): left as it is");
					return;
				}
				if (!AppleMusicSeek.MayResend(target2, r.Length, valueOrDefault.Length, valueOrDefault.Playing, DateTimeOffset.Now - dateTimeOffset))
				{
					Say("gone", "Apple Music's song changed, or would be over by now: a seek that didn't land isn't sent again");
					return;
				}
				num++;
				Say("again", "Apple Music didn't go where its scrubber was put: moving it again");
				long num2;
				while ((num2 = Environment.TickCount64 - lastMove) < 300)
				{
					wake.WaitOne((int)(300 - num2));
					if (Superseded())
					{
						return;
					}
				}
				double seconds = AppleMusicSeek.Again(target2, valueOrDefault.Playing, DateTimeOffset.Now - dateTimeOffset);
				double? num3 = Move(r with
				{
					Seconds = seconds
				});
				if (num3.HasValue)
				{
					double valueOrDefault2 = num3.GetValueOrDefault();
					target = valueOrDefault2;
					continue;
				}
				return;
			}
		}
		finally
		{
			lock (gate)
			{
				following = false;
			}
		}
	}

	private bool Superseded()
	{
		lock (gate)
		{
			return pending != null || disposed;
		}
	}

	private double? Move(Request r)
	{
		for (int i = 0; i < 2; i++)
		{
			IUIAutomationRangeValuePattern iUIAutomationRangeValuePattern = Scrubber();
			if (iUIAutomationRangeValuePattern == null)
			{
				return null;
			}
			double? sent;
			int num = Fit(iUIAutomationRangeValuePattern, r, out sent);
			if (num >= 0)
			{
				return sent;
			}
			Say($"hr:{num:X8}", $"Apple Music's scrubber refused (0x{num:X8}){((i == 0) ? ": looking for it again" : "")}");
			Drop();
		}
		return null;
	}

	private int Fit(IUIAutomationRangeValuePattern s, Request r, out double? sent)
	{
		sent = null;
		int num = s.get_CurrentIsReadOnly(out var readOnly);
		if (num < 0)
		{
			return num;
		}
		if ((num = s.get_CurrentMinimum(out var minimum)) < 0)
		{
			return num;
		}
		if ((num = s.get_CurrentMaximum(out var maximum)) < 0)
		{
			return num;
		}
		bool flag = readOnly != 0;
		double? num2 = AppleMusicSeek.Target(r.Seconds, minimum, maximum, flag, r.Length);
		if (num2.HasValue)
		{
			double valueOrDefault = num2.GetValueOrDefault();
			movedAt = DateTimeOffset.Now;
			if ((num = s.SetValue(valueOrDefault)) < 0)
			{
				return num;
			}
			lastMove = Environment.TickCount64;
			sent = valueOrDefault;
			return num;
		}
		Say("unfit", $"Apple Music's scrubber doesn't fit the song (read-only {flag}, {minimum}–{maximum} s, the song {r.Length:0.#} s): " + "seeks go to Windows' media controls");
		return 0;
	}

	private IUIAutomationRangeValuePattern? Scrubber()
	{
		nint num = AppleMusicWindow();
		if (num == 0)
		{
			Say("no window", "Apple Music: no window to find its scrubber in (closed to the tray?): seeks go to Windows' media controls");
			return null;
		}
		if (scrubber != null && num == scrubberWindow)
		{
			return scrubber;
		}
		Drop();
		if (automation == null)
		{
			automation = Create();
		}
		if (automation == null)
		{
			Say("no automation", "UI Automation isn't there: Apple Music's seeks go to Windows' media controls");
			return null;
		}
		if (condition == 0)
		{
			int num2 = automation.CreatePropertyCondition(30011, "LCDScrubber", out condition);
			if (num2 < 0 || condition == 0)
			{
				condition = 0;
				Say("condition", $"UI Automation: no condition (0x{num2:X8})");
				return null;
			}
		}
		if (automation.ElementFromHandle(num, out IUIAutomationElement element) < 0 || element == null)
		{
			Say("no root", "UI Automation: Apple Music's window can't be read");
			return null;
		}
		try
		{
			if (element.FindFirst(4, condition, out IUIAutomationElement found) < 0 || found == null)
			{
				Say("no scrubber", "Apple Music: no \"LCDScrubber\" in its window (renamed?): seeks go to Windows' media controls");
				return null;
			}
			try
			{
				if (found.GetCurrentPattern(10003, out var pattern) < 0 || pattern == 0)
				{
					Say("no range", "Apple Music: \"LCDScrubber\" can't be moved (no RangeValue): seeks go to Windows' media controls");
					return null;
				}
				try
				{
					scrubber = (IUIAutomationRangeValuePattern)Marshal.GetObjectForIUnknown(pattern);
				}
				finally
				{
					Marshal.Release(pattern);
				}
				scrubberWindow = num;
				Say("found", "Apple Music: seeks move its own scrubber (it takes none from Windows' media controls)");
				return scrubber;
			}
			finally
			{
				Marshal.ReleaseComObject(found);
			}
		}
		finally
		{
			Marshal.ReleaseComObject(element);
		}
	}

	private static nint AppleMusicWindow()
	{
		nint num = 0;
		Process[] processesByName = Process.GetProcessesByName("AppleMusic");
		foreach (Process process in processesByName)
		{
			using (process)
			{
				try
				{
					if (num == 0)
					{
						num = process.MainWindowHandle;
					}
				}
				catch (Exception)
				{
				}
			}
		}
		return num;
	}

	private IUIAutomation? Create()
	{
		Guid[] array = new Guid[2] { CUIAutomation8, CUIAutomation };
		for (int i = 0; i < array.Length; i++)
		{
			Guid clsid = array[i];
			if (CoCreateInstance(in clsid, 0, 1u, typeof(IUIAutomation).GUID, out var unknown) < 0 || unknown == 0)
			{
				continue;
			}
			try
			{
				Timeouts(unknown);
				return (IUIAutomation)Marshal.GetObjectForIUnknown(unknown);
			}
			catch (Exception ex) when (((ex is InvalidCastException || ex is COMException) ? 1 : 0) != 0)
			{
				Say("create", "UI Automation: " + ex.Message);
			}
			finally
			{
				Marshal.Release(unknown);
			}
		}
		return null;
	}

	private unsafe static void Timeouts(nint unknown)
	{
		Guid iid = IUIAutomation2;
		if (Marshal.QueryInterface(unknown, in iid, out var ppv) < 0 || ppv == 0)
		{
			return;
		}
		try
		{
			nint num = *(nint*)ppv;
			((delegate* unmanaged[Stdcall]<nint, uint, int>)(*(IntPtr*)(num + (nint)61 * (nint)sizeof(nint))))(ppv, 2000u);
			((delegate* unmanaged[Stdcall]<nint, uint, int>)(*(IntPtr*)(num + (nint)63 * (nint)sizeof(nint))))(ppv, 3000u);
		}
		finally
		{
			Marshal.Release(ppv);
		}
	}

	private void Say(string kind, string text)
	{
		if (said.Add(kind))
		{
			Log.Info(text);
		}
	}

	private void Drop()
	{
		if (scrubber != null)
		{
			Marshal.ReleaseComObject(scrubber);
		}
		scrubber = null;
		scrubberWindow = 0;
	}

	private void Release()
	{
		try
		{
			Drop();
			if (condition != 0)
			{
				Marshal.Release(condition);
			}
			condition = 0;
			if (automation != null)
			{
				Marshal.ReleaseComObject(automation);
			}
			automation = null;
		}
		catch (Exception)
		{
		}
	}

	public void Dispose()
	{
		lock (gate)
		{
			if (disposed)
			{
				return;
			}
			disposed = true;
			pending = null;
		}
		wake.Set();
	}

	[DllImport("ole32.dll")]
	private static extern int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint unknown);
}
