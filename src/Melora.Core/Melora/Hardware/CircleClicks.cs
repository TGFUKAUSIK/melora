using System;

namespace Melora.Hardware;

public sealed class CircleClicks
{
	private readonly long doubleTime;

	private (long At, bool Acted)? waiting;

	public long DoubleTime => doubleTime;

	public long? Due
	{
		get
		{
			(long, bool)? tuple = waiting;
			if (tuple.HasValue)
			{
				(long, bool) valueOrDefault = tuple.GetValueOrDefault();
				if (!valueOrDefault.Item2)
				{
					return valueOrDefault.Item1 + doubleTime;
				}
			}
			return null;
		}
	}

	public CircleClicks(long doubleClickTime)
	{
		doubleTime = Math.Max(100L, doubleClickTime);
	}

	public CircleClick Click(long now, bool acted = false)
	{
		(long, bool)? tuple = waiting;
		if (tuple.HasValue)
		{
			(long, bool) valueOrDefault = tuple.GetValueOrDefault();
			waiting = null;
			if (now - valueOrDefault.Item1 <= doubleTime)
			{
				return CircleClick.Double;
			}
			waiting = (now, acted);
			if (!valueOrDefault.Item2)
			{
				return CircleClick.SingleThenWait;
			}
			return CircleClick.Wait;
		}
		waiting = (now, acted);
		return CircleClick.Wait;
	}

	public bool Elapsed(long now)
	{
		(long, bool)? tuple = waiting;
		if (tuple.HasValue)
		{
			(long, bool) valueOrDefault = tuple.GetValueOrDefault();
			if (now - valueOrDefault.Item1 >= doubleTime)
			{
				waiting = null;
				return !valueOrDefault.Item2;
			}
		}
		return false;
	}

	public void Cancel()
	{
		waiting = null;
	}
}
