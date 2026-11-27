using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Keys;

public sealed class SpeedCounter
{
	public const double Pause = 2.0;

	public const int RecordSpan = 40;

	private readonly List<(double time, StrokeKind kind)> strokes = new List<(double, StrokeKind)>();

	public int Count => strokes.Count;

	public void Add(StrokeKind kind, double time)
	{
		if (strokes.Count > 0)
		{
			List<(double time, StrokeKind kind)> list = strokes;
			if (time - list[list.Count - 1].time > 2.0)
			{
				strokes.Clear();
			}
		}
		strokes.Add((time, kind));
		if (strokes.Count > 120)
		{
			strokes.RemoveRange(0, strokes.Count - 120);
		}
	}

	public void Reset()
	{
		strokes.Clear();
	}

	public int? Current()
	{
		if (strokes.Count == 0)
		{
			return null;
		}
		List<(double time, StrokeKind kind)> list = strokes;
		double last = list[list.Count - 1].time;
		List<(double, StrokeKind)> list2 = strokes.Where(((double time, StrokeKind kind) s) => last - s.time <= 8.0).ToList();
		if (list2.Count < 8 || last - list2[0].Item1 < 1.0)
		{
			return null;
		}
		return Wpm(list2);
	}

	public int? Sustained()
	{
		if (strokes.Count < 40)
		{
			return null;
		}
		List<(double, StrokeKind)> s = strokes.Skip(strokes.Count - 40).ToList();
		if (!LooksLikeTyping(s))
		{
			return null;
		}
		return Wpm(s);
	}

	private static int Wpm(List<(double time, StrokeKind kind)> s)
	{
		double num = s[s.Count - 1].time - s[0].time;
		if (num <= 0.5)
		{
			return 0;
		}
		int num2 = s.Skip(1).Sum(((double time, StrokeKind kind) x) => (x.kind != StrokeKind.Back) ? 1 : (-1));
		return Math.Min(250, Math.Max(0, (int)Math.Round((double)num2 / 5.0 / (num / 60.0), MidpointRounding.AwayFromZero)));
	}

	private static bool LooksLikeTyping(List<(double time, StrokeKind kind)> s)
	{
		int num = s.Count(((double time, StrokeKind kind) x) => x.kind == StrokeKind.Char);
		int num2 = s.Count(((double time, StrokeKind kind) x) => x.kind == StrokeKind.Space);
		int num3 = s.Count - num - num2;
		int num4 = 0;
		int num5 = 0;
		foreach (var item in s)
		{
			if (item.kind == StrokeKind.Space)
			{
				num4 = 0;
			}
			else if (item.kind == StrokeKind.Char)
			{
				num5 = Math.Max(num5, ++num4);
			}
		}
		int num6 = s.Zip(s.Skip(1)).Count((((double time, StrokeKind kind) First, (double time, StrokeKind kind) Second) p) => p.Second.time - p.First.time < 0.012);
		if (num2 >= 4 && num2 * 2 <= num && num5 <= 20 && num3 * 4 <= s.Count)
		{
			return num6 * 5 <= s.Count;
		}
		return false;
	}

	public static StrokeKind? KindOf(int vk)
	{
		switch (vk)
		{
		case 13:
		case 32:
			return StrokeKind.Space;
		case 8:
		case 46:
			return StrokeKind.Back;
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 53:
		case 54:
		case 55:
		case 56:
		case 57:
		case 65:
		case 66:
		case 67:
		case 68:
		case 69:
		case 70:
		case 71:
		case 72:
		case 73:
		case 74:
		case 75:
		case 76:
		case 77:
		case 78:
		case 79:
		case 80:
		case 81:
		case 82:
		case 83:
		case 84:
		case 85:
		case 86:
		case 87:
		case 88:
		case 89:
		case 90:
			return StrokeKind.Char;
		case 96:
		case 97:
		case 98:
		case 99:
		case 100:
		case 101:
		case 102:
		case 103:
		case 104:
		case 105:
		case 106:
		case 107:
		case 108:
		case 109:
		case 110:
		case 111:
			return StrokeKind.Char;
		case 186:
		case 187:
		case 188:
		case 189:
		case 190:
		case 191:
		case 192:
		case 219:
		case 220:
		case 221:
		case 222:
		case 223:
		case 226:
			return StrokeKind.Char;
		default:
			return null;
		}
	}
}
