using System;
using System.Numerics;

namespace Melora.Island;

public static class PixelGrid
{
	public const string Scale = "p.s";

	public const string Window = "p.win";

	public const string Width = "p.w";

	public static readonly string Left = SnapExpression("(p.win - p.w) / 2");

	public static readonly string Right = SnapExpression("(p.win + p.w) / 2");

	public static double Snap(double dips, double scale)
	{
		if (!(scale > 0.0))
		{
			return dips;
		}
		return Math.Round(dips * scale, MidpointRounding.AwayFromZero) / scale;
	}

	public static int SurfacePixels(double dips, double scale)
	{
		return (int)Math.Max(1.0, Math.Ceiling(dips * scale - 0.0001));
	}

	public static double SpriteDips(double dips, double scale)
	{
		if (!(scale > 0.0))
		{
			return dips;
		}
		return (double)SurfacePixels(dips, scale) / scale;
	}

	public static Vector2 SnapOrigin(Vector2 position, Vector2 anchor, double size, double scale)
	{
		double num = (double)anchor.X * size;
		double num2 = (double)anchor.Y * size;
		return new Vector2((float)(Snap((double)position.X - num, scale) + num), (float)(Snap((double)position.Y - num2, scale) + num2));
	}

	public static string SnapExpression(string dips)
	{
		return $"(Round(({dips}) * {"p.s"}) / {"p.s"})";
	}
}
