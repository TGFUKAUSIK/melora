namespace Melora.Desktop;

public sealed class PointerPacing
{
	private (int X, int Y)? last;

	public bool On { get; private set; }

	public bool Resting { get; private set; }

	public bool Listening
	{
		get
		{
			if (On)
			{
				return !Resting;
			}
			return false;
		}
	}

	public void Set(bool on)
	{
		On = on;
		Resting = false;
		if (!on)
		{
			last = null;
		}
	}

	public void EndRest()
	{
		Resting = false;
	}

	public bool Report()
	{
		return Listening;
	}

	public bool Looked(int x, int y)
	{
		Resting = On;
		return News(x, y);
	}

	public bool Rested(int x, int y)
	{
		Resting = false;
		if (!On || !News(x, y))
		{
			return false;
		}
		Resting = true;
		return true;
	}

	private bool News(int x, int y)
	{
		(int, int)? tuple = last;
		bool hasValue = tuple.HasValue;
		int result;
		if (!hasValue)
		{
			result = 1;
		}
		else if (!hasValue)
		{
			result = 0;
		}
		else
		{
			(int, int) valueOrDefault = tuple.GetValueOrDefault();
			result = ((valueOrDefault.Item1 != x || valueOrDefault.Item2 != y) ? 1 : 0);
		}
		last = (x, y);
		return (byte)result != 0;
	}
}
