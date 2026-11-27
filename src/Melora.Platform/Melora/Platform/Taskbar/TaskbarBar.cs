namespace Melora.Platform.Taskbar;

public sealed record TaskbarBar(nint Hwnd, nint Monitor, bool Primary);
