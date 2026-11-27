using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Melora.Desktop;

public static class FaceOutline
{
	private readonly record struct Vec(double X, double Y)
	{
		public double Length => Math.Sqrt(X * X + Y * Y);

		public Vec Unit => this * (1.0 / Length);

		public Vec Normal => new Vec(0.0 - Y, X);

		public static Vec operator +(Vec a, Vec b)
		{
			return new Vec(a.X + b.X, a.Y + b.Y);
		}

		public static Vec operator -(Vec a, Vec b)
		{
			return new Vec(a.X - b.X, a.Y - b.Y);
		}

		public static Vec operator *(Vec a, double k)
		{
			return new Vec(a.X * k, a.Y * k);
		}

		public double Dot(Vec b)
		{
			return X * b.X + Y * b.Y;
		}

		public double Cross(Vec b)
		{
			return X * b.Y - Y * b.X;
		}
	}

	public const int ArcPieces = 64;

	public static List<FacePoint[]> Of(IEnumerable<FaceStroke> strokes, double half)
	{
		List<FacePoint[]> list = new List<FacePoint[]>();
		foreach (FaceStroke stroke in strokes)
		{
			foreach (FacePoint[] item in Contours(stroke, half))
			{
				FacePoint[] array = Band(item);
				if (array != null && array.Length >= 3)
				{
					list.Add(array);
				}
			}
		}
		return list;
	}

	public static double Area(IReadOnlyList<FacePoint> c)
	{
		double num = 0.0;
		for (int i = 0; i < c.Count; i++)
		{
			FacePoint facePoint = c[i];
			FacePoint facePoint2 = c[(i + 1) % c.Count];
			num += facePoint.X * facePoint2.Y - facePoint2.X * facePoint.Y;
		}
		return num / 2.0;
	}

	private static Vec V(FacePoint p)
	{
		return new Vec(p.X, p.Y);
	}

	private static FacePoint P(Vec v)
	{
		return new FacePoint(v.X, v.Y);
	}

	private static List<FacePoint[]> Contours(FaceStroke s, double h)
	{
		List<Vec> list = Centre(s);
		if (list.Count < 2)
		{
			return new List<FacePoint[]>();
		}
		if (s.Closed)
		{
			return Ring(list, h);
		}
		int count = list.Count;
		Vec[] array = new Vec[count - 1];
		for (int i = 0; i < count - 1; i++)
		{
			array[i] = (list[i + 1] - list[i]).Unit;
		}
		Vec[] array2 = new Vec[count];
		Vec[] array3 = new Vec[count];
		ref Vec reference = ref array2[0];
		ref Vec reference2 = ref array3[0];
		(Vec, Vec) tuple = End(list[0], array[0], s.Start, h);
		reference = tuple.Item1;
		reference2 = tuple.Item2;
		reference = ref array2[count - 1];
		ref Vec reference3 = ref array3[count - 1];
		tuple = End(list[count - 1], array[count - 2], s.End, h);
		reference = tuple.Item1;
		reference3 = tuple.Item2;
		for (int j = 1; j < count - 1; j++)
		{
			reference = ref array2[j];
			ref Vec reference4 = ref array3[j];
			tuple = Join(list[j], array[j - 1], array[j], h);
			reference = tuple.Item1;
			reference4 = tuple.Item2;
		}
		FacePoint[] array4 = array2.Concat(array3.Reverse()).Select(P).ToArray();
		if (Area(array4) < 0.0)
		{
			Array.Reverse(array4);
		}
		int num = 1;
		List<FacePoint[]> list2 = new List<FacePoint[]>(num);
		CollectionsMarshal.SetCount(list2, num);
		CollectionsMarshal.AsSpan(list2)[0] = array4;
		return list2;
	}

	private static List<FacePoint[]> Ring(List<Vec> line, double h)
	{
		int count = line.Count;
		FacePoint[] array = new FacePoint[count];
		FacePoint[] array2 = new FacePoint[count];
		for (int i = 0; i < count; i++)
		{
			Vec unit = (line[i] - line[(i + count - 1) % count]).Unit;
			Vec unit2 = (line[(i + 1) % count] - line[i]).Unit;
			var (v, v2) = Join(line[i], unit, unit2, h);
			array[i] = P(v);
			array2[i] = P(v2);
		}
		FacePoint[] array4;
		FacePoint[] array5;
		if (!(Math.Abs(Area(array)) >= Math.Abs(Area(array2))))
		{
			FacePoint[] array3 = array;
			array4 = array3;
			array5 = array2;
		}
		else
		{
			FacePoint[] array3 = array2;
			array4 = array3;
			array5 = array;
		}
		if (Area(array5) < 0.0)
		{
			Array.Reverse(array5);
		}
		if (Area(array4) > 0.0)
		{
			Array.Reverse(array4);
		}
		int num = 2;
		List<FacePoint[]> list = new List<FacePoint[]>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<FacePoint[]> span = CollectionsMarshal.AsSpan(list);
		span[0] = array5;
		span[1] = array4;
		return list;
	}

	private static (Vec Left, Vec Right) Join(Vec p, Vec into, Vec on, double h)
	{
		Vec normal = into.Normal;
		Vec normal2 = on.Normal;
		double num = 1.0 + normal.Dot(normal2);
		Vec vec = ((num < 1E-06) ? (normal * h) : ((normal + normal2) * (h / num)));
		return (Left: p + vec, Right: p - vec);
	}

	private static (Vec Left, Vec Right) End(Vec p, Vec dir, FaceCut? cut, double h)
	{
		Vec normal = dir.Normal;
		double num = 0.0;
		if (cut.HasValue)
		{
			FaceCut valueOrDefault = cut.GetValueOrDefault();
			Vec b = new Vec(valueOrDefault.Dx, valueOrDefault.Dy);
			double num2 = dir.Cross(b);
			if (Math.Abs(num2) > 1E-09)
			{
				num = (0.0 - h) * normal.Cross(b) / num2;
			}
		}
		return (Left: p + normal * h + dir * num, Right: p - normal * h - dir * num);
	}

	private static List<Vec> Centre(FaceStroke s)
	{
		List<Vec> list = new List<Vec> { V(s.From) };
		FacePoint facePoint = s.From;
		foreach (FaceStep step in s.Steps)
		{
			if (step.Arc)
			{
				list.AddRange(ArcPoints(facePoint, step));
			}
			else
			{
				list.Add(V(step.To));
			}
			facePoint = step.To;
		}
		List<Vec> list2 = new List<Vec>();
		foreach (Vec item in list)
		{
			if (list2.Count != 0)
			{
				if (!((item - list2[list2.Count - 1]).Length > 1E-09))
				{
					continue;
				}
			}
			list2.Add(item);
		}
		if (s.Closed && list2.Count > 1)
		{
			if ((list2[0] - list2[list2.Count - 1]).Length <= 1E-09)
			{
				list2.RemoveAt(list2.Count - 1);
			}
		}
		return list2;
	}

	private static IEnumerable<Vec> ArcPoints(FacePoint from, FaceStep step)
	{
		Vec vec = V(from);
		Vec b = V(step.To);
		Vec vec2 = b - vec;
		double length = vec2.Length;
		double r = Math.Max(step.Radius, length / 2.0);
		double num = Math.Sqrt(Math.Max(0.0, r * r - length * length / 4.0));
		Vec vec3 = (vec + b) * 0.5;
		Vec normal = vec2.Unit.Normal;
		int[] array = new int[2] { 1, -1 };
		foreach (int num2 in array)
		{
			Vec c = vec3 + normal * (num * (double)num2);
			double a0 = Math.Atan2(vec.Y - c.Y, vec.X - c.X);
			double num3 = Math.Atan2(b.Y - c.Y, b.X - c.X);
			double sweep = (step.Clockwise ? Turn(num3 - a0) : (0.0 - Turn(a0 - num3)));
			if (!(Math.Abs(sweep) > 3.141592654589793))
			{
				int pieces = Math.Max(2, (int)Math.Ceiling(64.0 * Math.Abs(sweep) / Math.PI));
				for (int j = 1; j < pieces; j++)
				{
					double num4 = a0 + sweep * (double)j / (double)pieces;
					yield return new Vec(c.X + r * Math.Cos(num4), c.Y + r * Math.Sin(num4));
				}
				yield return b;
				yield break;
			}
		}
		yield return b;
	}

	private static double Turn(double a)
	{
		return (a % (Math.PI * 2.0) + Math.PI * 2.0) % (Math.PI * 2.0);
	}

	private static FacePoint[] Band(FacePoint[] contour)
	{
		return Keep(Keep(contour, (FacePoint p) => p.Y >= -1E-12, 0.0), (FacePoint p) => p.Y <= 1.000000000001, 1.0).ToArray();
	}

	private static List<FacePoint> Keep(IReadOnlyList<FacePoint> c, Func<FacePoint, bool> inside, double y)
	{
		List<FacePoint> list = new List<FacePoint>();
		for (int i = 0; i < c.Count; i++)
		{
			FacePoint facePoint = c[i];
			FacePoint arg = c[(i + 1) % c.Count];
			bool num = inside(facePoint);
			bool flag = inside(arg);
			if (num)
			{
				list.Add(facePoint);
			}
			if (num != flag)
			{
				double num2 = (y - facePoint.Y) / (arg.Y - facePoint.Y);
				list.Add(new FacePoint(facePoint.X + (arg.X - facePoint.X) * num2, y));
			}
		}
		return list;
	}
}
