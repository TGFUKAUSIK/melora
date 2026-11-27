using Melora.Diagnostics;

namespace Melora.Platform.Lock;

public sealed class ScreenKeeper
{
	private bool on;

	public void Set(bool keep)
	{
		if (keep != on)
		{
			on = keep;
			LockNative.SetThreadExecutionState(keep ? 2147483650u : 2147483648u);
			Log.Info(keep ? "screen kept on (words on Melora Lock)" : "screen may sleep again");
		}
	}
}
