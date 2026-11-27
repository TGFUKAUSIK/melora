using System;

namespace Melora.Lock;

public sealed class LockGesture
{
	private readonly long doubleTime;

	private readonly int halfWidth;

	private readonly int halfHeight;

	private (LockTapKind Kind, long At, int X, int Y, bool Acted)? waiting;

	public long? Due
	{
		get
		{
			(LockTapKind, long, int, int, bool)? tuple = waiting;
			if (tuple.HasValue)
			{
				(LockTapKind, long, int, int, bool) valueOrDefault = tuple.GetValueOrDefault();
				if (!valueOrDefault.Item5)
				{
					return valueOrDefault.Item2 + doubleTime;
				}
			}
			return null;
		}
	}

	public LockGesture(long doubleClickTime, int width = 4, int height = 4)
	{
		doubleTime = Math.Max(100L, doubleClickTime);
		halfWidth = ((width > 0) ? width : 4) / 2;
		halfHeight = ((height > 0) ? height : 4) / 2;
	}

	public LockGestureResult Tap(LockTapKind kind, long now, int x = 0, int y = 0, bool acted = false)
	{
		(LockTapKind, long, int, int, bool)? tuple = waiting;
		if (tuple.HasValue)
		{
			(LockTapKind, long, int, int, bool) valueOrDefault = tuple.GetValueOrDefault();
			waiting = null;
			bool flag = kind == LockTapKind.Space || (Math.Abs(x - valueOrDefault.Item3) <= halfWidth && Math.Abs(y - valueOrDefault.Item4) <= halfHeight);
			if (valueOrDefault.Item1 == kind && now - valueOrDefault.Item2 <= doubleTime && flag)
			{
				return LockGestureResult.Leave;
			}
			waiting = (kind, now, x, y, acted);
			if (!(valueOrDefault.Item5 || acted))
			{
				return LockGestureResult.Switch;
			}
			return LockGestureResult.Wait;
		}
		waiting = (kind, now, x, y, acted);
		return LockGestureResult.Wait;
	}

	public LockGestureResult Elapsed(long now)
	{
		(LockTapKind, long, int, int, bool)? tuple = waiting;
		if (tuple.HasValue)
		{
			(LockTapKind, long, int, int, bool) valueOrDefault = tuple.GetValueOrDefault();
			if (now - valueOrDefault.Item2 >= doubleTime)
			{
				waiting = null;
				if (!valueOrDefault.Item5)
				{
					return LockGestureResult.Switch;
				}
				return LockGestureResult.Wait;
			}
		}
		return LockGestureResult.Wait;
	}

	public void Reset()
	{
		waiting = null;
	}
}
