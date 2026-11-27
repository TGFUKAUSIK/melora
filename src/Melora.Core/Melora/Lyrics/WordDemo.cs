using System;
using System.Collections.Generic;

namespace Melora.Lyrics;

public static class WordDemo
{
	public const double Length = 14.0;

	public static readonly IReadOnlyList<LyricLine> Lines = new global::_003C_003Ez__ReadOnlyArray<LyricLine>(new LyricLine[4]
	{
		new LyricLine(0, 0.4, "Turn the lights down low"),
		new LyricLine(1, 3.7, "Let the Melora find the song"),
		new LyricLine(2, 7.1, "Every word arrives on time"),
		new LyricLine(3, 10.5, "Stay until the morning")
	});

	public static readonly IReadOnlyList<LyricWord> Words = WordTiming.Words(Lines);

	public static double Position(DateTimeOffset date)
	{
		return (date - new DateTimeOffset(2001, 1, 1, 0, 0, 0, TimeSpan.Zero)).TotalSeconds % 14.0;
	}
}
