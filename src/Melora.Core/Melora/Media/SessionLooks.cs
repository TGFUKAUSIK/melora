namespace Melora.Media;

public sealed class SessionLooks
{
	public bool LastIncomplete { get; private set; }

	public bool MayDrop(bool complete)
	{
		if (!complete)
		{
			return LastIncomplete;
		}
		return true;
	}

	public bool Done(bool complete)
	{
		bool result = !complete && !LastIncomplete;
		LastIncomplete = !complete;
		return result;
	}
}
