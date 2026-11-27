using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Live;

public sealed class LiveFailures
{
	public const int Rebuilds = 3;

	public static readonly TimeSpan Window = TimeSpan.FromHours(1);

	public static readonly TimeSpan Same = TimeSpan.FromSeconds(2L);

	private readonly Queue<long> times = new Queue<long>();

	public bool Blown { get; private set; }

	public int Count => times.Count;

	public bool Failed(long nowMs)
	{
		if (Blown)
		{
			return false;
		}
		if (times.Count > 0 && (double)(nowMs - times.Last()) < Same.TotalMilliseconds)
		{
			return true;
		}
		times.Enqueue(nowMs);
		while (times.Count > 0 && (double)(nowMs - times.Peek()) > Window.TotalMilliseconds)
		{
			times.Dequeue();
		}
		if (times.Count <= 3)
		{
			return true;
		}
		Blown = true;
		return false;
	}
}
