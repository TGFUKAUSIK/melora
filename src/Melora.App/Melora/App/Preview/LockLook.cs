using System;
using Melora.Lock;
using Melora.Media;
using Melora.Rendering;
using Melora.Settings;

namespace Melora.App.Preview;

internal sealed record LockLook(LockBackdropKind Kind, Artwork? Picture, double Blur, Track Track, Artwork? Art, LockClockFont Font, bool GlassClock, bool Record, string Glass, double PlayerSize, double CardOpacity, double ClockSize, DateTime Now)
{
	public static LockLook From(MeloraSettings s, LockBackdropKind kind, Artwork? picture, Track track, Artwork? art, DateTime now)
	{
		double blur = Looks.LockBlur(s);
		LockClockFont font = LockClockFonts.Parse(s.LockClockFont);
		bool lockClockGlass = s.LockClockGlass;
		bool lockRecord = s.LockRecord;
		string lockGlass = s.LockGlass;
		bool flag = ((lockGlass == "frosted" || lockGlass == "dark") ? true : false);
		return new LockLook(kind, picture, blur, track, art, font, lockClockGlass, lockRecord, flag ? s.LockGlass : "liquid", Looks.LockPlayerSize(s), Looks.LockPlayerOpacity(s), LockClockLook.ClockSize(s), now);
	}
}
