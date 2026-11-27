using System.Linq;

namespace Melora.Lock;

public static class LockClockFonts
{
	public static readonly LockClockFont[] All = new LockClockFont[7]
	{
		LockClockFont.Rounded,
		LockClockFont.Classic,
		LockClockFont.Light,
		LockClockFont.Serif,
		LockClockFont.Mono,
		LockClockFont.Tall,
		LockClockFont.Mond
	};

	public static string Key(LockClockFont f)
	{
		return f.ToString().ToLowerInvariant();
	}

	public static bool Weekday(LockClockFont f)
	{
		return f == LockClockFont.Mond;
	}

	public static LockClockFont Parse(string? key)
	{
		return All.FirstOrDefault((LockClockFont f) => Key(f) == key, LockClockFont.Rounded);
	}

	public static string Title(LockClockFont f)
	{
		return f.ToString();
	}

	public static LockTypeface Face(LockClockFont f)
	{
		return f switch
		{
			LockClockFont.Rounded => new LockTypeface("Rounded", 400, 1.0), 
			LockClockFont.Classic => new LockTypeface("Default", 600, 1.0), 
			LockClockFont.Light => new LockTypeface("Default", 100, 1.0), 
			LockClockFont.Serif => new LockTypeface("Serif", 500, 1.0), 
			LockClockFont.Mono => new LockTypeface("Monospaced", 500, 0.9), 
			LockClockFont.Tall => new LockTypeface("Compressed", 700, 1.04), 
			_ => new LockTypeface("Default", 600, 1.0), 
		};
	}

	public static LockTypeface DateFace(LockClockFont f)
	{
		if (f != LockClockFont.Rounded)
		{
			return Face(f);
		}
		return new LockTypeface("Default", 600, 1.0);
	}
}
