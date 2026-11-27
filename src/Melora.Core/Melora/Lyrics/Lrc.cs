using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Melora.Lyrics;

public static class Lrc
{
	public const string Gap = "♪";

	public static List<LyricLine> Parse(string source)
	{
		List<(double, string)> list = new List<(double, string)>();
		foreach (string item in SplitLines(source))
		{
			ReadOnlySpan<char> span = item.AsSpan();
			List<double> list2 = new List<double>();
			while (span.Length > 0 && span[0] == '[')
			{
				int num = span.IndexOf(']');
				if (num <= 0)
				{
					break;
				}
				string[] array = span.Slice(1, num - 1).ToString().Split(':', StringSplitOptions.RemoveEmptyEntries);
				if (array.Length == 2)
				{
					double? num2 = SwiftDouble(array[0]);
					if (num2.HasValue)
					{
						double valueOrDefault = num2.GetValueOrDefault();
						num2 = SwiftDouble(array[1]);
						if (num2.HasValue)
						{
							double valueOrDefault2 = num2.GetValueOrDefault();
							list2.Add(valueOrDefault * 60.0 + valueOrDefault2);
						}
					}
				}
				span = span.Slice(num + 1);
			}
			string text = WithoutWordTags(span.ToString().Trim(' ', '\t'));
			foreach (double item2 in list2)
			{
				list.Add((item2, (text.Length == 0) ? "♪" : text));
			}
		}
		return list
			.Select((t, i) => (t: t, i: i))
			.OrderBy(x => x.t.Item1)
			.ThenBy(x => x.i)
			.Select((x, n) => new LyricLine(n, x.t.Item1, x.t.Item2))
			.ToList();
	}

	public static string WithoutWordTags(string text)
	{
		if (text.IndexOf('<') < 0 && text.IndexOf('[') < 0)
		{
			return text;
		}
		string text2 = WordTag().Replace(text, "");
		if (text2.Length == text.Length)
		{
			return text;
		}
		return Spaces().Replace(text2, " ").Trim(' ', '\t');
	}

 static readonly Regex __r_WordTag = new Regex("<[0-9]{1,3}:[0-9]{1,2}(?:[.:][0-9]{1,3})?>|\\[[0-9]{1,3}:[0-9]{1,2}(?:[.:][0-9]{1,3})?\\]", RegexOptions.CultureInvariant);
 static Regex WordTag() => __r_WordTag;

 static readonly Regex __r_Spaces = new Regex("[ \\t]{2,}", RegexOptions.CultureInvariant);
 static Regex Spaces() => __r_Spaces;

	internal static IEnumerable<string> SplitLines(string s)
	{
		return s.Split(new char[7] { '\n', '\r', '\v', '\f', '\u0085', '\u2028', '\u2029' }, StringSplitOptions.RemoveEmptyEntries);
	}

	private static double? SwiftDouble(string s)
	{
		if (s.Length == 0 || s.Any(char.IsWhiteSpace))
		{
			return null;
		}
		if (!double.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var result))
		{
			return null;
		}
		return result;
	}
}
