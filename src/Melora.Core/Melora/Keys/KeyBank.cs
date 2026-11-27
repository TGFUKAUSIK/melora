using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Melora.Keys;

public sealed class KeyBank
{
	public Dictionary<(bool press, KeyKind kind), List<float[]>> Takes { get; } = new Dictionary<(bool, KeyKind), List<float[]>>();

	public static KeyBank Made(KeyProfile profile)
	{
		KeyBank keyBank = new KeyBank();
		bool[] array = new bool[2] { true, false };
		foreach (bool press in array)
		{
			KeyKind[] values = Enum.GetValues<KeyKind>();
			foreach (KeyKind keyKind in values)
			{
				KeyRecipe recipe = KeyRecipe.For(profile, keyKind, press);
				keyBank.Takes[(press, keyKind)] = KeyRecipe.Pitches.Select((double p, int num) => recipe.Render(p, (uint)(1 + num * 7919 + ((!press) ? 104729 : 0)))).ToList();
			}
		}
		return keyBank;
	}

	public static KeyBank Recorded(string folder)
	{
		KeyBank keyBank = new KeyBank();
		Dictionary<(bool, KeyKind), List<(float peak, float[] s)>> dictionary = new Dictionary<(bool, KeyKind), List<(float, float[])>>();
		foreach (string item in Directory.EnumerateFiles(folder, "*.caf"))
		{
			string[] array = Path.GetFileNameWithoutExtension(item).Split('-');
			if (array.Length != 3)
			{
				continue;
			}
			KeyKind? keyKind = KeyKinds.Named(array[0]);
			if (!keyKind.HasValue)
			{
				continue;
			}
			KeyKind valueOrDefault = keyKind.GetValueOrDefault();
			float[] array2;
			try
			{
				array2 = Caf.Read(File.ReadAllBytes(item), 48000);
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) ? 1 : 0) != 0)
			{
				continue;
			}
			if (array2 != null && array2.Length > 0)
			{
				(bool, KeyKind) key = (array[1] == "down", valueOrDefault);
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new List<(float peak, float[] s)>());
				}
				value.Add((peak: ((IEnumerable<float>)array2).Max((Func<float, float>)Math.Abs), s: array2));
			}
		}
		foreach (var (key2, source) in dictionary)
		{
			keyBank.Takes[key2] = (from x in source
				orderby x.peak descending
				select x.s).ToList();
		}
		return keyBank;
	}

	public (List<float[]> takes, float speed, float gain) For(KeyKind kind, bool press)
	{
		if (Takes.TryGetValue((press, kind), out List<float[]> value) && value.Count > 0)
		{
			return (takes: value, speed: 1f, gain: 1f);
		}
		if (!Takes.TryGetValue((press, KeyKind.Letter), out List<float[]> value2) || value2.Count == 0)
		{
			return (takes: new List<float[]>(), speed: 1f, gain: 1f);
		}
		if (kind != KeyKind.Space)
		{
			return (takes: value2, speed: 0.9f, gain: 1.1f);
		}
		return (takes: value2, speed: 0.82f, gain: 1.15f);
	}

	public static (int index, float gain) Pick(int count, double gap, int jitter)
	{
		double num = Math.Clamp((gap - 0.06) / 0.5, 0.0, 1.0);
		return (index: Math.Clamp((int)Math.Round((1.0 - num) * (double)(count - 1), MidpointRounding.AwayFromZero) + jitter, 0, count - 1), gain: (float)(0.7 + 0.3 * num));
	}
}
