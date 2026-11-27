using System;
using System.Drawing;
using System.Numerics;
using Melora.Island;
using Melora.Symbols;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.Rendering.M9;

public sealed class Sketch(Graphics g, Fonts fonts)
{
	public float Scale { get; set; } = 1f;

	public Compositor Compositor => g.Compositor;

	public Fonts Fonts => fonts;

	public IDWriteFactory DWrite => g.DWrite;

	private Vector2 Pixels(Vector2 dips)
	{
		return new Vector2(PixelGrid.SurfacePixels(dips.X, Scale), PixelGrid.SurfacePixels(dips.Y, Scale));
	}

	public CompositionSurfaceBrush Brush(Vector2 dips, Action<ID2D1DeviceContext> draw)
	{
		CompositionDrawingSurface surface = g.Surface(Pixels(dips), delegate(ID2D1DeviceContext ctx)
		{
			ctx.Transform = Matrix3x2.CreateScale(Scale) * ctx.Transform;
			ctx.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
			draw(ctx);
		}, "Sketch");
		CompositionSurfaceBrush compositionSurfaceBrush = g.Compositor.CreateSurfaceBrush(surface);
		compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
		compositionSurfaceBrush.SnapToPixels = true;
		return compositionSurfaceBrush;
	}

	public SpriteVisual Sprite(Vector2 dips, Action<ID2D1DeviceContext> draw)
	{
		SpriteVisual spriteVisual = g.Compositor.CreateSpriteVisual();
		spriteVisual.Size = new Vector2((float)PixelGrid.SpriteDips(dips.X, Scale), (float)PixelGrid.SpriteDips(dips.Y, Scale));
		spriteVisual.Brush = Brush(dips, draw);
		return spriteVisual;
	}

	public SpriteVisual Paragraph(string text, float size, Weight weight, Windows.UI.Color color, float width, int lines = 10, FontDesign design = FontDesign.Default)
	{
		using IDWriteTextFormat iDWriteTextFormat = fonts.Format(size, weight, design);
		iDWriteTextFormat.WordWrapping = WordWrapping.Wrap;
		IDWriteTextLayout layout = fonts.Layout(text, iDWriteTextFormat, width, size * 1.4f * (float)lines);
		try
		{
			Vector2 dips = new Vector2(width, MathF.Ceiling(MathF.Min(layout.Metrics.Height, size * 1.3f * (float)lines)));
			return Sprite(dips, delegate(ID2D1DeviceContext ctx)
			{
				using ID2D1SolidColorBrush defaultFillBrush = ctx.CreateSolidColorBrush(Painter.C4(color));
				ctx.PushAxisAlignedClip(new Vortice.Mathematics.Rect(0f, 0f, dips.X, dips.Y), AntialiasMode.Aliased);
				ctx.DrawTextLayout(Vector2.Zero, layout, defaultFillBrush, DrawTextOptions.EnableColorFont);
				ctx.PopAxisAlignedClip();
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

	public Vector2 Measure(string text, float size, Weight weight, FontDesign design = FontDesign.Default)
	{
		using IDWriteTextFormat format = fonts.Format(size, weight, design);
		using IDWriteTextLayout iDWriteTextLayout = fonts.Layout(text, format);
		return new Vector2(iDWriteTextLayout.Metrics.WidthIncludingTrailingWhitespace, iDWriteTextLayout.Metrics.Height);
	}

	public static RectangleF R(float x, float y, float w, float h)
	{
		return new RectangleF(x, y, w, h);
	}

	public static void FillRound(ID2D1DeviceContext ctx, RectangleF r, float radius, Color4 color)
	{
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(color);
		ctx.FillRoundedRectangle(new RoundedRectangle
		{
			Rect = r,
			RadiusX = radius,
			RadiusY = radius
		}, brush);
	}

	public static void StrokeRound(ID2D1DeviceContext ctx, RectangleF r, float radius, Color4 color, float width)
	{
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(color);
		float num = width / 2f;
		ctx.DrawRoundedRectangle(new RoundedRectangle
		{
			Rect = R(r.X + num, r.Y + num, r.Width - width, r.Height - width),
			RadiusX = MathF.Max(0f, radius - num),
			RadiusY = MathF.Max(0f, radius - num)
		}, brush, width);
	}

	public static void Glow(ID2D1DeviceContext ctx, RectangleF r, float radius, Color4 color, float blur, float opacity)
	{
		int num = 12;
		for (int num2 = num; num2 >= 0; num2--)
		{
			float num3 = blur * 1.6f * (float)num2 / (float)num - blur * 0.4f;
			float alpha = opacity * (1f - (float)num2 / (float)(num + 1)) * 0.22f;
			FillRound(ctx, new RectangleF(r.X - num3, r.Y - num3, r.Width + 2f * num3, r.Height + 2f * num3), radius + MathF.Max(0f, num3), new Color4(color.R, color.G, color.B, alpha));
		}
	}

	public void Glyph(ID2D1DeviceContext ctx, string sf, float size, Vector2 centre, Color4 color)
	{
		Glyph? glyph = Icons.For(sf);
		if (!glyph.HasValue)
		{
			return;
		}
		Glyph valueOrDefault = glyph.GetValueOrDefault();
		using IDWriteTextFormat iDWriteTextFormat = fonts.IconFormat(size * 1.15f, valueOrDefault.Filled);
		iDWriteTextFormat.TextAlignment = TextAlignment.Center;
		iDWriteTextFormat.ParagraphAlignment = ParagraphAlignment.Center;
		float num = size * 3f;
		using IDWriteTextLayout textLayout = fonts.Layout(valueOrDefault.Text, iDWriteTextFormat, num, num);
		using ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(color);
		ctx.DrawTextLayout(centre - new Vector2(num / 2f, num / 2f), textLayout, defaultForegroundBrush);
	}

	public Vector2 Text(ID2D1DeviceContext ctx, string text, float size, Weight weight, Vector2 at, Color4 color, FontDesign design = FontDesign.Default, bool tabular = false, float tracking = 0f)
	{
		using IDWriteTextFormat format = fonts.Format(size, weight, design);
		using IDWriteTextLayout iDWriteTextLayout = fonts.Layout(text, format);
		if (tabular)
		{
			using IDWriteTypography iDWriteTypography = g.DWrite.CreateTypography();
			iDWriteTypography.AddFontFeature(new FontFeature
			{
				NameTag = FontFeatureTag.TabularFigures,
				Parameter = 1u
			});
			iDWriteTextLayout.SetTypography(iDWriteTypography, new TextRange(0u, (uint)text.Length));
		}
		if (tracking != 0f)
		{
			using IDWriteTextLayout1 iDWriteTextLayout2 = iDWriteTextLayout.QueryInterfaceOrNull<IDWriteTextLayout1>();
			iDWriteTextLayout2?.SetCharacterSpacing(0f, tracking, 0f, new TextRange(0u, (uint)text.Length));
		}
		using ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(color);
		ctx.DrawTextLayout(at, iDWriteTextLayout, defaultForegroundBrush);
		return new Vector2(iDWriteTextLayout.Metrics.WidthIncludingTrailingWhitespace, iDWriteTextLayout.Metrics.Height);
	}

	public Vector2 Measure(string text, float size, Weight weight, FontDesign design, float tracking)
	{
		using IDWriteTextFormat format = fonts.Format(size, weight, design);
		using IDWriteTextLayout iDWriteTextLayout = fonts.Layout(text, format);
		if (tracking != 0f)
		{
			using IDWriteTextLayout1 iDWriteTextLayout2 = iDWriteTextLayout.QueryInterfaceOrNull<IDWriteTextLayout1>();
			iDWriteTextLayout2?.SetCharacterSpacing(0f, tracking, 0f, new TextRange(0u, (uint)text.Length));
		}
		return new Vector2(iDWriteTextLayout.Metrics.WidthIncludingTrailingWhitespace, iDWriteTextLayout.Metrics.Height);
	}

	public static Color4 Hex(uint v, float a = 1f)
	{
		return new Color4((float)((v >> 16) & 0xFF) / 255f, (float)((v >> 8) & 0xFF) / 255f, (float)(v & 0xFF) / 255f, a);
	}
}
