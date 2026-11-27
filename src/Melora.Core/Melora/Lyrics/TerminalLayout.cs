using System;
using System.Collections.Generic;

namespace Melora.Lyrics;

public static class TerminalLayout
{
	public sealed record Row(int Id, CodeLine Line, int Typed, bool Finished, bool Block, double Slot);

	public static List<Row> Rows(WordClock clock)
	{
		List<Row> list = new List<Row>();
		if (clock.Index < 0)
		{
			return list;
		}
		IReadOnlyList<LyricWord> words = clock.Words;
		(int, int) tuple = clock.LineOf(clock.Index);
		double num = Math.Min((clock.Position - words[tuple.Item1].Start) / 0.16, 1.0);
		double num2 = 1.0 - Math.Pow(1.0 - num, 3.0);
		(int, int) tuple2 = tuple;
		for (int i = 0; i <= 3; i++)
		{
			CodeLine codeLine = new CodeLine(Slice(words, tuple2), words[tuple2.Item1].Line);
			if (i == 0)
			{
				(int typed, bool typing) tuple3 = Progress(clock, codeLine, tuple2);
				int item = tuple3.typed;
				bool item2 = tuple3.typing;
				bool flag = item >= CodeLine.Length(codeLine.Plain);
				bool flag2 = (long)Math.Floor(clock.Position * 3.8) % 2 == 0;
				list.Add(new Row(words[tuple2.Item1].Line, codeLine, item, flag, !flag && (item2 || flag2), 1.0 - num2));
			}
			else
			{
				list.Add(new Row(words[tuple2.Item1].Line, codeLine, CodeLine.Length(codeLine.Plain), Finished: true, Block: false, (double)(-i + 1) - num2));
			}
			if (tuple2.Item1 <= 0)
			{
				break;
			}
			tuple2 = clock.LineOf(tuple2.Item1 - 1);
		}
		return list;
	}

	private static IEnumerable<LyricWord> Slice(IReadOnlyList<LyricWord> words, (int Start, int End) r)
	{
		var (i, _) = r;
		for (; i < r.End; i++)
		{
			yield return words[i];
		}
	}

	internal static (int typed, bool typing) Progress(WordClock clock, CodeLine line, (int Start, int End) range)
	{
		int num = 0;
		int num2 = range.End - range.Start;
		for (int i = 0; i < num2; i++)
		{
			LyricWord lyricWord = clock.Words[range.Start + i];
			if (!(clock.Position >= lyricWord.Start))
			{
				return (typed: num, typing: false);
			}
			int num3 = CodeLine.Length(line.Tokens[i]);
			double num4 = Math.Min(0.045 * (double)num3 + 0.03, Math.Max(lyricWord.End - lyricWord.Start, 0.05));
			double num5 = Math.Min((clock.Position - lyricWord.Start) / num4, 1.0);
			num += (int)Math.Ceiling((double)num3 * num5);
			if (num5 < 1.0)
			{
				return (typed: num, typing: true);
			}
			if (i + 1 < num2)
			{
				num++;
			}
		}
		return (typed: num, typing: false);
	}

	public static (double Scale, double Y, double Opacity) Look(double slot)
	{
		(double, double, double, double)[] array = new(double, double, double, double)[5]
		{
			(1.0, 1.0, 0.08, 0.0),
			(0.0, 1.0, 0.0, 1.0),
			(-1.0, 0.74, -0.086, 0.86),
			(-2.0, 0.62, -0.155, 0.46),
			(-3.0, 0.54, -0.21, 0.0)
		};
		for (int i = 0; i + 1 < array.Length; i++)
		{
			(double, double, double, double) tuple = array[i];
			(double, double, double, double) tuple2 = array[i + 1];
			(double, double, double, double) tuple3 = tuple;
			if (slot <= tuple3.Item1 && slot >= tuple2.Item1)
			{
				double num = (tuple3.Item1 - slot) / (tuple3.Item1 - tuple2.Item1);
				return (Scale: tuple3.Item2 + (tuple2.Item2 - tuple3.Item2) * num, Y: tuple3.Item3 + (tuple2.Item3 - tuple3.Item3) * num, Opacity: tuple3.Item4 + (tuple2.Item4 - tuple3.Item4) * num);
			}
		}
		return (Scale: 0.54, Y: -0.21, Opacity: 0.0);
	}
}
