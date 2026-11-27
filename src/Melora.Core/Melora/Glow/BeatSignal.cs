using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace Melora.Glow;

public static class BeatSignal
{
	private static readonly HashSet<string> wanting = new HashSet<string>();

	private static readonly System.Threading.Lock gate = new System.Threading.Lock();

	private static double lastStrength;

	private static double lastAt = double.NegativeInfinity;

	private static readonly Stopwatch clock = Stopwatch.StartNew();

	public static double Now => clock.Elapsed.TotalSeconds;

	public static double LevelNow => Level(Now);

	public static bool Wanted
	{
		get
		{
			using (gate.EnterScope())
			{
				return wanting.Count > 0;
			}
		}
	}

	public static event Action<double>? Beat;

	public static event Action? WantsChanged;

	public static void Want(string who, bool on)
	{
		bool flag;
		using (gate.EnterScope())
		{
			flag = (on ? wanting.Add(who) : wanting.Remove(who));
		}
		if (flag)
		{
			BeatSignal.WantsChanged?.Invoke();
		}
	}

	public static void Raise(double strength, double now)
	{
		using (gate.EnterScope())
		{
			lastStrength = Math.Max(LevelAt(now), 0.55 + 0.45 * strength);
			lastAt = now;
		}
		BeatSignal.Beat?.Invoke(strength);
	}

	public static double Level(double now)
	{
		using (gate.EnterScope())
		{
			return LevelAt(now);
		}
	}

	private static double LevelAt(double now)
	{
		double num = (now - lastAt) * 60.0;
		if (!(num < 0.0) && !double.IsInfinity(num))
		{
			return lastStrength * Math.Pow(0.88, num);
		}
		return 0.0;
	}
}
