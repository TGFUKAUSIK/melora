using System.Text.Json.Serialization;

namespace Melora.Taskbar;

public sealed class TaskbarLookSetting
{
	[JsonPropertyName("mode")]
	public string Mode { get; set; } = "clear";

	[JsonPropertyName("color")]
	public string Color { get; set; } = "#00000000";

	[JsonPropertyName("enabled")]
	public bool Enabled { get; set; }

	public TaskbarLookSetting()
	{
	}

	public TaskbarLookSetting(bool enabled, string mode, string color)
	{
		Enabled = enabled;
		Mode = mode;
		Color = color;
	}
}
