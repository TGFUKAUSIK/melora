using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Melora.Island;

public static class AlarmSounds
{
	public const string Default = "Alarm01";

	public const string Alarm = "Alarm";

	public const string Ring = "Ring";

	public const double MinVolume = 0.05;

	public static IReadOnlyList<string> Candidates { get; }

	public static IReadOnlyList<string> Available(Func<string, bool> exists)
	{
		List<string> list = new List<string>();
		list.AddRange(Candidates.Where(exists));
		return new _003C_003Ez__ReadOnlyList<string>(list);
	}

	public static string Pick(string? sound, IReadOnlyList<string> available)
	{
		if (sound == null || !available.Contains<string>(sound))
		{
			if (available.Count != 0 && !available.Contains("Alarm01"))
			{
				return available[0];
			}
			return "Alarm01";
		}
		return sound;
	}

	public static string Name(string family, int number)
	{
		return $"{family}{number:00}";
	}

	public static (string Family, int Number)? Parse(string? name)
	{
		if (name == null)
		{
			return null;
		}
		string[] array = new string[2] { "Alarm", "Ring" };
		foreach (string text in array)
		{
			if (name.StartsWith(text, StringComparison.Ordinal) && name.Length == text.Length + 2 && int.TryParse(name.AsSpan(text.Length), out var result) && result >= 1 && result <= 10)
			{
				return (text, result);
			}
		}
		return null;
	}

	public static string? Switch(string current, string family, IReadOnlyList<string> available)
	{
		int number = Parse(current)?.Number ?? 1;
		string text = Name(family, number);
		if (available.Contains(text))
		{
			return text;
		}
		return available.FirstOrDefault((string s) => Parse(s)?.Family == family);
	}

	public static double VolumeAt(double fraction)
	{
		return Math.Clamp(fraction, 0.05, 1.0);
	}

	public static TimeSpan? WavLength(Stream s)
	{
		try
		{
			using BinaryReader binaryReader = new BinaryReader(s, Encoding.ASCII, leaveOpen: true);
			if (new string(binaryReader.ReadChars(4)) != "RIFF")
			{
				return null;
			}
			binaryReader.ReadUInt32();
			if (new string(binaryReader.ReadChars(4)) != "WAVE")
			{
				return null;
			}
			uint num = 0u;
			while (s.Position + 8 <= s.Length)
			{
				string text = new string(binaryReader.ReadChars(4));
				uint num2 = binaryReader.ReadUInt32();
				if (text == "fmt " && num2 >= 16)
				{
					binaryReader.ReadUInt16();
					binaryReader.ReadUInt16();
					binaryReader.ReadUInt32();
					num = binaryReader.ReadUInt32();
					s.Position += num2 - 12;
				}
				else
				{
					if (text == "data")
					{
						return (num == 0) ? ((TimeSpan?)null) : new TimeSpan?(TimeSpan.FromSeconds((double)num2 / (double)num));
					}
					s.Position += num2;
				}
				if ((num2 & 1) == 1)
				{
					s.Position++;
				}
			}
		}
		catch (EndOfStreamException)
		{
		}
		return null;
	}

	static AlarmSounds()
	{
		List<string> list = new List<string>();
		list.AddRange(from n in Enumerable.Range(1, 10)
			select Name("Alarm", n));
		list.AddRange(from n in Enumerable.Range(1, 10)
			select Name("Ring", n));
		Candidates = new _003C_003Ez__ReadOnlyList<string>(list);
	}
}
