using System;
using Melora.Island;

namespace Melora.Desktop;

public readonly record struct AuraLyricsGrid(double Row, double Anchor, double Pad)
{
	public static AuraLyricsGrid For(double height, double k, double scale)
	{
		double num = Math.Max(PixelGrid.Snap(58.0 * k, scale), PixelGrid.SpriteDips(1.0, scale));
		return new AuraLyricsGrid(num, PixelGrid.Snap(height * 0.42 - num / 2.0, scale), PixelGrid.Snap(12.0 * k, scale));
	}

	public double Offset(int current)
	{
		return Anchor - (double)Math.Max(current, 0) * Row;
	}

	public double Top(int i)
	{
		return (double)i * Row;
	}

	public double Distance(int i, double offset, double pre = 0.0)
	{
		return (double)i + (offset - Anchor) / Row + pre;
	}
}
