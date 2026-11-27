namespace Melora.Wallpapers;

public readonly record struct WallpaperSetRoute(WallpaperTarget Target, bool DesktopChanged, OwnWallpaperSet? Own);
