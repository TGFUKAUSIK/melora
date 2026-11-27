using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Island;

public static class CoverLift
{
	public const double MinimumDistance = 6.0;

	public const double LiftedSize = 80.0;

	public const double Margin = 20.0;

	public const double Follow = 0.2;

	public const double IslandSlack = 8.0;

	public const double Corner = 0.2;

	public const double ShadowOpacity = 0.5;

	public const double ShadowRadius = 0.12;

	public const double ShadowY = 0.07;

	public const double Placeholder = 0.3;

	public static readonly TimeSpan FadeOut = TimeSpan.FromSeconds(0.35);

	public static readonly TimeSpan Back = TimeSpan.FromSeconds(0.38);

	public static readonly (float X1, float Y1, float X2, float Y2) BackCurve = (X1: 0.2f, Y1: 0.85f, X2: 0.25f, Y2: 1f);

	public static bool IsDrag(double dx, double dy)
	{
		return dx * dx + dy * dy >= 36.0;
	}

	public static (double X, double Y, double Side) Glide(double x, double y, double side, double toX, double toY, double toSide, double dt)
	{
		if (dt <= 0.0)
		{
			return (X: x, Y: y, Side: side);
		}
		if (dt > 0.25)
		{
			dt = 1.0 / 60.0;
		}
		double num = 1.0 - Math.Pow(0.8, dt * 60.0);
		return (X: x + (toX - x) * num, Y: y + (toY - y) * num, Side: side + (toSide - side) * num);
	}

	public static bool Arrived(double x, double y, double side, double toX, double toY, double toSide)
	{
		if (Math.Abs(toX - x) < 0.5 && Math.Abs(toY - y) < 0.5)
		{
			return Math.Abs(toSide - side) < 0.25;
		}
		return false;
	}

	public static bool IsDropSpot(double x, double y, IEnumerable<Rect> workAreas, Rect island, double slack)
	{
		if (workAreas.Any((Rect w) => x >= w.X && x < w.Right && y >= w.Y && y < w.Bottom))
		{
			return !island.Inflate(slack).Contains(x, y);
		}
		return false;
	}
}
