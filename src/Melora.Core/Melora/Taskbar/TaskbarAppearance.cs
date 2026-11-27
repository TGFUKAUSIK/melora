namespace Melora.Taskbar;

public readonly record struct TaskbarAppearance(TaskbarMode Mode, uint Argb)
{
	public bool IsNormal => Mode == TaskbarMode.Normal;

	public static readonly TaskbarAppearance Normal = new TaskbarAppearance(TaskbarMode.Normal, 0u);
}
