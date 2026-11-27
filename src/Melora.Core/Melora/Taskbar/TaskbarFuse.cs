namespace Melora.Taskbar;

public sealed class TaskbarFuse
{
	public const int Limit = 2;

	public int Crashes { get; private set; }

	public bool Tripped => Crashes >= 2;

	public static bool IsCrash(int exitCode)
	{
		return (uint)exitCode >= 3221225472u;
	}

	public bool ExplorerExited(int exitCode, bool applied)
	{
		if (!applied || !IsCrash(exitCode) || Tripped)
		{
			return false;
		}
		Crashes++;
		return Tripped;
	}

	public void Reset()
	{
		Crashes = 0;
	}

	public static bool KeepOff(bool uiOn, bool uiSawFuse, bool on, bool fuseNoted)
	{
		if (uiOn && !on && fuseNoted)
		{
			return !uiSawFuse;
		}
		return false;
	}
}
