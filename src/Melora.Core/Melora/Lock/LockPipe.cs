using System;
using System.Text;

namespace Melora.Lock;

public static class LockPipe
{
	public const string Prefix = "Melora.Lock.";

	public const int CoverSide = 192;

	public static readonly string[] Commands = new string[3] { "playpause", "next", "previous" };

	public static string PipeName(string userSid)
	{
		return "Melora.Lock." + userSid;
	}

	public static string Clean(string? s)
	{
		if (!string.IsNullOrEmpty(s))
		{
			return s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')
				.Trim();
		}
		return "";
	}

	public static string Song(bool playing, string? title, string? artist)
	{
		return $"S\t{playing}\t{Clean(title)}\t{Clean(artist)}";
	}

	public static string Cover(int width, int height, byte[]? bgra)
	{
		if (bgra != null && width > 0 && height > 0 && bgra.Length == width * height * 4)
		{
			return $"C\t{width}\t{height}\t{Convert.ToBase64String(bgra)}";
		}
		return "C\t0\t0\t";
	}

	public static string? Command(string? line)
	{
		if (line == null || !line.StartsWith("K\t", StringComparison.Ordinal))
		{
			return null;
		}
		string text = line.Substring(2).Trim();
		if (!((ReadOnlySpan<string>)Commands).Contains(text))
		{
			return null;
		}
		return text;
	}

	public static (bool Playing, string Title, string Artist)? ParseSong(string line)
	{
		string[] array = line.Split('\t');
		if (array.Length != 4 || array[0] != "S")
		{
			return null;
		}
		return (array[1] == "1", array[2], array[3]);
	}

	public static byte[] Square(byte[] bgra, int width, int height, int side = 192)
	{
		byte[] array = new byte[side * side * 4];
		double num = Math.Max((double)side / (double)width, (double)side / (double)height);
		double num2 = ((double)width * num - (double)side) / 2.0;
		double num3 = ((double)height * num - (double)side) / 2.0;
		for (int i = 0; i < side; i++)
		{
			for (int j = 0; j < side; j++)
			{
				int num4 = Math.Clamp((int)(((double)j + num2) / num), 0, width - 1);
				int num5 = Math.Clamp((int)(((double)i + num3) / num), 0, height - 1);
				Buffer.BlockCopy(bgra, (num5 * width + num4) * 4, array, (i * side + j) * 4, 4);
			}
		}
		return array;
	}

	public static byte[] Utf8Line(string line)
	{
		return Encoding.UTF8.GetBytes(line + "\n");
	}
}
