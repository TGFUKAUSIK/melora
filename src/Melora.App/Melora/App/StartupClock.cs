using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Melora.App;

internal sealed class StartupClock
{
	private readonly long start = Stopwatch.GetTimestamp();

	private long last;

	private readonly List<string> laps = new List<string>();

	private readonly double before;

	public double SinceProcessStart => before + Stopwatch.GetElapsedTime(start).TotalMilliseconds;

	public StartupClock()
	{
		last = start;
		try
		{
			before = Math.Max(0.0, (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds);
		}
		catch (Exception)
		{
			before = 0.0;
		}
	}

	public void Lap(string what)
	{
		long timestamp = Stopwatch.GetTimestamp();
		laps.Add($"{what} {Stopwatch.GetElapsedTime(last, timestamp).TotalMilliseconds:F0}");
		last = timestamp;
	}

	public string Summary()
	{
		return $"{SinceProcessStart:F0} ms to the message loop (before App {before:F0}, {string.Join(", ", laps)})";
	}
}
