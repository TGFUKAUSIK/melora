using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Melora.Keys;

public sealed record KeyRecipe(IReadOnlyList<Tone> Tones, IReadOnlyList<Burst> Bursts, double Length, double Gain)
{
	public const int Rate = 48000;

	public static readonly double[] Pitches = new double[5] { 0.95, 0.975, 1.0, 1.025, 1.05 };

	public KeyRecipe Scaled(double pitch, double decay = 1.0, double gain = 1.0)
	{
		return this with
		{
			Tones = Tones.Select((Tone t) => t with
			{
				Freq = t.Freq * pitch,
				Decay = t.Decay * decay
			}).ToList(),
			Length = Length * decay,
			Gain = Gain * gain
		};
	}

	public static KeyRecipe Press(KeyProfile p)
	{
		if (p == KeyProfile.Thocky)
		{
			return new KeyRecipe(new global::_003C_003Ez__ReadOnlyArray<Tone>(new Tone[4]
			{
				new Tone(150.0, 0.02, 1.0),
				new Tone(330.0, 0.013, 0.55),
				new Tone(780.0, 0.007, 0.3),
				new Tone(2100.0, 0.003, 0.15)
			}), new _003C_003Ez__ReadOnlySingleElementList<Burst>(new Burst(0.6, 0.0015, 3000.0)), 0.09, 0.55);
		}
		global::_003C_003Ez__ReadOnlyArray<Tone> tones = new global::_003C_003Ez__ReadOnlyArray<Tone>(new Tone[4]
		{
			new Tone(3800.0, 0.003, 0.5),
			new Tone(620.0, 0.008, 0.35),
			new Tone(1900.0, 0.004, 0.25),
			new Tone(4600.0, 0.0025, 0.4, 0.009)
		});
		Burst[] array = new Burst[2];
		double? high = 2500.0;
		array[0] = new Burst(0.8, 0.0007, null, high);
		high = 3000.0;
		array[1] = new Burst(0.55, 0.0006, null, high, 0.009);
		return new KeyRecipe(tones, new global::_003C_003Ez__ReadOnlyArray<Burst>(array), 0.06, 0.5);
	}

	public static KeyRecipe Release(KeyProfile p)
	{
		if (p == KeyProfile.Thocky)
		{
			return new KeyRecipe(new global::_003C_003Ez__ReadOnlyArray<Tone>(new Tone[2]
			{
				new Tone(420.0, 0.006, 0.4),
				new Tone(1300.0, 0.004, 0.3)
			}), new _003C_003Ez__ReadOnlySingleElementList<Burst>(new Burst(0.35, 0.0009, 4500.0)), 0.04, 0.22);
		}
		_003C_003Ez__ReadOnlySingleElementList<Tone> tones = new _003C_003Ez__ReadOnlySingleElementList<Tone>(new Tone(4200.0, 0.002, 0.3));
		double? high = 3000.0;
		return new KeyRecipe(tones, new _003C_003Ez__ReadOnlySingleElementList<Burst>(new Burst(0.45, 0.0006, null, high)), 0.03, 0.3);
	}

	public static KeyRecipe For(KeyProfile p, KeyKind kind, bool press)
	{
		KeyRecipe keyRecipe = (press ? Press(p) : Release(p));
		switch (kind)
		{
		case KeyKind.Wide:
			return keyRecipe.Scaled(0.88, 1.15, 1.1);
		case KeyKind.Space:
		{
			KeyRecipe keyRecipe2 = keyRecipe.Scaled(0.75, 1.4, 1.15);
			if (press)
			{
				List<Burst> more = new List<Burst>(keyRecipe2.Bursts) { new Burst(0.25, 0.0012, 3000.0, 800.0, 0.006) };
				return keyRecipe2 with { Bursts = more };			}
			return keyRecipe2;
		}
		default:
			return keyRecipe;
		}
	}

	public float[] Render(double pitch, uint seed)
	{
		int num = (int)(Length * 48000.0);
		if (num <= 0)
		{
			return Array.Empty<float>();
		}
		double[] array = new double[num];
		foreach (Tone tone in Tones)
		{
			int num2 = (int)(tone.At * 48000.0);
			double num3 = Math.PI * 2.0 * tone.Freq * pitch / 48000.0;
			for (int i = num2; i < num; i++)
			{
				double num4 = (double)(i - num2) / 48000.0;
				array[i] += tone.Amp * Math.Sin(num3 * (double)(i - num2)) * Math.Exp((0.0 - num4) / tone.Decay);
			}
		}
		uint num5 = seed;
		foreach (Burst burst in Bursts)
		{
			int num6 = (int)(burst.At * 48000.0);
			double? low = burst.Low;
			double? obj;
			if (low.HasValue)
			{
				double valueOrDefault = low.GetValueOrDefault();
				obj = 1.0 - Math.Exp(Math.PI * -2.0 * valueOrDefault / 48000.0);
			}
			else
			{
				obj = null;
			}
			double? num7 = obj;
			low = burst.High;
			double? obj2;
			if (low.HasValue)
			{
				double valueOrDefault2 = low.GetValueOrDefault();
				obj2 = 1.0 - Math.Exp(Math.PI * -2.0 * valueOrDefault2 / 48000.0);
			}
			else
			{
				obj2 = null;
			}
			double? num8 = obj2;
			double num9 = 0.0;
			double num10 = 0.0;
			for (int j = num6; j < num; j++)
			{
				double num11 = (double)(j - num6) / 48000.0;
				if (num11 > burst.Tau * 10.0)
				{
					break;
				}
				num5 = num5 * 1664525 + 1013904223;
				double num12 = (double)(num5 >> 9) / 8388608.0 * 2.0 - 1.0;
				if (num7.HasValue)
				{
					double valueOrDefault3 = num7.GetValueOrDefault();
					num9 += valueOrDefault3 * (num12 - num9);
					num12 = num9;
				}
				if (num8.HasValue)
				{
					double valueOrDefault4 = num8.GetValueOrDefault();
					num10 += valueOrDefault4 * (num12 - num10);
					num12 -= num10;
				}
				array[j] += burst.Amp * num12 * Math.Exp((0.0 - num11) / burst.Tau);
			}
		}
		double val = ((IEnumerable<double>)array).Max((Func<double, double>)Math.Abs);
		double num13 = Gain / Math.Max(val, 1E-06);
		float[] array2 = new float[num];
		for (int k = 0; k < num; k++)
		{
			array2[k] = (float)(array[k] * num13 * Math.Min(1.0, (double)k / 12.0));
		}
		return array2;
	}

	[CompilerGenerated]
	private KeyRecipe(KeyRecipe original)
	{
		Tones = original.Tones;
		Bursts = original.Bursts;
		Length = original.Length;
		Gain = original.Gain;
	}
}

public sealed record Tone(double Freq, double Decay, double Amp, double At = 0.0);

public sealed record Burst(double Amp, double Tau, double? Low = null, double? High = null, double At = 0.0);
