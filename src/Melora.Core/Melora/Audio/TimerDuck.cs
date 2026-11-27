using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Audio;

public static class TimerDuck
{
	public const double Factor = 0.35;

	public static readonly TimeSpan Fade = TimeSpan.FromMilliseconds(150L);

	public static readonly TimeSpan MaxHold = TimeSpan.FromSeconds(3L);

	public const double Tolerance = 0.02;

	public static readonly TimeSpan Forget = TimeSpan.FromDays(7);

	public static IReadOnlyList<DuckedApp> Plan(IReadOnlyList<AppAudio> apps, string? ownKey, double alarmVolume)
	{
		if (alarmVolume <= 0.0)
		{
			return Array.Empty<DuckedApp>();
		}
		List<DuckedApp> list = new List<DuckedApp>();
		list.AddRange(from a in apps
			where a.Active && !a.Muted && a.Volume > 0.001 && a.Key != ownKey
			select new DuckedApp(a.Key, a.Volume, a.Volume * 0.35));
		return new _003C_003Ez__ReadOnlyList<DuckedApp>(list);
	}

	public static TimeSpan Hold(TimeSpan? sound)
	{
		if (sound.HasValue)
		{
			TimeSpan valueOrDefault = sound.GetValueOrDefault();
			if (!(valueOrDefault > MaxHold))
			{
				if (!(valueOrDefault < Fade))
				{
					return valueOrDefault;
				}
				return Fade;
			}
		}
		return MaxHold;
	}

	public static double Level(double from, double to, double t)
	{
		t = Math.Clamp(t, 0.0, 1.0);
		return from + (to - from) * t * t * (3.0 - 2.0 * t);
	}

	public static bool StillOurs(double current, double lo, double hi)
	{
		if (current >= Math.Min(lo, hi) - 0.02)
		{
			return current <= Math.Max(lo, hi) + 0.02;
		}
		return false;
	}

	public static (IReadOnlyList<DuckedApp> Restore, IReadOnlyList<DuckedApp> Wait) Recover(IReadOnlyList<DuckedApp> saved, DateTimeOffset savedAt, DateTimeOffset now, IReadOnlyList<AppAudio> apps)
	{
		if (now - savedAt > Forget)
		{
			return (Restore: Array.Empty<DuckedApp>(), Wait: Array.Empty<DuckedApp>());
		}
		List<DuckedApp> list = new List<DuckedApp>();
		List<DuckedApp> list2 = new List<DuckedApp>();
		foreach (DuckedApp d in saved)
		{
			AppAudio appAudio = apps.FirstOrDefault((AppAudio a) => a.Key == d.Key);
			if (appAudio == null)
			{
				list2.Add(d);
			}
			else if (StillOurs(appAudio.Volume, d.Ducked, d.Before))
			{
				list.Add(d);
			}
		}
		return (Restore: list, Wait: list2);
	}
}
