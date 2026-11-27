using System;
using System.Collections.Generic;
using Melora.Taskbar;

namespace Melora.Platform.Taskbar;

public interface ITaskbarEngine : IDisposable
{
	bool Applied { get; }

	void Apply(IReadOnlyList<(TaskbarBar Bar, TaskbarAppearance Look)> looks, bool hideLine, bool? dark);

	void Restore();
}
