namespace Melora.Taskbar;

public static class TaskbarSupport
{
	public const int AccentMinBuild = 17134;

	public const int XamlMinBuild = 22621;

	public const int XamlMaxBuild = 26999;

	public static TaskbarEngine EngineFor(int build)
	{
		if (build < 22621)
		{
			if (build < 17134)
			{
				return TaskbarEngine.None;
			}
			return TaskbarEngine.Accent;
		}
		if (build <= 26999)
		{
			return TaskbarEngine.Xaml;
		}
		return TaskbarEngine.None;
	}

	public static string? Reason(int build)
	{
		if (build >= 17134)
		{
			if (build > 26999)
			{
				return "Taskbar.UncheckedBuild";
			}
			return null;
		}
		return "Taskbar.NeedsNewerWindows";
	}

	public static bool CanHideLine(int build)
	{
		return EngineFor(build) == TaskbarEngine.Xaml;
	}
}
