using Melora.Diagnostics;

namespace Melora.Platform;

public static class Quitting
{
	public static string? Reason { get; private set; }

	public static void Now(string why)
	{
		Say(why);
		Native.PostQuitMessage(0);
	}

	public static void Say(string why)
	{
		Log.Info("quitting: " + why);
		if (Reason == null)
		{
			Reason = why;
		}
	}
}
