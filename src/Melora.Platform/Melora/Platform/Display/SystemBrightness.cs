using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Melora.Audio;
using Melora.Diagnostics;

namespace Melora.Platform.Display;

public sealed class SystemBrightness : IBrightness, IDisposable
{
	private enum Target
	{
		None,
		BuiltIn,
		Ddc
	}

	private sealed class PowerWatch : NativeWindow
	{
		private static readonly Guid ConsoleDisplayState = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47");

		private static readonly Guid AcDcPowerSource = new Guid("5D3E9A59-E9D5-4B00-A6BD-FF34FF516548");

		private static readonly Guid PowerSavingStatus = new Guid("E00958C0-C213-4ACE-AC77-FECCED2EEEA5");

		private static readonly Guid LidSwitchState = new Guid("BA3E0F4D-B817-4094-A2D1-D56379E6A0F3");

		private static readonly Guid AdaptiveBrightness = new Guid("FBD9AA66-9553-4097-BA44-ED6E9D65EAB8");

		private readonly List<nint> registrations = new List<nint>();

		public DateTime LastEvent { get; private set; } = DateTime.UtcNow;

		public bool AdaptiveOn { get; private set; }

		public PowerWatch()
		{
			Create("Melora.Brightness", 0u, 0u, 0, 0, 0, 0, "Melora brightness");
			Guid[] array = new Guid[5] { ConsoleDisplayState, AcDcPowerSource, PowerSavingStatus, LidSwitchState, AdaptiveBrightness };
			for (int i = 0; i < array.Length; i++)
			{
				Guid setting = array[i];
				nint num = DisplayNative.RegisterPowerSettingNotification(base.Handle, in setting, 0u);
				if (num != 0)
				{
					registrations.Add(num);
				}
			}
		}

		protected unsafe override nint? OnMessage(uint msg, nint wParam, nint lParam)
		{
			if (msg != 536)
			{
				return null;
			}
			if (wParam == 32787 && lParam != 0)
			{
				if (((DisplayNative.POWERBROADCAST_SETTING*)lParam)->PowerSetting == AdaptiveBrightness)
				{
					AdaptiveOn = ((DisplayNative.POWERBROADCAST_SETTING*)lParam)->DataLength >= 4 && *(uint*)(&((DisplayNative.POWERBROADCAST_SETTING*)lParam)->Data) != 0;
					return 1;
				}
				LastEvent = DateTime.UtcNow;
				return 1;
			}
			long num = wParam;
			if ((num == 7 || num == 18) ? true : false)
			{
				LastEvent = DateTime.UtcNow;
			}
			return 1;
		}

		public override void Dispose()
		{
			foreach (nint registration in registrations)
			{
				DisplayNative.UnregisterPowerSettingNotification(registration);
			}
			registrations.Clear();
			base.Dispose();
		}
	}

	private static readonly TimeSpan OwnWindow = TimeSpan.FromSeconds(0.8);

	private static readonly TimeSpan OwnValueWindow = TimeSpan.FromSeconds(3L);

	private static readonly TimeSpan AfterPowerEvent = TimeSpan.FromSeconds(2L);

	private static readonly TimeSpan UserBurst = TimeSpan.FromSeconds(1L);

	private static readonly TimeSpan RecentInput = TimeSpan.FromSeconds(2L);

	private static readonly TimeSpan DdcFresh = TimeSpan.FromSeconds(2L);

	private const double ClearStep = 0.02;

	private readonly SynchronizationContext? context;

	private readonly object io = new object();

	private Target target;

	private double level;

	private ManagementEventWatcher? watcher;

	private PowerWatch? power;

	private bool disposed;

	private DateTime ownUntil = DateTime.MinValue;

	private DateTime lastWrittenAt = DateTime.MinValue;

	private DateTime lastUserChange = DateTime.MinValue;

	private double lastWritten = -1.0;

	private readonly object queue = new object();

	private double? pending;

	private bool writing;

	private List<(nint Handle, uint Min, uint Max)>? ddcTargets;

	private DisplayNative.PHYSICAL_MONITOR[][] ddcHeld = Array.Empty<DisplayNative.PHYSICAL_MONITOR[]>();

	private Timer? ddcRelease;

	private static readonly TimeSpan DdcKeep = TimeSpan.FromSeconds(2L);

	private DateTime ddcReadAt = DateTime.MinValue;

	private bool ddcReading;

	public bool Available => target != Target.None;

	public double Level
	{
		get
		{
			if (target == Target.Ddc && !ddcReading && DateTime.UtcNow - ddcReadAt > DdcFresh)
			{
				RereadDdc();
			}
			return level;
		}
	}

	public event Action<double, bool>? Changed;

	public SystemBrightness()
	{
		context = SynchronizationContext.Current;
		if (context != null)
		{
			try
			{
				power = new PowerWatch();
			}
			catch (Exception ex)
			{
				Log.Warn("brightness: no power notifications (" + ex.Message + ")");
			}
		}
		Task.Run((Action)Start);
	}

	public void Set(double value)
	{
		if (target == Target.None || disposed)
		{
			return;
		}
		value = Math.Clamp(value, 0.0, 1.0);
		level = value;
		DateTime utcNow = DateTime.UtcNow;
		ownUntil = utcNow + OwnWindow;
		lastWritten = value;
		lastWrittenAt = utcNow;
		if (target == Target.Ddc)
		{
			ddcReadAt = utcNow;
		}
		lock (queue)
		{
			pending = value;
			if (writing)
			{
				return;
			}
			writing = true;
		}
		Task.Run((Action)WriteLoop);
	}

	private void Start()
	{
		double? num = ReadBuiltIn();
		if (num.HasValue)
		{
			double builtIn = num.GetValueOrDefault();
			Post(delegate
			{
				if (!disposed)
				{
					target = Target.BuiltIn;
					level = builtIn;
					Log.Info($"brightness: built-in screen at {builtIn:P0} (WMI)");
					this.Changed?.Invoke(level, arg2: false);
				}
			});
			Watch();
			return;
		}
		num = ReadDdc();
		if (num.HasValue)
		{
			double external = num.GetValueOrDefault();
			Post(delegate
			{
				if (!disposed)
				{
					target = Target.Ddc;
					level = external;
					ddcReadAt = DateTime.UtcNow;
					Log.Info($"brightness: external monitor at {external:P0} (DDC/CI)");
					this.Changed?.Invoke(level, arg2: false);
				}
			});
		}
		else
		{
			Log.Info("brightness: no screen whose brightness can be read (no WMI brightness, no DDC/CI)");
		}
	}

	private static double? ReadBuiltIn()
	{
		try
		{
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher(new ManagementScope("root\\wmi"), new ObjectQuery("SELECT CurrentBrightness FROM WmiMonitorBrightness WHERE Active = TRUE"));
			using ManagementObjectCollection managementObjectCollection = managementObjectSearcher.Get();
			using ManagementObjectCollection.ManagementObjectEnumerator managementObjectEnumerator = managementObjectCollection.GetEnumerator();
			if (managementObjectEnumerator.MoveNext())
			{
				ManagementBaseObject current = managementObjectEnumerator.Current;
				using (current)
				{
					return Convert.ToDouble(current["CurrentBrightness"], CultureInfo.InvariantCulture) / 100.0;
				}
			}
		}
		catch (Exception ex) when (((ex is ManagementException || ex is COMException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		return null;
	}

	private void Watch()
	{
		try
		{
			ManagementEventWatcher managementEventWatcher = new ManagementEventWatcher(new ManagementScope("root\\wmi"), new EventQuery("SELECT * FROM WmiMonitorBrightnessEvent"));
			managementEventWatcher.EventArrived += delegate(object _, EventArrivedEventArgs e2)
			{
				try
				{
					double value = Convert.ToDouble(e2.NewEvent["Brightness"], CultureInfo.InvariantCulture) / 100.0;
					Post(delegate
					{
						Arrived(value);
					});
				}
				catch (Exception ex)
				{
					Log.Warn("brightness event: " + ex.Message);
				}
			};
			managementEventWatcher.Start();
			lock (io)
			{
				if (disposed)
				{
					managementEventWatcher.Stop();
					managementEventWatcher.Dispose();
				}
				else
				{
					watcher = managementEventWatcher;
				}
			}
		}
		catch (Exception e)
		{
			Log.Error("brightness: can't watch WmiMonitorBrightnessEvent", e);
		}
	}

	private void WriteLoop()
	{
		while (true)
		{
			double value;
			lock (queue)
			{
				double? num = pending;
				if (!num.HasValue)
				{
					goto IL_0032;
				}
				double valueOrDefault = num.GetValueOrDefault();
				if (disposed)
				{
					goto IL_0032;
				}
				value = valueOrDefault;
				pending = null;
				goto end_IL_0009;
				IL_0032:
				writing = false;
				break;
				end_IL_0009:;
			}
			try
			{
				if (target == Target.BuiltIn)
				{
					WriteBuiltIn(value);
				}
				else
				{
					WriteDdc(value);
				}
			}
			catch (Exception ex)
			{
				Log.Warn("brightness: can't set (" + ex.Message + ")");
			}
			Post(delegate
			{
				DateTime dateTime = DateTime.UtcNow + TimeSpan.FromSeconds(0.6);
				if (dateTime > ownUntil)
				{
					ownUntil = dateTime;
				}
			});
		}
	}

	private static void WriteBuiltIn(double value)
	{
		using ManagementClass managementClass = new ManagementClass(new ManagementScope("root\\wmi"), new ManagementPath("WmiMonitorBrightnessMethods"), null);
		using ManagementObjectCollection managementObjectCollection = managementClass.GetInstances();
		foreach (ManagementObject item in managementObjectCollection)
		{
			using (item)
			{
				object obj = item["Active"];
				if (!(obj is bool) || (bool)obj)
				{
					item.InvokeMethod("WmiSetBrightness", new object[2]
					{
						1u,
						(byte)Math.Round(value * 100.0)
					});
				}
			}
		}
	}

	private unsafe static List<(uint min, uint cur, uint max)> DdcMonitors(Func<nint, uint, uint, uint, bool>? act = null)
	{
		List<(uint, uint, uint)> list = new List<(uint, uint, uint)>();
		foreach (MonitorInfo item in from m in Monitors.All()
			orderby m.Primary descending
			select m)
		{
			if (!DisplayNative.GetNumberOfPhysicalMonitorsFromHMONITOR(item.Handle, out var count) || count == 0)
			{
				continue;
			}
			DisplayNative.PHYSICAL_MONITOR[] array = new DisplayNative.PHYSICAL_MONITOR[count];
			fixed (DisplayNative.PHYSICAL_MONITOR* ptr = array)
			{
				if (!DisplayNative.GetPhysicalMonitorsFromHMONITOR(item.Handle, count, ptr))
				{
					continue;
				}
				try
				{
					for (int num = 0; num < count; num++)
					{
						if (DisplayNative.GetMonitorBrightness(ptr[num].hPhysicalMonitor, out var min, out var current2, out var max) && max > min)
						{
							list.Add((min, current2, max));
							act?.Invoke(ptr[num].hPhysicalMonitor, min, current2, max);
						}
					}
				}
				finally
				{
					DisplayNative.DestroyPhysicalMonitors(count, ptr);
				}
			}
		}
		return list;
	}

	private double? ReadDdc()
	{
		try
		{
			lock (io)
			{
				List<(uint, uint, uint)> list = DdcMonitors();
				if (list.Count == 0)
				{
					return null;
				}
				var (num, num2, num3) = list[0];
				return (double)(num2 - num) / (double)(num3 - num);
			}
		}
		catch (Exception ex) when (((ex is DllNotFoundException || ex is EntryPointNotFoundException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	private unsafe void WriteDdc(double value)
	{
		lock (io)
		{
			if (ddcTargets == null)
			{
				List<(nint, uint, uint)> list = new List<(nint, uint, uint)>();
				List<DisplayNative.PHYSICAL_MONITOR[]> list2 = new List<DisplayNative.PHYSICAL_MONITOR[]>();
				foreach (MonitorInfo item in from m in Monitors.All()
					orderby m.Primary descending
					select m)
				{
					if (!DisplayNative.GetNumberOfPhysicalMonitorsFromHMONITOR(item.Handle, out var count) || count == 0)
					{
						continue;
					}
					DisplayNative.PHYSICAL_MONITOR[] array = new DisplayNative.PHYSICAL_MONITOR[count];
					fixed (DisplayNative.PHYSICAL_MONITOR* monitors = array)
					{
						if (!DisplayNative.GetPhysicalMonitorsFromHMONITOR(item.Handle, count, monitors))
						{
							continue;
						}
					}
					list2.Add(array);
					DisplayNative.PHYSICAL_MONITOR[] array2 = array;
					for (int num = 0; num < array2.Length; num++)
					{
						DisplayNative.PHYSICAL_MONITOR pHYSICAL_MONITOR = array2[num];
						if (DisplayNative.GetMonitorBrightness(pHYSICAL_MONITOR.hPhysicalMonitor, out var min, out var _, out var max) && max > min)
						{
							list.Add((pHYSICAL_MONITOR.hPhysicalMonitor, min, max));
						}
					}
				}
				ddcTargets = list;
				ddcHeld = list2.ToArray();
			}
			foreach (var (physical, num2, num3) in ddcTargets)
			{
				DisplayNative.SetMonitorBrightness(physical, num2 + (uint)Math.Round(value * (double)(num3 - num2)));
			}
			if (ddcRelease == null)
			{
				ddcRelease = new Timer(delegate
				{
					ReleaseDdc();
				});
			}
			ddcRelease.Change(DdcKeep, Timeout.InfiniteTimeSpan);
		}
	}

	private unsafe void ReleaseDdc()
	{
		lock (io)
		{
			DisplayNative.PHYSICAL_MONITOR[][] array = ddcHeld;
			foreach (DisplayNative.PHYSICAL_MONITOR[] array2 in array)
			{
				fixed (DisplayNative.PHYSICAL_MONITOR* monitors = array2)
				{
					DisplayNative.DestroyPhysicalMonitors((uint)array2.Length, monitors);
				}
			}
			ddcHeld = Array.Empty<DisplayNative.PHYSICAL_MONITOR[]>();
			ddcTargets = null;
		}
	}

	private void RereadDdc()
	{
		ddcReading = true;
		Task.Run(delegate
		{
			double? now = ReadDdc();
			Post(delegate
			{
				ddcReading = false;
				ddcReadAt = DateTime.UtcNow;
				if (!disposed && now.HasValue)
				{
					double valueOrDefault = now.GetValueOrDefault();
					if (!(Math.Abs(valueOrDefault - level) < 0.005) && !pending.HasValue && !writing)
					{
						level = valueOrDefault;
						this.Changed?.Invoke(valueOrDefault, arg2: false);
					}
				}
			});
		});
	}

	private void Arrived(double value)
	{
		if (disposed)
		{
			return;
		}
		DateTime utcNow = DateTime.UtcNow;
		double num = Math.Abs(value - level);
		level = value;
		if (!(utcNow < ownUntil) && (!(Math.Abs(value - lastWritten) < 0.006) || !(utcNow - lastWrittenAt < OwnValueWindow)) && !(num < 0.0005))
		{
			bool flag = ByUser(num, utcNow);
			if (flag)
			{
				lastUserChange = utcNow;
			}
			this.Changed?.Invoke(value, flag);
		}
	}

	private bool ByUser(double step, DateTime now)
	{
		if (power != null && now - power.LastEvent < AfterPowerEvent)
		{
			return false;
		}
		bool flag = now - lastUserChange < UserBurst;
		if (step < 0.02 && !flag && !PrimaryButtonDown())
		{
			return false;
		}
		PowerWatch? powerWatch = power;
		if (powerWatch != null && powerWatch.AdaptiveOn && !flag && !InputWithin(RecentInput))
		{
			return false;
		}
		return true;
	}

	private static bool PrimaryButtonDown()
	{
		return (DisplayNative.GetAsyncKeyState((DisplayNative.GetSystemMetrics(23) == 0) ? 1 : 2) & 0x8000) != 0;
	}

	private static bool InputWithin(TimeSpan span)
	{
		DisplayNative.LASTINPUTINFO info = new DisplayNative.LASTINPUTINFO
		{
			cbSize = (uint)Marshal.SizeOf<DisplayNative.LASTINPUTINFO>()
		};
		if (DisplayNative.GetLastInputInfo(ref info))
		{
			return (double)(DisplayNative.GetTickCount() - info.dwTime) < span.TotalMilliseconds;
		}
		return false;
	}

	private void Post(Action a)
	{
		if (context == null)
		{
			a();
			return;
		}
		context.Post(delegate
		{
			a();
		}, null);
	}

	public void Dispose()
	{
		ManagementEventWatcher managementEventWatcher;
		lock (io)
		{
			if (disposed)
			{
				return;
			}
			disposed = true;
			managementEventWatcher = watcher;
			watcher = null;
		}
		try
		{
			managementEventWatcher?.Stop();
			managementEventWatcher?.Dispose();
		}
		catch (Exception ex)
		{
			Log.Warn("brightness watcher: " + ex.Message);
		}
		power?.Dispose();
		ddcRelease?.Dispose();
		ReleaseDdc();
	}
}
