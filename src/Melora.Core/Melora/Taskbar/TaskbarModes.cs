using System;

namespace Melora.Taskbar;

public static class TaskbarModes
{
	public static readonly TaskbarMode[] All = Enum.GetValues<TaskbarMode>();

	public static TaskbarMode Parse(string? s)
	{
		return s?.ToLowerInvariant() switch
		{
			"normal" => TaskbarMode.Normal, 
			"opaque" => TaskbarMode.Opaque, 
			"clear" => TaskbarMode.Clear, 
			"blur" => TaskbarMode.Blur, 
			"acrylic" => TaskbarMode.Acrylic, 
			"album" => TaskbarMode.Album, 
			"beat" => TaskbarMode.Beat, 
			_ => TaskbarMode.Normal, 
		};
	}

	public static string Name(TaskbarMode m)
	{
		return m.ToString().ToLowerInvariant();
	}

	public static bool FromMusic(TaskbarMode m)
	{
		if ((uint)(m - 5) <= 1u)
		{
			return true;
		}
		return false;
	}
}
