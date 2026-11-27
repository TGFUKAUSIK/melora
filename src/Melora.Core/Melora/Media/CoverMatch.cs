using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Melora.Media;

public static class CoverMatch
{
	public const int SharpEnough = 600;

	public const int Size = 1600;

	public const int Wanted = 1000;

	public const int Grid = 16;

	public const double SameCover = 0.06;

	public const double SameFile = 0.02;

	public const double NearPlain = 0.18;

	private static readonly Dictionary<char, string> Cyrillic = new Dictionary<char, string>
	{
		['а'] = "a",
		['б'] = "b",
		['в'] = "v",
		['г'] = "g",
		['д'] = "d",
		['е'] = "e",
		['ё'] = "yo",
		['ж'] = "zh",
		['з'] = "z",
		['и'] = "i",
		['й'] = "y",
		['к'] = "k",
		['л'] = "l",
		['м'] = "m",
		['н'] = "n",
		['о'] = "o",
		['п'] = "p",
		['р'] = "r",
		['с'] = "s",
		['т'] = "t",
		['у'] = "u",
		['ф'] = "f",
		['х'] = "kh",
		['ц'] = "ts",
		['ч'] = "ch",
		['ш'] = "sh",
		['щ'] = "shch",
		['ъ'] = "",
		['ы'] = "y",
		['ь'] = "",
		['э'] = "e",
		['ю'] = "yu",
		['я'] = "ya",
		['і'] = "i",
		['ї'] = "yi",
		['є'] = "ye",
		['ґ'] = "g",
		['ў'] = "u",
		['ә'] = "a",
		['ғ'] = "g",
		['қ'] = "k",
		['ң'] = "n",
		['ө'] = "o",
		['ұ'] = "u",
		['ү'] = "u",
		['һ'] = "h"
	};

	public static string Fold(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(s.Length);
		string text = s.Replace("&", " and ").ToLowerInvariant().Normalize(NormalizationForm.FormD);
		foreach (char c in text)
		{
			if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
			{
				continue;
			}
			if (char.IsLetterOrDigit(c))
			{
				stringBuilder.Append(c);
			}
			else if (stringBuilder.Length > 0)
			{
				if (stringBuilder[stringBuilder.Length - 1] != ' ')
				{
					stringBuilder.Append(' ');
				}
			}
		}
		return stringBuilder.ToString().Trim();
	}

	public static string Loose(string s)
	{
		string text = Fold(Bare(s));
		if (text.Length <= 0)
		{
			return Fold(s);
		}
		return text;
	}

	public static string Strict(string s)
	{
		string text = FeatBrackets().Replace(s ?? "", " ");
		Match match = Featuring().Match(text);
		if (match.Success && match.Index > 0)
		{
			text = text.Substring(0, match.Index);
		}
		return Fold(text);
	}

	public static string Bare(string s)
	{
		if (string.IsNullOrWhiteSpace(s))
		{
			return "";
		}
		string text = s;
		Match match = DashTail().Match(text);
		if (match.Success && match.Index > 0)
		{
			text = text.Substring(0, match.Index);
		}
		text = Brackets().Replace(text, " ");
		Match match2 = Featuring().Match(text);
		if (match2.Success && match2.Index > 0)
		{
			text = text.Substring(0, match2.Index);
		}
		text = Spaces().Replace(text, " ").Trim();
		if (text.Length <= 0)
		{
			return s.Trim();
		}
		return text;
	}

	public static IReadOnlyList<string> Names(string artist)
	{
		return (from n in NameSplit().Split(artist ?? "").Select(Fold)
			where n.Length > 0
			select n).Distinct().ToList();
	}

	public static string MainArtist(string artist)
	{
		return (from n in NameSplit().Split(artist ?? "")
			select n.Trim()).FirstOrDefault((string n) => n.Length > 0) ?? "";
	}

	public static bool SameArtist(string a, string b)
	{
		string text = Fold(a);
		string text2 = Fold(b);
		if (text.Length == 0 || text2.Length == 0)
		{
			return false;
		}
		if (text == text2)
		{
			return true;
		}
		IReadOnlyList<string> readOnlyList = Names(a);
		return Names(b).Any(((IEnumerable<string>)readOnlyList).Contains<string>);
	}

	public static bool Compilation(CoverCandidate c)
	{
		bool flag = c.Various;
		string text;
		if (!flag)
		{
			text = Fold(c.AlbumArtist);
			if (text != null)
			{
				int length = text.Length;
				if (length <= 15)
				{
					if (length != 7)
					{
						if (length == 15)
						{
							switch (text[5])
							{
							case 'u':
								break;
							case 't':
								goto IL_009b;
							case 's':
								goto IL_00aa;
							default:
								goto IL_00f7;
							}
							if (text == "various artists")
							{
								goto IL_00f3;
							}
						}
					}
					else
					{
						char c2 = text[0];
						if (c2 != 'v')
						{
							if (c2 == 'с' && text == "сборник")
							{
								goto IL_00f3;
							}
						}
						else if (text == "various")
						{
							goto IL_00f3;
						}
					}
				}
				else if (length != 18)
				{
					if (length == 24 && text == "verschiedene interpreten")
					{
						goto IL_00f3;
					}
				}
				else if (text == "разные исполнители")
				{
					goto IL_00f3;
				}
			}
			goto IL_00f7;
		}
		goto IL_00fb;
		IL_00aa:
		if (text == "varios artistas")
		{
			goto IL_00f3;
		}
		goto IL_00f7;
		IL_00f3:
		bool flag2 = true;
		goto IL_00f9;
		IL_009b:
		if (text == "artistes divers")
		{
			goto IL_00f3;
		}
		goto IL_00f7;
		IL_00f9:
		flag = flag2;
		goto IL_00fb;
		IL_00f7:
		flag2 = false;
		goto IL_00f9;
		IL_00fb:
		return flag;
	}

	public static string Latin(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(s.Length + 8);
		string text = s.ToLowerInvariant();
		foreach (char c in text)
		{
			if (Cyrillic.TryGetValue(c, out string value))
			{
				stringBuilder.Append(value);
			}
			else
			{
				stringBuilder.Append(c);
			}
		}
		return Fold(stringBuilder.ToString());
	}

	public static string Skeleton(string s)
	{
		string text = Latin(s);
		if (text.Length == 0)
		{
			return "";
		}
		text = text.Replace("shch", "ш").Replace("sch", "ш").Replace("sh", "ш")
			.Replace("tch", "ч")
			.Replace("ch", "ч")
			.Replace("zh", "ж")
			.Replace("kh", "h")
			.Replace("ph", "f")
			.Replace("ts", "ц")
			.Replace("tz", "ц")
			.Replace("ck", "k");
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		string text2 = text;
		for (int i = 0; i < text2.Length; i++)
		{
			char c = text2[i];
			string text3;
			switch (c)
			{
			case 'c':
			case 'q':
				text3 = "k";
				break;
			case 'w':
				text3 = "v";
				break;
			case 'x':
				text3 = "ks";
				break;
			case ' ':
			case 'a':
			case 'e':
			case 'i':
			case 'j':
			case 'o':
			case 'u':
			case 'y':
				text3 = "";
				break;
			default:
				text3 = c.ToString();
				break;
			}
			text3 = text3;
			foreach (char c2 in text3)
			{
				if (stringBuilder.Length != 0)
				{
					if (stringBuilder[stringBuilder.Length - 1] == c2)
					{
						continue;
					}
				}
				stringBuilder.Append(c2);
			}
		}
		return stringBuilder.ToString();
	}

	private static IEnumerable<string> RawNames(string artist)
	{
		return from n in NameSplit().Split(artist ?? "")
			select n.Trim() into n
			where n.Length > 0
			select n;
	}

	public static int ArtistAgreement(string playing, string found)
	{
		if (Fold(playing).Length == 0 || Fold(found).Length == 0)
		{
			return 0;
		}
		List<string> source = RawNames(playing).Append(playing).ToList();
		List<string> source2 = RawNames(found).Append(found).ToList();
		HashSet<string> hashSet = (from n in source.Select(Latin)
			where n.Length > 0
			select n).ToHashSet();
		if (source2.Select(Latin).Any(hashSet.Contains))
		{
			return 2;
		}
		HashSet<string> hashSet2 = (from n in source.Select(Skeleton)
			where n.Length >= 2
			select n).ToHashSet();
		return source2.Select(Skeleton).Any(hashSet2.Contains) ? 1 : 0;
	}

	public static int TitleAgreement(string playing, string found)
	{
		if (Loose(playing).Length == 0 || Loose(found).Length == 0)
		{
			return 0;
		}
		string text = Strict(playing);
		if (text.Length > 0 && text == Strict(found))
		{
			return 3;
		}
		string text2 = Latin(Bare(playing));
		string text3 = Latin(Bare(found));
		if (text2.Length > 0 && text2 == text3)
		{
			return 2;
		}
		string text4 = Skeleton(Bare(playing));
		string text5 = Skeleton(Bare(found));
		if (text4.Length < 2 || !(text4 == text5))
		{
			return 0;
		}
		return 1;
	}

	public static NameAgreement Agree(string artist, string title, string album, CoverCandidate c)
	{
		int title2 = ((c.Title.Length > 0) ? TitleAgreement(title, c.Title) : 0);
		int artist2 = Math.Max(ArtistAgreement(artist, c.Artist), (c.AlbumArtist.Length > 0) ? ArtistAgreement(artist, c.AlbumArtist) : 0);
		string playing = ((Loose(album).Length > 0) ? album : title);
		int album2 = ((c.Album.Length > 0 && TitleAgreement(playing, c.Album) > 0) ? 1 : 0);
		return new NameAgreement(title2, artist2, album2);
	}

	public static List<CoverCandidate> Nominate(string artist, string title, string album, IEnumerable<CoverCandidate> found, bool plain = false)
	{
		if (Loose(title).Length == 0)
		{
			return new List<CoverCandidate>();
		}
		return (from x in found.Select((CoverCandidate c, int i) => (c: c, i: i, n: Agree(artist, title, album, c)))
			where x.n.Nominated && (!plain || x.n.Strong)
			orderby x.n.Artist > 0 descending, x.n.Album descending, x.n.Title descending, Compilation(x.c), x.i
			select x.c).ToList();
	}

	public static string Words(string artist, string title)
	{
		return (MainArtist(artist) + " " + Bare(title)).Trim();
	}

	public static float[] Fingerprint(ReadOnlySpan<byte> bgra, int width, int height)
	{
		double[] array = new double[768];
		int[] array2 = new int[256];
		if (width <= 0 || height <= 0 || bgra.Length < width * height * 4)
		{
			return new float[768];
		}
		for (int i = 0; i < height; i++)
		{
			int num = i * 16 / height;
			for (int j = 0; j < width; j++)
			{
				int num2 = num * 16 + j * 16 / width;
				int num3 = (i * width + j) * 4;
				array[num2 * 3] += (int)bgra[num3 + 2];
				array[num2 * 3 + 1] += (int)bgra[num3 + 1];
				array[num2 * 3 + 2] += (int)bgra[num3];
				array2[num2]++;
			}
		}
		float[] array3 = new float[768];
		for (int k = 0; k < 256; k++)
		{
			for (int l = 0; l < 3; l++)
			{
				array3[k * 3 + l] = ((array2[k] == 0) ? 0f : ((float)(array[k * 3 + l] / (double)array2[k] / 255.0)));
			}
		}
		return array3;
	}

	public static double Difference(float[] a, float[] b)
	{
		if (a.Length != b.Length || a.Length == 0)
		{
			return 1.0;
		}
		double num = 0.0;
		for (int i = 0; i < a.Length; i++)
		{
			num += (double)Math.Abs(a[i] - b[i]);
		}
		return num / (double)a.Length;
	}

	public static bool LooksAlike(float[] a, float[] b, double limit = 0.06)
	{
		return Difference(a, b) <= limit;
	}

	public static double Limit(NameAgreement names)
	{
		if (!names.Strong)
		{
			return 0.02;
		}
		return 0.06;
	}

	public static double Flatness(float[] print)
	{
		if (print.Length == 0 || print.Length % 3 != 0)
		{
			return 0.0;
		}
		double[] array = new double[3];
		for (int i = 0; i < print.Length; i++)
		{
			array[i % 3] += print[i];
		}
		for (int j = 0; j < 3; j++)
		{
			array[j] /= print.Length / 3;
		}
		float[] array2 = new float[print.Length];
		for (int k = 0; k < array2.Length; k++)
		{
			array2[k] = (float)array[k % 3];
		}
		return Difference(print, array2);
	}

	public static bool Plain(float[] print)
	{
		return Flatness(print) <= 0.18;
	}

 static readonly Regex __r_DashTail = new Regex("\\s+[-–—]\\s+.*$");
 static Regex DashTail() => __r_DashTail;

 static readonly Regex __r_Brackets = new Regex("[\\(\\[\\{][^\\)\\]\\}]*[\\)\\]\\}]");
 static Regex Brackets() => __r_Brackets;

 static readonly Regex __r_FeatBrackets = new Regex("\\s*[\\(\\[][^\\)\\]]*\\b(feat\\.?|ft\\.|featuring|with)\\s[^\\)\\]]*[\\)\\]]", RegexOptions.IgnoreCase);
 static Regex FeatBrackets() => __r_FeatBrackets;
 static readonly Regex __r_Featuring = new Regex("\\s+(feat\\.?|ft\\.|featuring)\\s+.*$", RegexOptions.IgnoreCase);
 static Regex Featuring() => __r_Featuring;
 static readonly Regex __r_NameSplit = new Regex("\\s*(?:,|&|;|/|\\+|\\s(?:and|x|×|feat\\.?|ft\\.?|featuring|with|vs\\.?)\\s)\\s*", RegexOptions.IgnoreCase);
 static Regex NameSplit() => __r_NameSplit;
 static readonly Regex __r_Spaces = new Regex("\\s+");
 static Regex Spaces() => __r_Spaces;
}
