using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using Melora.Island;
using Melora.Symbols;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.Rendering;

public sealed class Painter(Graphics g, Fonts fonts)
{
	public const float GlyphScale = 1.15f;

	public float Scale { get; set; } = 1f;

	public Compositor Compositor => g.Compositor;

	public Fonts Fonts => fonts;

	public Graphics Graphics => g;

	public static Color4 C4(Windows.UI.Color c)
	{
		return new Color4((float)(int)c.R / 255f, (float)(int)c.G / 255f, (float)(int)c.B / 255f, (float)(int)c.A / 255f);
	}

	public static Windows.UI.Color White(double alpha)
	{
		return Windows.UI.Color.FromArgb((byte)Math.Round(alpha * 255.0), byte.MaxValue, byte.MaxValue, byte.MaxValue);
	}

	public static Windows.UI.Color Gray(double white, double alpha = 1.0)
	{
		return Windows.UI.Color.FromArgb((byte)Math.Round(alpha * 255.0), (byte)Math.Round(white * 255.0), (byte)Math.Round(white * 255.0), (byte)Math.Round(white * 255.0));
	}

	private Vector2 Pixels(Vector2 dips)
	{
		return new Vector2(PixelGrid.SurfacePixels(dips.X, Scale), PixelGrid.SurfacePixels(dips.Y, Scale));
	}

	private CompositionSurfaceBrush Brush(Vector2 dips, Action<ID2D1DeviceContext> draw, bool snap = true)
	{
		CompositionDrawingSurface surface = g.Surface(Pixels(dips), delegate(ID2D1DeviceContext ctx)
		{
			ctx.Transform = Matrix3x2.CreateScale(Scale) * ctx.Transform;
			ctx.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
			draw(ctx);
		}, "Painter");
		CompositionSurfaceBrush compositionSurfaceBrush = g.Compositor.CreateSurfaceBrush(surface);
		compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
		compositionSurfaceBrush.SnapToPixels = snap;
		return compositionSurfaceBrush;
	}

	public SpriteVisual Sprite(Vector2 dips, Action<ID2D1DeviceContext> draw)
	{
		SpriteVisual spriteVisual = g.Compositor.CreateSpriteVisual();
		spriteVisual.Size = new Vector2((float)PixelGrid.SpriteDips(dips.X, Scale), (float)PixelGrid.SpriteDips(dips.Y, Scale));
		spriteVisual.Brush = Brush(dips, draw);
		return spriteVisual;
	}

	public SpriteVisual Text(string text, float size, Weight weight, Windows.UI.Color color, float maxWidth = 2000f, bool tabular = false, FontDesign design = FontDesign.Default)
	{
		using IDWriteTextFormat iDWriteTextFormat = fonts.Format(size, weight, design);
		iDWriteTextFormat.WordWrapping = WordWrapping.NoWrap;
		using IDWriteInlineObject trimmingSign = g.DWrite.CreateEllipsisTrimmingSign(iDWriteTextFormat);
		iDWriteTextFormat.SetTrimming(new Trimming
		{
			Granularity = TrimmingGranularity.Character
		}, trimmingSign);
		IDWriteTextLayout layout = fonts.Layout(text, iDWriteTextFormat, maxWidth, size * 3f);
		try
		{
			if (tabular)
			{
				using IDWriteTypography iDWriteTypography = g.DWrite.CreateTypography();
				iDWriteTypography.AddFontFeature(new FontFeature
				{
					NameTag = FontFeatureTag.TabularFigures,
					Parameter = 1u
				});
				layout.SetTypography(iDWriteTypography, new TextRange(0u, (uint)text.Length));
			}
			TextMetrics metrics = layout.Metrics;
			Vector2 dips = new Vector2(MathF.Min(maxWidth, MathF.Ceiling(metrics.WidthIncludingTrailingWhitespace + 1f)), MathF.Ceiling(metrics.Height));
			layout.MaxWidth = dips.X;
			return Sprite(dips, delegate(ID2D1DeviceContext ctx)
			{
				using ID2D1SolidColorBrush defaultFillBrush = ctx.CreateSolidColorBrush(C4(color));
				ctx.DrawTextLayout(Vector2.Zero, layout, defaultFillBrush, DrawTextOptions.EnableColorFont);
			});
		}
		finally
		{
			if ((object)layout != null)
			{
				((IDisposable)layout).Dispose();
			}
		}
	}

	public SpriteVisual Runs(float size, float maxWidth, params (string text, Weight weight, Windows.UI.Color color)[] runs)
	{
		string text = string.Concat(runs.Select(((string text, Weight weight, Windows.UI.Color color) r) => r.text));
		using IDWriteTextFormat iDWriteTextFormat = fonts.Format(size);
		iDWriteTextFormat.WordWrapping = WordWrapping.NoWrap;
		using IDWriteInlineObject trimmingSign = g.DWrite.CreateEllipsisTrimmingSign(iDWriteTextFormat);
		iDWriteTextFormat.SetTrimming(new Trimming
		{
			Granularity = TrimmingGranularity.Character
		}, trimmingSign);
		IDWriteTextLayout layout = fonts.Layout(text, iDWriteTextFormat, maxWidth, size * 3f);
		try
		{
			uint num = 0u;
			(string, Weight, Windows.UI.Color)[] array = runs;
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				var (text2, fontWeight, _) = array[num2];
				layout.SetFontWeight((FontWeight)fontWeight, new TextRange(num, (uint)text2.Length));
				num += (uint)text2.Length;
			}
			TextMetrics metrics = layout.Metrics;
			Vector2 dips = new Vector2(MathF.Min(maxWidth, MathF.Ceiling(metrics.WidthIncludingTrailingWhitespace + 1f)), MathF.Ceiling(metrics.Height));
			layout.MaxWidth = dips.X;
			return Sprite(dips, delegate(ID2D1DeviceContext ctx)
			{
				List<ID2D1SolidColorBrush> list = runs.Select(((string text, Weight weight, Windows.UI.Color color) r) => ctx.CreateSolidColorBrush(C4(r.color))).ToList();
				uint num3 = 0u;
				for (int num4 = 0; num4 < runs.Length; num4++)
				{
					layout.SetDrawingEffect(list[num4], new TextRange(num3, (uint)runs[num4].text.Length));
					num3 += (uint)runs[num4].text.Length;
				}
				ctx.DrawTextLayout(Vector2.Zero, layout, list[0]);
				list.ForEach(delegate(ID2D1SolidColorBrush b)
				{
					b.Dispose();
				});
			});
		}
		finally
		{
			if ((object)layout != null)
			{
				((IDisposable)layout).Dispose();
			}
		}
	}

	public float RunsWidth(float size, params (string text, Weight weight)[] runs)
	{
		string text = string.Concat(runs.Select(((string text, Weight weight) r) => r.text));
		using IDWriteTextFormat iDWriteTextFormat = fonts.Format(size);
		iDWriteTextFormat.WordWrapping = WordWrapping.NoWrap;
		using IDWriteTextLayout iDWriteTextLayout = fonts.Layout(text, iDWriteTextFormat, 2000f, size * 3f);
		uint num = 0u;
		for (int num2 = 0; num2 < runs.Length; num2++)
		{
			var (text2, fontWeight) = runs[num2];
			iDWriteTextLayout.SetFontWeight((FontWeight)fontWeight, new TextRange(num, (uint)text2.Length));
			num += (uint)text2.Length;
		}
		return MathF.Ceiling(iDWriteTextLayout.Metrics.WidthIncludingTrailingWhitespace + 1f);
	}

	public SpriteVisual Glyph(string sfSymbol, float size, Windows.UI.Color color, float? box = null)
	{
		float side = box ?? MathF.Ceiling(size * 1.15f + 2f);
		return Sprite(new Vector2(side, side), delegate(ID2D1DeviceContext ctx)
		{
			Glyph? glyph = Icons.For(sfSymbol);
			if (!glyph.HasValue)
			{
				return;
			}
			Glyph valueOrDefault = glyph.GetValueOrDefault();
			using IDWriteTextFormat iDWriteTextFormat = fonts.IconFormat(size * 1.15f, valueOrDefault.Filled);
			iDWriteTextFormat.TextAlignment = TextAlignment.Center;
			iDWriteTextFormat.ParagraphAlignment = ParagraphAlignment.Center;
			using IDWriteTextLayout textLayout = fonts.Layout(valueOrDefault.Text, iDWriteTextFormat, side, side);
			using ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(C4(color));
			ctx.DrawTextLayout(Vector2.Zero, textLayout, defaultForegroundBrush);
		});
	}

	public SpriteVisual Capsule(Vector2 size, Windows.UI.Color color, float? radius = null)
	{
		SpriteVisual spriteVisual = g.Compositor.CreateSpriteVisual();
		spriteVisual.Size = size;
		spriteVisual.Brush = g.Compositor.CreateColorBrush(color);
		CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = g.Compositor.CreateRoundedRectangleGeometry();
		compositionRoundedRectangleGeometry.Size = size;
		float num = radius ?? (MathF.Min(size.X, size.Y) / 2f);
		compositionRoundedRectangleGeometry.CornerRadius = new Vector2(num, num);
		spriteVisual.Clip = g.Compositor.CreateGeometricClip(compositionRoundedRectangleGeometry);
		return spriteVisual;
	}

	private static ID2D1Bitmap1? Bitmap(ID2D1DeviceContext ctx, Artwork? art)
	{
		if (art != null)
		{
			return CoverBitmaps.For(ctx, art);
		}
		return null;
	}

	private static void FillWithArtwork(ID2D1DeviceContext ctx, ID2D1Bitmap1 bitmap, Artwork art, Vortice.Mathematics.Rect rect, ID2D1Geometry? shape)
	{
		float num = MathF.Max(rect.Width / (float)art.Width, rect.Height / (float)art.Height);
		using ID2D1BitmapBrush1 iD2D1BitmapBrush = ctx.CreateBitmapBrush(bitmap, new BitmapBrushProperties1(ExtendMode.Clamp, ExtendMode.Clamp, InterpolationMode.HighQualityCubic));
		iD2D1BitmapBrush.Transform = Matrix3x2.CreateScale(num) * Matrix3x2.CreateTranslation(rect.X + (rect.Width - (float)art.Width * num) / 2f, rect.Y + (rect.Height - (float)art.Height * num) / 2f);
		if (shape != null)
		{
			ctx.FillGeometry(shape, iD2D1BitmapBrush);
		}
		else
		{
			ctx.FillRectangle(in rect, iD2D1BitmapBrush);
		}
	}

	public CompositionSurfaceBrush Cover(Artwork? art, Vector2 size, Windows.UI.Color placeholder)
	{
		return Brush(size, delegate(ID2D1DeviceContext ctx)
		{
			Vortice.Mathematics.Rect rectangle = new Vortice.Mathematics.Rect(0f, 0f, size.X, size.Y);
			ID2D1Bitmap1 iD2D1Bitmap = Bitmap(ctx, art);
			if (iD2D1Bitmap == null || art == null)
			{
				using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(C4(placeholder)))
				{
					ctx.FillRectangle(in rectangle, brush);
					return;
				}
			}
			FillWithArtwork(ctx, iD2D1Bitmap, art, rectangle, null);
		});
	}

	public CompositionSurfaceBrush VinylDisc(Artwork? art, float d)
	{
		return Brush(new Vector2(d, d), delegate(ID2D1DeviceContext ctx)
		{
			DrawVinylDisc(ctx, art, d);
		}, snap: false);
	}

	public static void DrawVinylDisc(ID2D1DeviceContext ctx, Artwork? art, float d)
	{
		ID2D1Factory factory = ctx.Factory;
		Vector2 point = new Vector2(d / 2f, d / 2f);
		float num = d / 2f;
		using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(C4(Gray(0.06))))
		{
			ctx.FillEllipse(new Ellipse(in point, num, num), brush);
		}
		float strokeWidth = MathF.Max(0.4f, d * 0.005f);
		for (int i = 0; i < 17; i++)
		{
			float num2 = d * (float)(4 + i * 2) / 120f;
			using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(C4(White((i % 4 == 0) ? 0.06 : 0.025)));
			ctx.DrawEllipse(new Ellipse(in point, num - num2, num - num2), brush2, strokeWidth);
		}
		(double, double)[] stops = new(double, double)[10]
		{
			(0.0, 0.0),
			(0.11, 0.08),
			(0.15, 0.0),
			(0.44, 0.0),
			(0.5, 0.05),
			(0.55, 0.0),
			(0.76, 0.0),
			(0.81, 0.065),
			(0.86, 0.0),
			(1.0, 0.0)
		};
		using (ID2D1EllipseGeometry geometricMask = factory.CreateEllipseGeometry(new Ellipse(in point, num, num)))
		{
			ctx.PushLayer(new LayerParameters1
			{
				ContentBounds = new RectangleF(0f, 0f, d, d),
				GeometricMask = geometricMask,
				MaskAntialiasMode = AntialiasMode.PerPrimitive,
				MaskTransform = Matrix3x2.Identity,
				Opacity = 1f
			}, null);
			Wedges(ctx, factory, point, 0f, num * 1.5f, 0.0, stops);
			ctx.PopLayer();
		}
		float num3 = d * 0.36f;
		using (ID2D1EllipseGeometry iD2D1EllipseGeometry = factory.CreateEllipseGeometry(new Ellipse(in point, num3 / 2f, num3 / 2f)))
		{
			ID2D1Bitmap1 iD2D1Bitmap = Bitmap(ctx, art);
			if (iD2D1Bitmap != null && art != null)
			{
				FillWithArtwork(ctx, iD2D1Bitmap, art, new Vortice.Mathematics.Rect(point.X - num3 / 2f, point.Y - num3 / 2f, num3, num3), iD2D1EllipseGeometry);
			}
			else
			{
				using ID2D1SolidColorBrush brush3 = ctx.CreateSolidColorBrush(C4(Gray(0.35)));
				ctx.FillGeometry(iD2D1EllipseGeometry, brush3);
			}
		}
		float num4 = d * 0.075f;
		float num5 = MathF.Max(1.2f, d * 0.02f);
		using (ID2D1SolidColorBrush brush4 = ctx.CreateSolidColorBrush(C4(White(0.85))))
		{
			ctx.FillRoundedRectangle(new RoundedRectangle
			{
				Rect = new RectangleF(point.X - num4 / 2f, point.Y - d * 0.135f - num5 / 2f, num4, num5),
				RadiusX = num5 / 2f,
				RadiusY = num5 / 2f
			}, brush4);
		}
		using ID2D1SolidColorBrush brush5 = ctx.CreateSolidColorBrush(C4(Gray(0.85)));
		ctx.FillEllipse(new Ellipse(in point, d * 0.0175f, d * 0.0175f), brush5);
	}

	public CompositionSurfaceBrush VinylSheen(float d)
	{
		return Brush(new Vector2(d, d), delegate(ID2D1DeviceContext ctx)
		{
			DrawVinylSheen(ctx, d);
		});
	}

	public static void DrawVinylSheen(ID2D1DeviceContext ctx, float d)
	{
		Vector2 c = new Vector2(d / 2f, d / 2f);
		(double, double)[] stops = new(double, double)[7]
		{
			(0.0, 0.0),
			(0.11, 0.14),
			(0.17, 0.0),
			(0.5, 0.0),
			(0.59, 0.09),
			(0.66, 0.0),
			(1.0, 0.0)
		};
		Wedges(ctx, ctx.Factory, c, d / 2f - d * 0.33f, d / 2f, 35.0, stops);
	}

	private static void Wedges(ID2D1DeviceContext ctx, ID2D1Factory factory, Vector2 c, float inner, float outer, double startDegrees, (double at, double alpha)[] stops)
	{
		for (int i = 0; i < 360; i++)
		{
			double num = ((double)i + 0.5) / 360.0;
			double num2 = 0.0;
			for (int j = 0; j < stops.Length - 1; j++)
			{
				if (num >= stops[j].at && num <= stops[j + 1].at)
				{
					num2 = stops[j].alpha + (stops[j + 1].alpha - stops[j].alpha) * (num - stops[j].at) / (stops[j + 1].at - stops[j].at);
				}
			}
			if (num2 <= 0.001)
			{
				continue;
			}
			double a = (startDegrees + (double)i) * Math.PI / 180.0;
			double a2 = (startDegrees + (double)i + 1.05) * Math.PI / 180.0;
			using ID2D1PathGeometry iD2D1PathGeometry = factory.CreatePathGeometry();
			using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
			{
				iD2D1GeometrySink.BeginFigure(P(a, inner), FigureBegin.Filled);
				iD2D1GeometrySink.AddLine(P(a, outer));
				iD2D1GeometrySink.AddLine(P(a2, outer));
				iD2D1GeometrySink.AddLine(P(a2, inner));
				iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
				iD2D1GeometrySink.Close();
			}
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(new Color4(1f, 1f, 1f, (float)num2));
			ctx.FillGeometry(iD2D1PathGeometry, brush);
		}
		Vector2 P(double num3, float rr)
		{
			return new Vector2(c.X + rr * (float)Math.Cos(num3), c.Y + rr * (float)Math.Sin(num3));
		}
	}
}
