using System.Collections.Generic;
using Melora.Lyrics;
using Melora.Settings;

namespace Melora.Rendering.Lyrics;

public sealed record LyricsScene(IReadOnlyList<LyricWord> Words, double Position, double Centre, LyricsStyle Style, WordInks Inks, bool Pictures, LyricsBackdrop Backdrop, Artwork? Artwork, double Time, float Scatter, float Tilt, float Bulge, bool CoverInWords)
{
	public LyricsStatus Status { get; init; } = LyricsStatus.Synced;

	public static LyricsScene From(MeloraSettings s, IReadOnlyList<LyricWord> words, double position, Artwork? art, double time, double centre = 0.5, LyricsStyle? style = null, LyricsStatus status = LyricsStatus.Synced)
	{
		LyricsStyle style2 = style ?? LyricsLook.Style(s.LyricsStyle);
		LyricsBackdrop lyricsBackdrop = LyricsLook.Effective(style2, LyricsLook.Backdrop(s.LyricsBackdrop));
		return new LyricsScene(words, position, centre, style2, WordInks.Current(Palette(art), s.LyricsInk, lyricsBackdrop), s.LyricsPictures, lyricsBackdrop, art, time, (float)s.LyricsScatter, (float)s.LyricsTilt, (float)s.LyricsBulge, s.LyricsCoverInWords)
		{
			Status = status
		};
	}

	public static CoverPalette Palette(Artwork? art)
	{
		return art?.LyricsPalette ?? CoverPalette.Plain;
	}
}
