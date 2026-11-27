namespace Melora.Taskbar;

public readonly record struct TaskbarScene(bool VisibleWindow, bool MaximisedWindow, bool Start, bool Search, bool TaskView)
{
	public static readonly TaskbarScene Desktop;

	public bool Holds(TaskbarState s)
	{
		return s switch
		{
			TaskbarState.VisibleWindow => VisibleWindow, 
			TaskbarState.MaximisedWindow => MaximisedWindow, 
			TaskbarState.Start => Start, 
			TaskbarState.Search => Search, 
			TaskbarState.TaskView => TaskView, 
			_ => true, 
		};
	}
}
