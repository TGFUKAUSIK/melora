using System.Collections.Generic;
using System.Linq;
using Melora.Taskbar;

namespace Melora.Platform.Taskbar;

public sealed class TaskbarSnapshot
{
	public required IReadOnlyList<TaskbarBar> Bars { get; init; }

	public required IReadOnlyDictionary<nint, (bool Visible, bool Maximised)> Monitors { get; init; }

	public bool Start { get; init; }

	public bool Search { get; init; }

	public bool TaskView { get; init; }

	public TaskbarScene SceneFor(TaskbarBar bar)
	{
		(bool, bool) value;
		(bool, bool) tuple = (Monitors.TryGetValue(bar.Monitor, out value) ? value : default((bool, bool)));
		return new TaskbarScene(tuple.Item1, tuple.Item2, Start, Search, TaskView);
	}

	public TaskbarScene PrimaryScene()
	{
		TaskbarBar taskbarBar = Bars.FirstOrDefault((TaskbarBar b) => b.Primary);
		if ((object)taskbarBar == null)
		{
			return new TaskbarScene(VisibleWindow: false, MaximisedWindow: false, Start, Search, TaskView);
		}
		return SceneFor(taskbarBar);
	}
}
