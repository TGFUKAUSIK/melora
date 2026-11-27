using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Lyrics;

public static class LinesLayout
{
	public static List<(int Id, string Text, bool Current)> Around(WordClock clock)
	{
		List<(int, string, bool)> list = new List<(int, string, bool)>();
		IReadOnlyList<LyricWord> words = clock.Words;
		if (words.Count == 0)
		{
			return list;
		}
		int i = Math.Max(clock.Index, 0);
		(int, int) r = clock.LineOf(i);
		if (r.Item1 > 0)
		{
			(int, int) r2 = clock.LineOf(r.Item1 - 1);
			list.Add((words[r2.Item1].Line, Join(r2), false));
		}
		list.Add((words[r.Item1].Line, Join(r), true));
		if (r.Item2 < words.Count)
		{
			(int, int) r3 = clock.LineOf(r.Item2);
			list.Add((words[r3.Item1].Line, Join(r3), false));
		}
		return list;
		string Join((int Start, int End) tuple)
		{
			return string.Join(' ', from index in Enumerable.Range(tuple.Start, tuple.End - tuple.Start)
				select words[index].Text);
		}
	}
}
