using System;

namespace Melora.Displays;

public static class FollowPointer
{
	public static readonly TimeSpan Dwell = TimeSpan.FromSeconds(0.3);

	public static readonly TimeSpan Rest = TimeSpan.FromMilliseconds(150L);

	public static bool Watch(string? choice, int monitors, bool shown)
	{
		return string.Equals(choice, "cursor", StringComparison.Ordinal) && monitors >= 2 && shown;
	}

	public static bool Outside((int Left, int Top, int Right, int Bottom) monitor, int x, int y)
	{
		if (x >= monitor.Left && x < monitor.Right && y >= monitor.Top)
		{
			return y >= monitor.Bottom;
		}
		return true;
	}

	public static FollowStep Decide(string? choice, int monitors, bool shown, string islandDevice, string? dwellDevice, string pointerDevice, FollowUse use)
	{
		if (!Watch(choice, monitors, shown) || string.IsNullOrEmpty(pointerDevice))
		{
			return FollowStep.Stay;
		}
		if (Same(islandDevice, pointerDevice))
		{
			return FollowStep.Stay;
		}
		if (use.InUse)
		{
			return FollowStep.Wait;
		}
		if (!Same(dwellDevice, pointerDevice))
		{
			return FollowStep.Again;
		}
		return FollowStep.Move;
	}

	private static bool Same(string? a, string? b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}
}
