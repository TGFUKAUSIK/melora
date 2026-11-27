namespace Melora.Taskbar;

public readonly record struct WindowFacts(string ClassName, string Exe, bool Visible, bool Cloaked, bool Minimized, bool Maximized, bool ToolWindow, bool NoActivate, bool OwnProcess, int Width, int Height, bool CoversMonitor);
