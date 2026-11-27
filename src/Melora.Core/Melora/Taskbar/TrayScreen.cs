namespace Melora.Taskbar;

public readonly record struct TrayScreen(int Left, int Top, int Right, int Bottom, int WorkLeft, int WorkTop, int WorkRight, int WorkBottom, double Scale, bool Primary);
