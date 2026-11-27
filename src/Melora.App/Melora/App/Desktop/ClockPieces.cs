using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Rendering;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;

namespace Melora.App.Desktop;

internal static class ClockPieces
{
	public const string Family = "Quicksand";

	public const double QuicksandCap = 0.7;

	public const Weight DateWeight = Weight.Semibold;

	public const Weight TimeWeight = Weight.Medium;

	public const double DateSpacing = 0.08;

	public const double TimeSpacing = 0.12;

	public const double GlowWide = 0.25;

	public const double GlowClose = 0.06;

	internal static ClockFace Letters => ClockFace.Mond;

	internal static double OtherWidth(char c)
	{
		return 0.86;
	}

	public static ClockFrame For(ClockState s, LockPainter p)
	{
		ClockLook look = s.Look;
		double num = ClockLayout.DayCap(s.Height, look.Size);
		string word = ClockText.Day(s.Now);
		string text = ClockText.Date(s.Now);
		string text2 = ClockText.TimeLine(s.Now, s.Region);
		(double? Date, double? Time, double Bottom) tuple = ClockLayout.Stack(look.Date, look.Time);
		double? item = tuple.Date;
		double? item2 = tuple.Time;
		double item3 = tuple.Bottom;
		double val = Letters.Width(word, OtherWidth) * num;
		double val2 = (look.Date ? LineWidth(p, text, 0.32 * num, Weight.Semibold, 0.08) : 0.0);
		double val3 = (look.Time ? LineWidth(p, text2, 0.26 * num, Weight.Medium, 0.12) : 0.0);
		double num2 = Math.Max(val, Math.Max(val2, val3));
		double num3 = item3 * num;
		(double Left, double Top, double Scale) tuple2 = ClockLayout.Place(s.Width, s.Height, s.Work, s.Place, num2, num3);
		double item4 = tuple2.Left;
		double item5 = tuple2.Top;
		double item6 = tuple2.Scale;
		double num4 = num * item6;
		double cx = item4 + num2 * item6 / 2.0;
		Rgb? obj;
		if (look.Ink == ClockInk.Wallpaper)
		{
			WallpaperSample wallpaper = s.Wallpaper;
			if ((object)wallpaper != null)
			{
				obj = WallpaperInk.Pick(wallpaper, item4 / s.Width, item5 / s.Height, (item4 + num2 * item6) / s.Width, (item5 + num3 * item6) / s.Height);
				goto IL_01c6;
			}
		}
		obj = null;
		goto IL_01c6;
		IL_01c6:
		Rgb? wallpaper2 = obj;
		ClockLook look2 = look;
		Artwork art = s.Art;
		Rgb c = ClockInks.Of(look2, (art != null) ? new Rgb?(new Rgb((double)(int)art.Average.R / 255.0, (double)(int)art.Average.G / 255.0, (double)(int)art.Average.B / 255.0)) : ((Rgb?)null), wallpaper2);
		Color4 ink = new Color4((float)c.R, (float)c.G, (float)c.B);
		string style = $"{ClockInks.Hex(c)}|{look.Glow}|{look.Opacity:0.##}";
		List<ClockPiece> list = new List<ClockPiece> { Day(p, word, cx, item5, num4, ink, look, style) };
		if (item.HasValue)
		{
			double valueOrDefault = item.GetValueOrDefault();
			list.Add(Line(p, "date", text, cx, item5 + valueOrDefault * num4, 0.32 * num4, Weight.Semibold, 0.08, ink, look, style));
		}
		if (item2.HasValue)
		{
			double valueOrDefault2 = item2.GetValueOrDefault();
			list.Add(Line(p, "time", text2, cx, item5 + valueOrDefault2 * num4, 0.26 * num4, Weight.Medium, 0.12, ink, look, style));
		}
		return new ClockFrame(list, item4, item5, item4 + num2 * item6, item5 + num3 * item6, num4);
	}

	private static double Reach(double cap, bool glow)
	{
		if (!glow)
		{
			return 2.0;
		}
		return 0.75 * cap + 2.0;
	}

	private static ClockPiece Day(LockPainter p, string word, double cx, double top, double cap, Color4 ink, ClockLook look, string style)
	{
		double w = Letters.Width(word, OtherWidth) * cap;
		double m = Reach(cap, look.Glow);
		Vector2 at = new Vector2((float)m, (float)m);
		return new ClockPiece("day", cx - w / 2.0 - m, top - m, w + 2.0 * m, cap + 2.0 * m, $"day|{word}|{cap:0.##}|{style}", delegate(ID2D1DeviceContext ctx)
		{
			Lit(ctx, p, look, (float)cap, new RectangleF(0f, 0f, (float)(w + 2.0 * m), (float)(cap + 2.0 * m)), ink, delegate(ID2D1DeviceContext c, Color4 colour)
			{
				Word(c, p, word, at, (float)cap, colour);
			});
		});
	}

	public static void Word(ID2D1DeviceContext ctx, LockPainter p, string word, Vector2 at, float cap, Color4 colour)
	{
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(colour);
		using (ID2D1PathGeometry geometry = Shape(ctx.Factory, word, at, cap))
		{
			ctx.FillGeometry(geometry, brush);
		}
		foreach (var (letter, faceGlyph, num, num2) in Letters.Lay(word, OtherWidth))
		{
			if (faceGlyph == null)
			{
				Other(ctx, p, letter, at + new Vector2((float)(num * (double)cap), 0f), (float)(num2 * (double)cap), cap, colour);
			}
		}
	}

	public static ID2D1PathGeometry Shape(ID2D1Factory factory, string word, Vector2 at, float cap)
	{
		ID2D1PathGeometry iD2D1PathGeometry = factory.CreatePathGeometry();
		using ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open();
		iD2D1GeometrySink.SetFillMode(FillMode.Winding);
		foreach (var item3 in Letters.Lay(word, OtherWidth))
		{
			FaceGlyph item = item3.Glyph;
			double item2 = item3.X;
			if (item == null)
			{
				continue;
			}
			Vector2 vector = at + new Vector2((float)(item2 * (double)cap), 0f);
			foreach (FacePoint[] item4 in item.Outline)
			{
				iD2D1GeometrySink.BeginFigure(vector + new Vector2((float)item4[0].X, (float)item4[0].Y) * cap, FigureBegin.Filled);
				Vector2[] array = new Vector2[item4.Length - 1];
				for (int i = 1; i < item4.Length; i++)
				{
					array[i - 1] = vector + new Vector2((float)item4[i].X, (float)item4[i].Y) * cap;
				}
				iD2D1GeometrySink.AddLines(array);
				iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
			}
		}
		iD2D1GeometrySink.Close();
		return iD2D1PathGeometry;
	}

	private static void Other(ID2D1DeviceContext ctx, LockPainter p, char letter, Vector2 origin, float width, float cap, Color4 colour)
	{
		using IDWriteTextLayout layout = TextLayout(p, letter.ToString(), (float)((double)cap / 0.7), Weight.Medium, 0.0);
		float num = LockPainter.Baseline(layout);
		p.Text(ctx, layout, origin + new Vector2((width - LockPainter.Width(layout)) / 2f, cap - num), colour);
	}

	internal static IDWriteTextLayout TextLayout(LockPainter p, string text, float size, Weight weight, double spacing)
	{
		using IDWriteTextFormat iDWriteTextFormat = p.Fonts.Format("Quicksand", size, weight);
		iDWriteTextFormat.WordWrapping = WordWrapping.NoWrap;
		IDWriteTextLayout iDWriteTextLayout = p.Fonts.Layout(text, iDWriteTextFormat, 8000f, size * 3f);
		if (spacing > 0.0 && text.Length > 1)
		{
			using IDWriteTextLayout1 iDWriteTextLayout2 = iDWriteTextLayout.QueryInterfaceOrNull<IDWriteTextLayout1>();
			iDWriteTextLayout2?.SetCharacterSpacing(0f, (float)(spacing * (double)size), 0f, new TextRange(0u, (uint)(text.Length - 1)));
		}
		return iDWriteTextLayout;
	}

	private static double LineWidth(LockPainter p, string text, double cap, Weight weight, double spacing)
	{
		using IDWriteTextLayout layout = TextLayout(p, text, (float)(cap / 0.7), weight, spacing);
		return LockPainter.Width(layout);
	}

	private static ClockPiece Line(LockPainter p, string name, string text, double cx, double capTop, double cap, Weight weight, double spacing, Color4 ink, ClockLook look, string style)
	{
		float size = (float)(cap / 0.7);
		using IDWriteTextLayout layout = TextLayout(p, text, size, weight, spacing);
		float w = LockPainter.Width(layout);
		float h = LockPainter.Height(layout);
		float num = LockPainter.Baseline(layout);
		double m = Reach(cap, look.Glow);
		double num2 = capTop + cap - (double)num;
		Vector2 at = new Vector2((float)m, (float)m);
		return new ClockPiece(name, cx - (double)(w / 2f) - m, num2 - m, (double)w + 2.0 * m, (double)h + 2.0 * m, $"{name}|{text}|{size:0.##}|{style}", delegate(ID2D1DeviceContext ctx)
		{
			IDWriteTextLayout l = TextLayout(p, text, size, weight, spacing);
			try
			{
				Lit(ctx, p, look, (float)cap, new RectangleF(0f, 0f, (float)((double)w + 2.0 * m), (float)((double)h + 2.0 * m)), ink, delegate(ID2D1DeviceContext c, Color4 colour)
				{
					p.Text(c, l, at, colour);
				});
			}
			finally
			{
				if ((object)l != null)
				{
					((IDisposable)l).Dispose();
				}
			}
		});
	}

	private static void Lit(ID2D1DeviceContext ctx, LockPainter p, ClockLook look, float cap, RectangleF bounds, Color4 ink, Action<ID2D1DeviceContext, Color4> draw)
	{
		bool num = look.Opacity < 1.0;
		if (num)
		{
			ctx.PushLayer(new LayerParameters1
			{
				ContentBounds = bounds,
				Opacity = (float)look.Opacity,
				MaskTransform = Matrix3x2.Identity,
				MaskAntialiasMode = AntialiasMode.PerPrimitive
			}, null);
		}
		if (look.Glow)
		{
			p.Blurred(ctx, 0.5 * (double)cap, delegate(ID2D1DeviceContext c)
			{
				draw(c, new Color4(ink.R, ink.G, ink.B, 0.7f));
			});
			p.Blurred(ctx, 0.12 * (double)cap, delegate(ID2D1DeviceContext c)
			{
				draw(c, new Color4(ink.R, ink.G, ink.B, 0.6f));
			});
		}
		draw(ctx, ink);
		if (num)
		{
			ctx.PopLayer();
		}
	}

	public static void Still(ID2D1DeviceContext ctx, IEnumerable<ClockPiece> pieces)
	{
		Matrix3x2 transform = ctx.Transform;
		foreach (ClockPiece piece in pieces)
		{
			ctx.Transform = Matrix3x2.CreateTranslation((float)piece.X, (float)piece.Y) * transform;
			piece.Paint(ctx);
		}
		ctx.Transform = transform;
	}
}
