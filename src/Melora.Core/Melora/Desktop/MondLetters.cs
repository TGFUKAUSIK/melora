using System;
using System.Collections.Generic;

namespace Melora.Desktop;

internal static class MondLetters
{
	public const double Stroke = 0.14;

	public const double Tracking = 0.75;

	private const double H = 0.07;

	private const double Top = 0.07;

	private const double Bottom = 0.9299999999999999;

	private static readonly (double X, double Y) Left = (X: -1.0, Y: 0.0);

	private static readonly (double X, double Y) Right = (X: 1.0, Y: 0.0);

	private static readonly (double X, double Y) Up = (X: 0.0, Y: -1.0);

	private static readonly (double X, double Y) Down = (X: 0.0, Y: 1.0);

	public static ClockFace Make()
	{
		return new ClockFace(0.14, 0.75, Letters());
	}

	private static FacePoint P(double x, double y)
	{
		return new FacePoint(x, y);
	}

	private static FaceStep L(FacePoint p)
	{
		return new FaceStep(p);
	}

	private static FaceStep L(double x, double y)
	{
		return new FaceStep(P(x, y));
	}

	private static FaceStep Arc(double x, double y, double r, bool clockwise)
	{
		return new FaceStep(P(x, y), r, clockwise);
	}

	private static FaceStroke S(FacePoint from, FaceCut? start, FaceCut? end, params FaceStep[] steps)
	{
		return new FaceStroke(from, steps, Closed: false, start, end);
	}

	private static (FacePoint At, FaceCut Cut) Knife(FacePoint tip, (double X, double Y) t, (double X, double Y) outer)
	{
		return (At: P(tip.X - 0.07 * (outer.X + t.X), tip.Y - 0.07 * (outer.Y + t.Y)), Cut: new FaceCut(outer.X + t.X, outer.Y + t.Y));
	}

	private static FacePoint Edge(FacePoint from, double y, double x, int side)
	{
		double num = x;
		for (int i = 0; i < 40; i++)
		{
			double num2 = num - from.X;
			double num3 = y - from.Y;
			num = x - (double)side * 0.07 * Math.Sqrt(num2 * num2 + num3 * num3) / Math.Abs(num3);
		}
		return P(num, y);
	}

	private static FacePoint On(FacePoint a, FacePoint b, double y)
	{
		return P(a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y), y);
	}

	private static (double Tip, double Side) V(double spread)
	{
		double num = Math.Atan(spread);
		return (Tip: 0.07 / Math.Sin(num), Side: 0.07 / Math.Cos(num));
	}

	private static FaceStroke Bar(double tipY, (double X, double Y) outer, double x0, double x1)
	{
		var (facePoint, value) = Knife(P(x0, tipY), Left, outer);
		var (p, value2) = Knife(P(x1, tipY), Right, outer);
		return S(facePoint, value, value2, L(p));
	}

	private static FaceStroke Stem(double x, (double X, double Y) outer)
	{
		var (facePoint, value) = Knife(P(x, 0.0), Up, outer);
		var (p, value2) = Knife(P(x, 1.0), Down, outer);
		return S(facePoint, value, value2, L(p));
	}

	private static IEnumerable<(char, double, FaceStroke[])> Letters()
	{
		FaceCut level = FaceCut.Level;
		double spread = 0.45;
		double num = 0.0;
		double num2 = 0.0;
		for (int i = 0; i < 12; i++)
		{
			(double Tip, double Side) tuple = V(spread);
			num = tuple.Tip;
			num2 = tuple.Side;
			spread = (0.475 - num2) / (1.0 - num);
		}
		FacePoint facePoint = P(0.475, num);
		FacePoint facePoint2 = P(num2, 1.0);
		FacePoint facePoint3 = P(0.95 - num2, 1.0);
		yield return ('A', 0.95, new FaceStroke[2]
		{
			S(facePoint2, level, level, L(facePoint), L(On(facePoint, facePoint3, 0.6))),
			S(On(facePoint, facePoint3, 0.77), level, level, L(facePoint3))
		});
		double num3 = 0.43;
		double x = 0.6499999999999999 - num3;
		var (facePoint4, value) = Knife(P(0.0, 0.0), Left, Up);
		var (p, value2) = Knife(P(0.0, 1.0), Left, Down);
		yield return ('D', 0.72, new FaceStroke[1] { S(facePoint4, value, value2, L(x, 0.07), Arc(x, 0.9299999999999999, num3, clockwise: true), L(p)) });
		yield return ('E', 0.6, new FaceStroke[3]
		{
			Bar(0.0, Up, 0.0, 0.6),
			Bar(0.43, Up, 0.0, 0.6),
			Bar(1.0, Down, 0.0, 0.6)
		});
		var (facePoint5, value3) = Knife(P(0.5332, 0.51), Right, Up);
		var (p2, value4) = Knife(P(0.0, 1.0), Down, Left);
		yield return ('F', 0.62, new FaceStroke[2]
		{
			Bar(0.0, Up, 0.0, 0.62),
			S(facePoint5, value3, value4, L(0.07, 0.58), L(p2))
		});
		var (p3, value5) = Knife(P(0.52, 0.43), Right, Up);
		yield return ('H', 0.78, new FaceStroke[3]
		{
			Stem(0.0, Left),
			Stem(0.78, Right),
			S(P(0.07, 0.5), null, value5, L(p3))
		});
		yield return ('I', 0.14, new FaceStroke[1] { Stem(0.0, Left) });
		double num4 = 0.8300000000000001;
		double num5 = 0.07;
		for (int j = 0; j < 40; j++)
		{
			double num6 = ((num5 + num4) / 2.0 - num5) / 0.72;
			num5 = 0.07 * Math.Sqrt(1.0 + num6 * num6);
		}
		var (p4, value6) = Knife(P(0.9, 1.0), Down, Right);
		yield return ('M', 0.9, new FaceStroke[1] { S(P(num5, 0.0), level, value6, L((num5 + num4) / 2.0, 0.72), L(num4, 0.0), L(p4)) });
		double x2 = 0.6799999999999999;
		var (p5, value7) = Knife(P(0.75, 0.0), Up, Right);
		yield return ('N', 0.75, new FaceStroke[1] { S(Edge(P(x2, 1.0), 0.0, 0.0, -1), level, value7, L(x2, 1.0), L(p5)) });
		double r = 0.43;
		yield return ('O', 1.0, new FaceStroke[1]
		{
			new FaceStroke(P(0.5, 0.07), new global::_003C_003Ez__ReadOnlyArray<FaceStep>(new FaceStep[2]
			{
				Arc(0.5, 0.9299999999999999, r, clockwise: true),
				Arc(0.5, 0.07, r, clockwise: true)
			}), Closed: true)
		});
		double num7 = 0.255;
		double x3 = 0.6299999999999999 - num7;
		var (facePoint6, value8) = Knife(P(0.0, 0.0), Left, Up);
		yield return ('R', 0.7, new FaceStroke[1] { S(facePoint6, value8, level, L(x3, 0.07), Arc(x3, 0.58, num7, clockwise: true), L(0.18, 0.58), L(Edge(P(0.18, 0.58), 1.0, 0.7, 1))) });
		double num8 = 0.215;
		double num9 = 0.07 + num8;
		double num10 = 0.6499999999999999 - num8;
		var (facePoint7, value9) = Knife(P(num9 + 0.08 + 0.07, 0.0), Right, Up);
		var (p6, value10) = Knife(P(num10 - 0.08 - 0.07, 1.0), Left, Down);
		yield return ('S', 0.72, new FaceStroke[1] { S(facePoint7, value9, value10, L(num9, 0.07), Arc(num9, 0.5, num8, clockwise: false), L(num10, 0.5), Arc(num10, 0.9299999999999999, num8, clockwise: true), L(p6)) });
		var (facePoint8, value11) = Knife(P(0.33, 0.26), Up, Left);
		var (p7, value12) = Knife(P(0.33, 1.0), Down, Left);
		yield return ('T', 0.8, new FaceStroke[2]
		{
			Bar(0.0, Up, 0.0, 0.8),
			S(facePoint8, value11, value12, L(p7))
		});
		double num11 = 0.31;
		double y = 0.9299999999999999 - num11;
		var (facePoint9, value13) = Knife(P(0.0, 0.0), Up, Left);
		var (p8, value14) = Knife(P(0.76, 0.0), Up, Right);
		yield return ('U', 0.76, new FaceStroke[1] { S(facePoint9, value13, value14, L(0.07, y), Arc(0.69, y, num11, clockwise: false), L(p8)) });
		(double Tip, double Side) tuple16 = V(0.42);
		double item = tuple16.Tip;
		double item2 = tuple16.Side;
		double num12 = 1.0 - item;
		double num13 = 1.45 - item2;
		double num14 = num13 - 0.42 * num12;
		yield return ('W', 1.45, new FaceStroke[2]
		{
			S(P(item2, 0.0), level, level, L(item2 + 0.3444, 0.82)),
			S(P(num14 - 0.42 * (num12 - 0.36), 0.36), level, level, L(num14, num12), L(num13, 0.0))
		});
		FacePoint facePoint10 = P(0.8799999999999999, 0.0);
		FacePoint facePoint11 = P(0.07, 1.0);
		for (int k = 0; k < 40; k++)
		{
			facePoint10 = Edge(facePoint11, 0.0, 0.95, 1);
			facePoint11 = Edge(facePoint10, 1.0, 0.0, -1);
		}
		FacePoint facePoint12 = On(facePoint10, facePoint11, 0.5);
		yield return ('Y', 0.95, new FaceStroke[2]
		{
			S(facePoint10, level, level, L(facePoint11)),
			S(Edge(facePoint12, 0.0, 0.0, -1), level, null, L(facePoint12))
		});
	}
}
