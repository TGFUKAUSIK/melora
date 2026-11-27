using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Melora.Lyrics;

public static class WordTiming
{
	private const double SecondsPerBeat = 0.62;

	private static readonly HashSet<string> Light = new HashSet<string>
	{
		"a", "an", "the", "of", "to", "in", "on", "at", "and", "or",
		"but", "for", "is", "it", "i", "im", "my", "me", "we", "you",
		"your", "youre"
	};

	private static readonly HashSet<string> Vowels = Characters("aeiouyàáâäãåèéêëìíîïòóôöõùúûüýÿæœаеёиоуыэюяіїє").ToHashSet();

	public static List<LyricWord> Words(IReadOnlyList<LyricLine> lines)
	{
		List<LyricLine> list = lines.Where((LyricLine l) => l.Time >= 0.0).ToList();
		List<LyricWord> list2 = new List<LyricWord>();
		for (int num = 0; num < list.Count; num++)
		{
			LyricLine lyricLine = list[num];
			List<string> parts = Tokens(lyricLine.Text);
			if (parts.Count == 0)
			{
				continue;
			}
			List<double> list3 = parts.Select((string p, int j) => Weight(p, j == parts.Count - 1)).ToList();
			double num2 = list3.Sum();
			double num3 = ((num + 1 < list.Count) ? (list[num + 1].Time - lyricLine.Time) : (num2 * 0.62));
			if (num3 > 0.05)
			{
				double num4 = Math.Min(num3 * 0.94, num2 * 0.62);
				double num5 = lyricLine.Time;
				for (int num6 = 0; num6 < parts.Count; num6++)
				{
					double num7 = num4 * list3[num6] / num2;
					list2.Add(new LyricWord(list2.Count, lyricLine.Id, parts[num6], num5, num5 + num7));
					num5 += num7;
				}
			}
		}
		return list2;
	}

	public static List<string> Tokens(string text)
	{
		List<string> list = new List<string>();
		foreach (string item in SplitWhitespace(text))
		{
			string text2 = string.Concat(from c in Characters(item)
				where !"()[]{}".Contains(c)
				select c);
			if (!Characters(text2).Any((string c) => IsLetter(c) || IsNumber(c)))
			{
				if (text2 == "&")
				{
					list.Add("&");
				}
				continue;
			}
			if (!text2.EnumerateRunes().Any(IsUnspaced))
			{
				list.Add(text2);
				continue;
			}
			foreach (string item2 in Characters(text2))
			{
				if (IsLetter(item2) || IsNumber(item2) || list.Count == 0)
				{
					list.Add(item2);
					continue;
				}
				List<string> list2 = list;
				list2[list2.Count - 1] += item2;
			}
		}
		return list;
	}

	private static bool IsUnspaced(Rune r)
	{
		if (!IsIdeographic(r.Value))
		{
			int value = r.Value;
			if (value >= 12352)
			{
				return value <= 12543;
			}
			return false;
		}
		return true;
	}

	private static bool IsIdeographic(int v)
	{
		if (v >= 101632)
		{
			if (v >= 131072)
			{
				if (v >= 196608)
				{
					if (v <= 205743)
					{
						goto IL_00e8;
					}
				}
				else if (v <= 195103)
				{
					goto IL_00e8;
				}
			}
			else if (v >= 110960)
			{
				if (v <= 111355)
				{
					goto IL_00e8;
				}
			}
			else if (v <= 101640)
			{
				goto IL_00e8;
			}
		}
		else if (v >= 19968)
		{
			if (v >= 94180)
			{
				if (v >= 94208)
				{
					if (v <= 101589)
					{
						goto IL_00e8;
					}
				}
				else if (v <= 94180)
				{
					goto IL_00e8;
				}
			}
			else if (v >= 63744)
			{
				if (v <= 64255)
				{
					goto IL_00e8;
				}
			}
			else if (v <= 40959)
			{
				goto IL_00e8;
			}
		}
		else if (v >= 12344)
		{
			if (v >= 13312)
			{
				if (v <= 19903)
				{
					goto IL_00e8;
				}
			}
			else if (v <= 12346)
			{
				goto IL_00e8;
			}
		}
		else if (v >= 12321)
		{
			if (v <= 12329)
			{
				goto IL_00e8;
			}
		}
		else if ((uint)(v - 12294) <= 1u)
		{
			goto IL_00e8;
		}
		return false;
		IL_00e8:
		return true;
	}

	internal static double Weight(string word, bool last)
	{
		string item = Letters(Lower(word));
		double num = (double)Syllables(word) * (Light.Contains(item) ? 0.6 : 1.0);
		string text = Characters(word).LastOrDefault();
		double num2 = ((text != null && ",;:.!?…".Contains(text)) ? 0.5 : 0.0);
		return num + 0.35 + num2 + (last ? 0.6 : 0.0);
	}

	public static int Syllables(string word)
	{
		string text = Letters(Lower(word));
		List<string> list = Characters(text).ToList();
		if (list.Count == 0)
		{
			return 2;
		}
		if (!list.Any(Vowels.Contains))
		{
			if (!text.EnumerateRunes().Any((Rune r) => r.Value > 11904))
			{
				return Math.Max(1, list.Count / 3);
			}
			return list.Count;
		}
		int num = 0;
		bool flag = false;
		foreach (string item in list)
		{
			bool num2 = Vowels.Contains(item);
			if (num2 && !flag)
			{
				num++;
			}
			flag = num2;
		}
		if (text.EndsWith('e') && !text.EndsWith("le", StringComparison.Ordinal) && num > 1)
		{
			num--;
		}
		return Math.Max(num, 1);
	}

	public static IEnumerable<string> Characters(string s)
	{
		TextElementEnumerator e = StringInfo.GetTextElementEnumerator(s);
		while (e.MoveNext())
		{
			yield return (string)e.Current;
		}
	}

	internal static bool IsLetter(string character)
	{
		if (Rune.TryGetRuneAt(character, 0, out var value))
		{
			return Rune.IsLetter(value);
		}
		return false;
	}

	internal static bool IsNumber(string character)
	{
		if (Rune.TryGetRuneAt(character, 0, out var value))
		{
			return Rune.IsNumber(value);
		}
		return false;
	}

	internal static string Letters(string s)
	{
		return string.Concat(Characters(s).Where(IsLetter));
	}

	internal static string Lower(string s)
	{
		return s.ToLowerInvariant();
	}

	private static IEnumerable<string> SplitWhitespace(string s)
	{
		StringBuilder word = new StringBuilder();
		foreach (string item in Characters(s))
		{
			if (Rune.TryGetRuneAt(item, 0, out var value) && Rune.IsWhiteSpace(value))
			{
				if (word.Length > 0)
				{
					yield return word.ToString();
					word.Clear();
				}
			}
			else
			{
				word.Append(item);
			}
		}
		if (word.Length > 0)
		{
			yield return word.ToString();
		}
	}
}
