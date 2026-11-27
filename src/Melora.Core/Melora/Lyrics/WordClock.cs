using System;
using System.Collections.Generic;

namespace Melora.Lyrics;

public sealed class WordClock
{
	private const double LongPause = 1.8;

	private const double Move = 0.2;

	public IReadOnlyList<LyricWord> Words { get; }

	public double Position { get; }

	public int Index { get; }

	public double Scroll { get; }

	public double SinceStart
	{
		get
		{
			if (Index < 0)
			{
				return 0.0;
			}
			return Position - Words[Index].Start;
		}
	}

	private static double Landing(double t)
	{
		double num = t - 1.0;
		return 1.0 + 2.0 * num * num * num + num * num;
	}

	public WordClock(IReadOnlyList<LyricWord> words, double position)
	{
		Words = words;
		Position = position;
		int num = 0;
		int num2 = words.Count;
		while (num < num2)
		{
			int num3 = (num + num2) / 2;
			if (words[num3].Start <= position)
			{
				num = num3 + 1;
			}
			else
			{
				num2 = num3;
			}
		}
		Index = num - 1;
		if (Index < 0)
		{
			Scroll = -1.0;
			return;
		}
		LyricWord lyricWord = words[Index];
		double t = Math.Min((position - lyricWord.Start) / Math.Min(0.2, Math.Max(lyricWord.End - lyricWord.Start, 0.05)), 1.0);
		Scroll = (double)(Index - 1) + Landing(t);
	}

	private double PauseBefore(int j)
	{
		if (j <= 0)
		{
			return double.PositiveInfinity;
		}
		return Words[j].Start - Words[j - 1].End;
	}

	private static double Clamp(double x)
	{
		return Math.Min(Math.Max(x, 0.0), 1.0);
	}

	public double Shown(int j)
	{
		if (j < 0 || j >= Words.Count)
		{
			return 0.0;
		}
		if (j == Index)
		{
			if (j + 1 != Words.Count && !(PauseBefore(j + 1) > 1.8))
			{
				return 1.0;
			}
			return 1.0 - Clamp((Position - Words[j].End - 0.7) / 0.35);
		}
		if (j > Index)
		{
			if (!(PauseBefore(j) > 1.8))
			{
				return 1.0;
			}
			return Clamp((Position - Words[j].Start + 0.45) / 0.3);
		}
		return (Index >= Words.Count || !(PauseBefore(Index) > 1.8) || j != Index - 1) ? 1 : 0;
	}

	public (int Start, int End) LineOf(int i)
	{
		int num = i;
		int j = i + 1;
		while (num > 0 && Words[num - 1].Line == Words[i].Line)
		{
			num--;
		}
		for (; j < Words.Count && Words[j].Line == Words[i].Line; j++)
		{
		}
		return (Start: num, End: j);
	}
}
