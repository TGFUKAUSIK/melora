namespace Melora.Keys;

public sealed class SoundOutputGate
{
	public const double RetryAfter = 60.0;

	private bool down;

	private double retryAt;

	private bool playFailTold;

	public bool Down => down;

	public bool MayTry(double now)
	{
		if (down)
		{
			return now >= retryAt;
		}
		return true;
	}

	public bool Failed(double now)
	{
		bool result = !down;
		down = true;
		retryAt = now + 60.0;
		return result;
	}

	public bool Opened()
	{
		bool result = down;
		down = false;
		return result;
	}

	public bool PlayFailed()
	{
		bool result = !playFailTold;
		playFailTold = true;
		return result;
	}

	public void Played()
	{
		playFailTold = false;
	}

	public void Reset()
	{
		down = false;
		playFailTold = false;
	}
}
