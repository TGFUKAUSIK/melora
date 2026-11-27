using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Melora.Lock;

public sealed record SoundRecipe(Tone[] Tones, Burst[] Bursts, double Length, double Gain)
{


	public float[] Render(double pitch = 1.0, uint seed = 7u, double rate = 48000.0)
	{
		int num = (int)(Length * rate);
		if (num <= 0)
		{
			return Array.Empty<float>();
		}
		double[] array = new double[num];
		Tone[] tones = Tones;
		for (int i = 0; i < tones.Length; i++)
		{
			Tone tone = tones[i];
			int num2 = (int)(tone.At * rate);
			double num3 = Math.PI * 2.0 * tone.Freq * pitch / rate;
			for (int j = num2; j < num; j++)
			{
				double num4 = (double)(j - num2) / rate;
				array[j] += tone.Amp * Math.Sin(num3 * (double)(j - num2)) * Math.Exp((0.0 - num4) / tone.Decay);
			}
		}
		uint num5 = seed;
		Burst[] bursts = Bursts;
		for (int i = 0; i < bursts.Length; i++)
		{
			Burst burst = bursts[i];
			int num6 = (int)(burst.At * rate);
			double? low = burst.Low;
			double? obj;
			if (low.HasValue)
			{
				double valueOrDefault = low.GetValueOrDefault();
				obj = 1.0 - Math.Exp(Math.PI * -2.0 * valueOrDefault / rate);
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
				obj2 = 1.0 - Math.Exp(Math.PI * -2.0 * valueOrDefault2 / rate);
			}
			else
			{
				obj2 = null;
			}
			double? num8 = obj2;
			double num9 = 0.0;
			double num10 = 0.0;
			for (int k = num6; k < num; k++)
			{
				double num11 = (double)(k - num6) / rate;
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
				array[k] += burst.Amp * num12 * Math.Exp((0.0 - num11) / burst.Tau);
			}
		}
		double val = ((IEnumerable<double>)array).Max((Func<double, double>)Math.Abs);
		double num13 = Gain / Math.Max(val, 1E-06);
		float[] array2 = new float[num];
		for (int l = 0; l < num; l++)
		{
			double num14 = Math.Min(1.0, (double)l / 12.0);
			array2[l] = (float)(array[l] * num13 * num14);
		}
		return array2;
	}

	public static byte[] Wav(float[] samples, int rate = 48000)
	{
		int num = samples.Length;
		using MemoryStream memoryStream = new MemoryStream(44 + num * 2);
		using BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		binaryWriter.Write("RIFF"u8);
		binaryWriter.Write(36 + num * 2);
		binaryWriter.Write("WAVEfmt "u8);
		binaryWriter.Write(16);
		binaryWriter.Write((short)1);
		binaryWriter.Write((short)1);
		binaryWriter.Write(rate);
		binaryWriter.Write(rate * 2);
		binaryWriter.Write((short)2);
		binaryWriter.Write((short)16);
		binaryWriter.Write("data"u8);
		binaryWriter.Write(num * 2);
		foreach (float val in samples)
		{
			binaryWriter.Write((short)(Math.Max(-1f, Math.Min(1f, val)) * 32767f));
		}
		binaryWriter.Flush();
		return memoryStream.ToArray();
	}
}

public readonly record struct Burst(double At, double Amp, double Tau, double? Low = null, double? High = null);

public readonly record struct Tone(double At, double Freq, double Decay, double Amp);
