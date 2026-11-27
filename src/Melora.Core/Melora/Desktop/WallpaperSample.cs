namespace Melora.Desktop;

public sealed record WallpaperSample(byte[] Bgra, int Width, int Height)
{
	public bool Valid
	{
		get
		{
			if (Width > 0 && Height > 0)
			{
				return Bgra.Length >= Width * Height * 4;
			}
			return false;
		}
	}
}
