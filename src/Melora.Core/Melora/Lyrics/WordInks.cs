using System;

namespace Melora.Lyrics;

public readonly record struct WordInks(Ink Now, Ink Past, Ink Next, Ink Cursor)
{
	public static WordInks Current(CoverPalette palette, int ink, LyricsBackdrop effectiveBackdrop)
	{
		bool flag = effectiveBackdrop == LyricsBackdrop.White;
		Ink ink2 = new Ink(1.0, 0.3, 0.3);
		if (ink >= 0 && ink < LyricsLook.Inks.Length)
		{
			Ink ink3 = LyricsLook.Inks[ink];
			if (flag && ink == 0)
			{
				ink3 = Ink.Black;
			}
			if (effectiveBackdrop == LyricsBackdrop.Black && ink == 1)
			{
				ink3 = Ink.White;
			}
			return new WordInks(ink3, ink3, flag ? Ink.Black : Ink.White, ink2);
		}
		if (!palette.Colourful)
		{
			if (!flag)
			{
				return new WordInks(Ink.White, Ink.Grey(0.8), Ink.White, ink2);
			}
			return new WordInks(Ink.Black, Ink.Grey(0.3), Ink.Black, ink2);
		}
		(double H, double S, double V) hsv = palette.Accent.Hsv;
		double item = hsv.H;
		double item2 = hsv.S;
		double item3 = hsv.V;
		bool flag2 = item < 0.07 || item > 0.92;
		if (flag)
		{
			Ink now = Ink.FromHsv(item, Math.Max(item2, 0.7), 0.6).Lowered(0.3);
			Ink past = Ink.FromHsv(item, Math.Max(item2 * 0.8, 0.4), 0.55).Lowered(0.4);
			return new WordInks(now, past, Ink.Black, flag2 ? Ink.Black : ink2);
		}
		Ink now2 = Ink.FromHsv(item, Math.Min(item2, 0.68), Math.Max(item3, 0.98)).Lifted(0.62);
		Ink past2 = Ink.FromHsv(item, Math.Min(item2, 0.5), 0.92).Lifted(0.72);
		return new WordInks(now2, past2, Ink.White, flag2 ? Ink.White : ink2);
	}
}
