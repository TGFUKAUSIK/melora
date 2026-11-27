namespace Melora.Wallpapers;

public interface ISpanMemory
{
	WallpaperPosition? Before { get; set; }

	SpanPictures? Pictures { get; set; }
}
