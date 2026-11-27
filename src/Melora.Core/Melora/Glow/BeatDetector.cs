using System;
using Melora.Live;

namespace Melora.Glow;

public sealed class BeatDetector
{
	private readonly float coefficient;

	private readonly float midCoefficient;

	private float low1;

	private float low2;

	private float average;

	private float mid1;

	private float mid2;

	private double lastBeat = double.NegativeInfinity;

	private float loudestBass;

	private float loudestMid;

	private float loudestTop;

	private int beatCount;

	private float beatStrength;

	private LiveLevels levels;

	private int slices;

	private int beats;

	private float loudest;

	private float peak;

	private double lastNote = double.NaN;

	private double silentFor;

	public double SampleRate { get; }

	public float Coefficient => coefficient;

	public float Average => average;

	public LiveLevels Levels => levels;

	public bool Deaf => silentFor >= 10.0;

	public BeatDetector(double sampleRate)
	{
		SampleRate = ((sampleRate > 0.0) ? sampleRate : 48000.0);
		coefficient = (float)(1.0 - Math.Exp(Math.PI * -240.0 / SampleRate));
		midCoefficient = (float)(1.0 - Math.Exp(Math.PI * -4000.0 / SampleRate));
	}

	public double? Process(ReadOnlySpan<float> interleaved, int channels, double now)
	{
		channels = Math.Max(channels, 1);
		int num = interleaved.Length / channels;
		if (num <= 0)
		{
			return null;
		}
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		for (int i = 0; i < num; i++)
		{
			float num5 = interleaved[i * channels];
			if (channels > 1)
			{
				num5 = (num5 + interleaved[i * channels + 1]) * 0.5f;
			}
			peak = Math.Max(peak, Math.Abs(num5));
			low1 += coefficient * (num5 - low1);
			low2 += coefficient * (low1 - low2);
			num2 += low2 * low2;
			mid1 += midCoefficient * (num5 - mid1);
			mid2 += midCoefficient * (mid1 - mid2);
			float num6 = mid2 - low2;
			float num7 = num5 - mid2;
			num3 += num6 * num6;
			num4 += num7 * num7;
		}
		num2 /= (float)num;
		slices++;
		loudest = Math.Max(loudest, num2);
		MeasureLevels(num2, num3 / (float)num, num4 / (float)num, num);
		average = ((average == 0f) ? num2 : (average * 0.985f + num2 * 0.015f));
		if (!(num2 > average * 1.45f) || !(num2 > 2E-06f) || !(now - lastBeat > 0.2))
		{
			return null;
		}
		lastBeat = now;
		beats++;
		double num8 = Math.Min(1.0, 0.4 + ((double)(num2 / Math.Max(average, 1E-09f)) - 1.45) / 3.0);
		beatCount++;
		beatStrength = (float)num8;
		levels = levels with
		{
			Beats = beatCount,
			BeatStrength = beatStrength
		};
		return num8;
	}

	private void MeasureLevels(float bass, float mid, float treble, int frames)
	{
		float sink = (float)Math.Pow(0.9975, (double)frames / (SampleRate * 512.0 / 48000.0));
		float bass2 = Level(bass, ref loudestBass);
		float mid2 = Level(mid, ref loudestMid);
		float treble2 = Level(treble, ref loudestTop);
		levels = new LiveLevels(bass2, mid2, treble2, beatCount, beatStrength);
		float Level(float meanSquare, ref float most)
		{
			float num = MathF.Sqrt(meanSquare);
			most = Math.Max(most * sink, num);
			return Math.Min(1.4f, num / Math.Max(most, 0.0002f));
		}
	}

	public (string Line, bool? DeafChanged)? Note(double now)
	{
		if (double.IsNaN(lastNote))
		{
			lastNote = now;
			return null;
		}
		if (now - lastNote < 5.0)
		{
			return null;
		}
		string item = $"{slices} slices of sound, peak {peak:F3}, loudest bass {loudest:G2}, {beats} beats{((loudest == 0f) ? " — all silence" : "")}";
		bool flag = silentFor >= 10.0;
		silentFor = ((loudest == 0f) ? (silentFor + (now - lastNote)) : 0.0);
		bool flag2 = silentFor >= 10.0;
		slices = 0;
		loudest = 0f;
		beats = 0;
		lastNote = now;
		peak = 0f;
		return (item, (flag2 != flag) ? new bool?(flag2) : ((bool?)null));
	}

	public void Reset()
	{
		low1 = (low2 = (average = (mid1 = (mid2 = 0f))));
		loudestBass = (loudestMid = (loudestTop = 0f));
		beatCount = 0;
		beatStrength = 0f;
		levels = default(LiveLevels);
		lastNote = double.NaN;
		silentFor = 0.0;
		slices = 0;
		loudest = 0f;
		beats = 0;
		peak = 0f;
	}
}
