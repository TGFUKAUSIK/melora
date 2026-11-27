namespace Melora.Wallpapers;

public readonly record struct WallpaperMonitor(string Id, int Left, int Top, int Width, int Height)
{
	public bool Main
	{
		get
		{
			if (Left == 0 && Top == 0 && Width > 0)
			{
				return Height > 0;
			}
			return false;
		}
	}
}
