using System;

namespace Melora.Lock;

public sealed class LockSoundRule
{
	private DateTimeOffset meloraLockGoneAt = DateTimeOffset.MinValue;

	private bool meloraLockUp;

	public bool meloraLockShown(DateTimeOffset now)
	{
		meloraLockUp = true;
		return true;
	}

	public bool meloraLockGone(bool ownerLetIn, DateTimeOffset now)
	{
		meloraLockUp = false;
		meloraLockGoneAt = now;
		return ownerLetIn;
	}

	public bool SessionLocked(DateTimeOffset now)
	{
		if (!meloraLockUp)
		{
			return now - meloraLockGoneAt > TimeSpan.FromSeconds(3L);
		}
		return false;
	}

	public static bool SessionUnlocked()
	{
		return true;
	}
}
