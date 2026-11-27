using System;
using System.Numerics;

namespace Melora.Island;

public static class IslandOutline
{
	public interface ISink
	{
		void Begin(Vector2 p);

		void Line(Vector2 p);

		void Cubic(Vector2 c1, Vector2 c2, Vector2 end);

		void End();
	}

	public static void Classic(ISink s, double w, double h, double flare, double corner)
	{
		double num = Math.Min(Math.Max(flare, 0.0), Math.Min(w / 4.0, h / 2.0));
		double radius = Math.Min(corner, Math.Min((w - 2.0 * num) / 2.0, h - num));
		float num2 = (float)w;
		float y = (float)h;
		float num3 = (float)num;
		Vector2 zero = Vector2.Zero;
		s.Begin(zero);
		zero = ArcTangent(s, zero, new Vector2(num3, 0f), new Vector2(num3, y), num);
		zero = ArcTangent(s, zero, new Vector2(num3, y), new Vector2(num2 - num3, y), radius);
		zero = ArcTangent(s, zero, new Vector2(num2 - num3, y), new Vector2(num2 - num3, 0f), radius);
		ArcTangent(s, zero, new Vector2(num2 - num3, 0f), new Vector2(num2, 0f), num);
		s.Line(new Vector2(num2, 0f));
		s.End();
	}

	public static void Rounded(ISink s, double w, double h, double corner)
	{
		double num = Math.Min(corner, Math.Min(h / 2.0, w / 2.0));
		float x = (float)w;
		float y = (float)h;
		Vector2 vector = new Vector2((float)num, 0f);
		s.Begin(vector);
		vector = ArcTangent(s, vector, new Vector2(x, 0f), new Vector2(x, y), num);
		vector = ArcTangent(s, vector, new Vector2(x, y), new Vector2(0f, y), num);
		vector = ArcTangent(s, vector, new Vector2(0f, y), Vector2.Zero, num);
		ArcTangent(s, vector, Vector2.Zero, new Vector2(x, 0f), num);
		s.End();
	}

	public static Vector2 ArcTangent(ISink s, Vector2 p0, Vector2 t1, Vector2 t2, double radius)
	{
		Vector2 vector = p0 - t1;
		Vector2 vector2 = t2 - t1;
		float num = vector.Length();
		float num2 = vector2.Length();
		if (radius > 0.001 && num > 0.0001f && num2 > 0.0001f)
		{
			Vector2 vector3 = vector / num;
			Vector2 vector4 = vector2 / num2;
			double num3 = Math.Acos(Math.Clamp(Vector2.Dot(vector3, vector4), -1f, 1f));
			if (num3 > 0.0001 && Math.PI - num3 > 0.0001)
			{
				float num4 = (float)(radius / Math.Tan(num3 / 2.0));
				Vector2 vector5 = t1 + vector3 * num4;
				Vector2 vector6 = t1 + vector4 * num4;
				float num5 = (float)(1.3333333333333333 * Math.Tan((Math.PI - num3) / 4.0) * radius);
				s.Line(vector5);
				s.Cubic(vector5 - vector3 * num5, vector6 - vector4 * num5, vector6);
				return vector6;
			}
		}
		s.Line(t1);
		s.Cubic(t1, t1, t1);
		return t1;
	}
}
