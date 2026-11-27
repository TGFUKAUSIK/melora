namespace Melora.Lock;

public static class meloraLockOptions
{
	public const string DefaultHotkey = "Ctrl+Alt+L";

	public static readonly int[] IdleMinutes = new int[5] { 0, 5, 10, 15, 30 };
}
