using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Melora.Taskbar;

public sealed class TaskbarSettings
{
	[JsonPropertyName("enabled")]
	public bool Enabled { get; set; }

	[JsonPropertyName("mode")]
	public string Mode { get; set; } = "clear";

	[JsonPropertyName("color")]
	public string Color { get; set; } = "#00000000";

	[JsonPropertyName("hideLine")]
	public bool HideLine { get; set; }

	[JsonPropertyName("allowWithMods")]
	public bool AllowWithMods { get; set; }

	[JsonPropertyName("visibleWindow")]
	public TaskbarLookSetting VisibleWindow { get; set; } = new TaskbarLookSetting(enabled: false, "blur", "#33000000");

	[JsonPropertyName("maximisedWindow")]
	public TaskbarLookSetting MaximisedWindow { get; set; } = new TaskbarLookSetting(enabled: true, "acrylic", "#CC202020");

	[JsonPropertyName("start")]
	public TaskbarLookSetting Start { get; set; } = new TaskbarLookSetting(enabled: false, "normal", "#00000000");

	[JsonPropertyName("search")]
	public TaskbarLookSetting Search { get; set; } = new TaskbarLookSetting(enabled: false, "normal", "#00000000");

	[JsonPropertyName("taskView")]
	public TaskbarLookSetting TaskView { get; set; } = new TaskbarLookSetting(enabled: false, "normal", "#00000000");

	[JsonIgnore]
	public IReadOnlyList<(TaskbarState State, TaskbarLookSetting Look)> States => new global::_003C_003Ez__ReadOnlyArray<(TaskbarState, TaskbarLookSetting)>(new(TaskbarState, TaskbarLookSetting)[5]
	{
		(TaskbarState.VisibleWindow, VisibleWindow),
		(TaskbarState.MaximisedWindow, MaximisedWindow),
		(TaskbarState.Start, Start),
		(TaskbarState.Search, Search),
		(TaskbarState.TaskView, TaskView)
	});
}
