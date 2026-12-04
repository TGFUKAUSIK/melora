using System.Collections.Generic;
using System.Numerics;
using Melora.Lyrics;

namespace Melora.Rendering.Lyrics;

internal sealed class LyricsLastFrame
{
	internal readonly record struct Key(int Width, int Height, LyricsStyle Style, LyricsBackdrop Backdrop, object? Cover, float Bulge, double Centre, bool CoverInWords, bool Moving);

	private readonly List<LyricsEngine.Draw> draws = new List<LyricsEngine.Draw>();

	private Key? key;

	public bool Same(List<LyricsEngine.Draw> all, Key now)
	{
		Key? key = this.key;
		if (key.HasValue && key.GetValueOrDefault() == now && all.Count == draws.Count)
		{
			bool flag = true;
			for (int i = 0; i < all.Count && flag; i++)
			{
				flag = Equal(all[i], draws[i]);
			}
			if (flag)
			{
				return true;
			}
		}
		this.key = now;
		draws.Clear();
		draws.AddRange(all);
		return false;
	}

	public void Forget()
	{
		key = null;
		draws.Clear();
	}

	private static bool Equal(in LyricsEngine.Draw a, in LyricsEngine.Draw b)
	{
		if (a.Glyph == b.Glyph && a.Center == b.Center && a.Size == b.Size && a.Ink == b.Ink && a.BarInk == b.BarInk && a.BarText == b.BarText && a.Bar == b.Bar && a.Shadow == b.Shadow && a.Alpha == b.Alpha && a.Angle == b.Angle)
		{
			Vector2? stretch = a.Stretch;
			Vector2? stretch2 = b.Stretch;
			if (stretch.HasValue == stretch2.HasValue && (!stretch.HasValue || stretch.GetValueOrDefault() == stretch2.GetValueOrDefault()) && a.Glow == b.Glow && a.Shape == b.Shape && a.Stroke == b.Stroke && a.Taper == b.Taper && a.Piece == b.Piece && a.Effect == b.Effect)
			{
				return a.Radius == b.Radius && a.Fx == b.Fx;
			}
		}
		return false;
	}
}
