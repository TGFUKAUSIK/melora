namespace Melora.Island;

public sealed class SecondClick
{
	private (string Button, uint At, Rect Area, uint Within)? last;

	public static bool Swaps(string button)
	{
		switch (button)
		{
		case "timer.gear":
		case "alarm.done":
		case "timer.reset":
			return true;
		default:
			return false;
		}
	}

	public void Swapped(string button, uint pressedAt, Rect area, uint doubleClickTime)
	{
		last = (button, pressedAt, area, doubleClickTime);
	}

	public string? Ignore(uint at, double x, double y)
	{
		(string, uint, Rect, uint)? tuple = last;
		if (tuple.HasValue)
		{
			(string, uint, Rect, uint) valueOrDefault = tuple.GetValueOrDefault();
			last = null;
			if (at - valueOrDefault.Item2 > valueOrDefault.Item4 || !valueOrDefault.Item3.Contains(x, y))
			{
				return null;
			}
			return valueOrDefault.Item1;
		}
		return null;
	}

	public void Cancel()
	{
		last = null;
	}
}
