using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Melora.Animation;

namespace Melora.Desktop;

public static class AuraLyricsMotion
{
	public readonly record struct LookPart(int Station, int Next, double From, double To)
	{
		public bool Fade => Next != Station;

		public bool Shows(double distance)
		{
			double num = Math.Clamp(distance, -1.0, 3.0);
			if (num >= From)
			{
				return num < To;
			}
			return false;
		}

		public double Weight(double distance)
		{
			if (!Fade)
			{
				return 0.0;
			}
			return Math.Clamp(Math.Clamp(distance, -1.0, 3.0) - (double)Station, 0.0, 1.0);
		}
	}

	public enum Kind
	{
		None,
		Snap,
		Glide,
		Dip
	}

	public const int Above = 5;

	public const int Below = 8;

	public const int GlideRows = 4;

	public const int Sung = -1;

	public const int Farthest = 3;

	public const double RestBand = 0.002;

	public static readonly TimeSpan InDelay = TimeSpan.FromSeconds(0.12);

	public static readonly TimeSpan InFade = TimeSpan.FromSeconds(0.5);

	public static readonly TimeSpan OutFade = TimeSpan.FromSeconds(0.24);

	public static readonly TimeSpan CoverAfterOut = TimeSpan.FromSeconds(0.1);

	public const double Slide = 60.0;

	public const double SettleRise = 24.0;

	public static readonly TimeSpan SettleDelay = TimeSpan.FromSeconds(0.15);

	public static readonly TimeSpan JumpDip = TimeSpan.FromSeconds(0.36);

	public static readonly TimeSpan Replace = TimeSpan.FromSeconds(0.3);

	public static (int First, int Last) Window(int current, int count)
	{
		if (count <= 0)
		{
			return (First: 0, Last: -1);
		}
		int num = Math.Max(current, 0);
		return (First: Math.Max(0, num - 5), Last: Math.Min(count - 1, num + 8));
	}

	public static int Station(int distance)
	{
		return Math.Clamp(distance, -1, 3);
	}

	public static double StationScale(int station)
	{
		if (station != 0)
		{
			return AuraLyricsLook.Scale(1);
		}
		return 1.0;
	}

	public static double StationBlur(int station)
	{
		return AuraLyricsLook.Blur(Math.Max(station, 0));
	}

	public static double Visibility(int station, double distance)
	{
		return Math.Clamp(2.0 - 2.0 * Math.Abs(Math.Clamp(distance, -1.0, 3.0) - (double)station), 0.0, 1.0);
	}

	public static List<LookPart> LookParts(IEnumerable<int> stations)
	{
		List<int> list = stations.Distinct().Order().ToList();
		List<LookPart> list2 = new List<LookPart>();
		double num = double.NegativeInfinity;
		for (int i = 0; i < list.Count; i++)
		{
			int num2 = list[i];
			if (i == list.Count - 1)
			{
				list2.Add(new LookPart(num2, num2, num, double.PositiveInfinity));
				break;
			}
			int num3 = list[i + 1];
			if (num3 == num2 + 1)
			{
				list2.Add(new LookPart(num2, num2, num, (double)num2 + 0.002));
				list2.Add(new LookPart(num2, num3, (double)num2 + 0.002, (double)num3 - 0.002));
				num = (double)num3 - 0.002;
			}
			else
			{
				double num4 = (double)(num2 + num3) / 2.0;
				list2.Add(new LookPart(num2, num2, num, num4));
				num = num4;
			}
		}
		return list2;
	}

	public static double Share(IEnumerable<int> stations, int station, double distance)
	{
		foreach (LookPart item in LookParts(stations))
		{
			if (item.Shows(distance))
			{
				double num = item.Weight(distance);
				return (item.Station != station) ? ((item.Next == station) ? num : 0.0) : (item.Fade ? (1.0 - num) : 1.0);
			}
		}
		return 0.0;
	}

	public static string ShowsExpression(LookPart part, string d)
	{
		string text = $"Clamp({d}, {-1}, {3})";
		List<string> list = new List<string>();
		if (!double.IsNegativeInfinity(part.From))
		{
			list.Add(text + " >= " + F(part.From));
		}
		if (!double.IsPositiveInfinity(part.To))
		{
			list.Add(text + " < " + F(part.To));
		}
		if (list.Count != 0)
		{
			return "((" + string.Join(" && ", list) + ") ? 1 : 0)";
		}
		return "1";
	}

	public static string WeightExpression(LookPart part, string d)
	{
		return $"Clamp(Clamp({d}, {-1}, {3}) - {F(part.Station)}, 0, 1)";
	}

	public static double FadeScale(int station)
	{
		if (station != 0 && station + 1 != 0)
		{
			return AuraLyricsLook.Scale(1);
		}
		return 1.0;
	}

	public static double RowScale(double distance)
	{
		return 1.0 - (1.0 - AuraLyricsLook.Scale(1)) * Math.Clamp(Math.Abs(distance), 0.0, 1.0);
	}

	public static double RowOpacity(double distance)
	{
		return 1.0 - (1.0 - AuraLyricsLook.Opacity(1)) * Math.Clamp(distance, 0.0, 1.0) - (1.0 - AuraLyricsLook.Opacity(-1)) * Math.Clamp(0.0 - distance, 0.0, 1.0);
	}

	public static (int Lo, int Hi) Span(double at, int from, int to)
	{
		int num = (int)Math.Floor(Math.Min(at, to) + 0.001);
		int item = (int)Math.Ceiling(Math.Max(at, to) - 0.001);
		if (to < 0 || Pre(from) != Pre(to))
		{
			num = Math.Min(num, -1);
		}
		return (Lo: num, Hi: item);
	}

	public static (int First, int Last) Stations(int row, int lo, int hi)
	{
		return (First: Station(row - hi), Last: Station(row - lo));
	}

	public static string ScaleExpression(string d)
	{
		return $"(1 - {F(1.0 - AuraLyricsLook.Scale(1))} * Clamp(Abs({d}), 0, 1))";
	}

	public static string OpacityExpression(string d)
	{
		return $"(1 - {F(1.0 - AuraLyricsLook.Opacity(1))} * Clamp({d}, 0, 1) - {F(1.0 - AuraLyricsLook.Opacity(-1))} * Clamp(-({d}), 0, 1))";
	}

	public static string VisibilityExpression(int station, string d)
	{
		return $"Clamp(2 - 2 * Abs(Clamp({d}, {-1}, {3}) - {F(station)}), 0, 1)";
	}

	public static string DistanceExpression(string i, string offset, string pre, AuraLyricsGrid grid)
	{
		return $"({i} + ({offset} - {F(grid.Anchor)}) / {F(grid.Row)} + {pre})";
	}

	public static double Pre(int current)
	{
		return (current < 0) ? 1 : 0;
	}

	public static string GlideKey(double a, double b)
	{
		return $"this.StartingValue * {F(a)} + Vector3(0, H.Target * {F(1.0 - a)} + H.V0 * {F(b)}, 0)";
	}

	public static string F(double x)
	{
		return x.ToString("0.##########", CultureInfo.InvariantCulture);
	}

	public static Kind Move(int from, int to, bool fresh, bool animated)
	{
		if (fresh)
		{
			return Kind.Snap;
		}
		if (from == to)
		{
			return Kind.None;
		}
		if (Math.Abs(to - from) <= 4)
		{
			return Kind.Glide;
		}
		if (!animated)
		{
			return Kind.Snap;
		}
		return Kind.Dip;
	}

	public static Kind Then(Kind playing, double t, Kind next)
	{
		bool flag = playing == Kind.Dip;
		if (flag)
		{
			bool flag2 = (uint)(next - 1) <= 1u;
			flag = flag2;
		}
		if (!flag || !(t < JumpDip.TotalSeconds / 2.0))
		{
			return next;
		}
		return Kind.Dip;
	}

	public static double Progress(Spring spring, double t)
	{
		if (t <= 0.0)
		{
			return 0.0;
		}
		if (t >= Duration(spring))
		{
			return 1.0;
		}
		return 1.0 + spring.At(t, -1.0, 0.0).Offset;
	}

	public static double Duration(Spring spring)
	{
		return Math.Min(spring.SettleTime(1.0, 0.0), 3.0);
	}

	public static double[] Curve(Spring spring, int n)
	{
		double num = Duration(spring);
		double[] array = new double[n + 1];
		for (int i = 0; i <= n; i++)
		{
			array[i] = ((i == n) ? 1.0 : ((i == 0) ? 0.0 : (1.0 + spring.At(num * (double)i / (double)n, -1.0, 0.0).Offset)));
		}
		return array;
	}

	public static int KeyFrames(double seconds)
	{
		return Math.Max(60, (int)Math.Ceiling(seconds * 240.0));
	}

	public static (double Seconds, double[] Times, double[] A, double[] B) Handoff(Spring spring, double y0, double v0, double lead = 0.0)
	{
		double num = Math.Min(3.0, Math.Max(Duration(spring), spring.SettleTime((Math.Abs(y0) > 1E-09) ? y0 : 1.0, v0)));
		var (item, item2, item3) = HandoffCurve(spring, num, lead);
		return (Seconds: num, Times: item, A: item2, B: item3);
	}

	public static (double[] Times, double[] A, double[] B) HandoffCurve(Spring spring, double seconds, double lead = 0.0)
	{
		List<double> list = new List<double> { 0.0 };
		double num = spring.DampingFraction * spring.Omega / 2.0;
		while (list[list.Count - 1] < seconds - 1E-09)
		{
			list.Add(Math.Min(seconds, list[list.Count - 1] + Math.Min(0.05, Math.Exp(num * list[list.Count - 1]) / 240.0)));
		}
		int num2 = list.Count - 1;
		double[] array = new double[num2 + 1];
		double[] array2 = new double[num2 + 1];
		for (int i = 0; i <= num2; i++)
		{
			array[i] = ((i == num2) ? 0.0 : spring.At(list[i] + lead, 1.0, 0.0).Offset);
			array2[i] = ((i == num2) ? 0.0 : spring.At(list[i] + lead, 0.0, 1.0).Offset);
		}
		return (Times: list.ToArray(), A: array, B: array2);
	}

	public static double HandoffSeconds(Spring spring)
	{
		return Math.Min(3.0, 1.6 * Duration(spring));
	}
}
