using System;
using System.Collections.Generic;

namespace Melora.Media;

public sealed class Pace(int count, TimeSpan per)
{
	private readonly Queue<DateTimeOffset> asked = new Queue<DateTimeOffset>();

	public TimeSpan Take(DateTimeOffset now)
	{
		lock (asked)
		{
			while (asked.Count > 0 && now - asked.Peek() >= per)
			{
				asked.Dequeue();
			}
			if (asked.Count < count)
			{
				asked.Enqueue(now);
				return TimeSpan.Zero;
			}
			TimeSpan timeSpan = asked.Peek() + per - now;
			return (timeSpan > TimeSpan.Zero) ? timeSpan : TimeSpan.FromMilliseconds(1L);
		}
	}
}
