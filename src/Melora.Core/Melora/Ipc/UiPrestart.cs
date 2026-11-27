namespace Melora.Ipc;

public sealed class UiPrestart
{
	public const long QuietMs = 120000L;

	private bool ahead;

	private bool used;

	private long quietUntil = long.MinValue;

	public bool MayStart(long nowMs)
	{
		return nowMs >= quietUntil;
	}

	public void Started()
	{
		ahead = true;
		used = false;
	}

	public void Used()
	{
		used = true;
	}

	public void Ended(long nowMs)
	{
		if (ahead && !used)
		{
			quietUntil = nowMs + 120000;
		}
		ahead = (used = false);
	}

	public void Failed(long nowMs)
	{
		if (ahead)
		{
			quietUntil = nowMs + 120000;
		}
		ahead = (used = false);
	}
}
