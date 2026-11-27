using System;

namespace Melora.Desktop;

public sealed class HackFuse
{
	private readonly Func<int> _003Cread_003EP;

	private readonly Action<int> _003Cwrite_003EP;

	public int Limit { get; }

	public int Count => Math.Max(0, _003Cread_003EP());

	public bool Blown => Count >= Limit;

	public HackFuse(int limit, Func<int> read, Action<int> write)
	{
		_003Cread_003EP = read;
		_003Cwrite_003EP = write;
		Limit = limit;
	}

	public void Arm()
	{
		_003Cwrite_003EP(Count + 1);
	}

	public void Held()
	{
		if (Count != 0)
		{
			_003Cwrite_003EP(0);
		}
	}

	public void Reset()
	{
		_003Cwrite_003EP(0);
	}
}
