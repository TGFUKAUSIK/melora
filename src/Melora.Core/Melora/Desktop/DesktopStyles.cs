using System;

namespace Melora.Desktop;

public static class DesktopStyles
{
	public static readonly DesktopStyle[] All = new DesktopStyle[4]
	{
		DesktopStyle.Turntable,
		DesktopStyle.Sleeve,
		DesktopStyle.Aura,
		DesktopStyle.Words
	};

	public static readonly DesktopStyle[] Picker;

	public static string Raw(DesktopStyle s)
	{
		return s switch
		{
			DesktopStyle.Sleeve => "sleeve", 
			DesktopStyle.Aura => "aura", 
			DesktopStyle.Words => "words", 
			DesktopStyle.Live => "live", 
			_ => "turntable", 
		};
	}

	public static DesktopStyle Parse(string? raw)
	{
		switch (raw)
		{
		case "sleeve":
			return DesktopStyle.Sleeve;
		case "aura":
			return DesktopStyle.Aura;
		case "words":
			return DesktopStyle.Words;
		case "live":
		case "voxels":
			return DesktopStyle.Live;
		default:
			return DesktopStyle.Turntable;
		}
	}

	public static string Symbol(DesktopStyle s)
	{
		return s switch
		{
			DesktopStyle.Sleeve => "square.on.circle", 
			DesktopStyle.Aura => "sparkles", 
			DesktopStyle.Words => "textformat.size", 
			DesktopStyle.Live => "play.rectangle.fill", 
			_ => "opticaldisc", 
		};
	}

	static DesktopStyles()
	{
		DesktopStyle[] all = All;
		int num = 0;
		DesktopStyle[] array = new DesktopStyle[1 + all.Length];
		ReadOnlySpan<DesktopStyle> readOnlySpan = new ReadOnlySpan<DesktopStyle>(all);
		readOnlySpan.CopyTo(new Span<DesktopStyle>(array).Slice(num, readOnlySpan.Length));
		num += readOnlySpan.Length;
		array[num] = DesktopStyle.Live;
		Picker = array;
	}
}
