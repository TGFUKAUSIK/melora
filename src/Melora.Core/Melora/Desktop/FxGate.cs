namespace Melora.Desktop;

public static class FxGate
{
	public static bool Runs(bool on, bool allowed, bool displayOn, bool windowsLocked, bool meloraLockUp, bool covered)
	{
		if (on && allowed && displayOn && !windowsLocked && !meloraLockUp)
		{
			return !covered;
		}
		return false;
	}
}
