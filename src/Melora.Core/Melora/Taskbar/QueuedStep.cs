namespace Melora.Taskbar;

public sealed class QueuedStep
{
	public bool Queued { get; private set; }

	public bool Ask()
	{
		if (Queued)
		{
			return false;
		}
		Queued = true;
		return true;
	}

	public bool Take()
	{
		bool queued = Queued;
		Queued = false;
		return queued;
	}
}
