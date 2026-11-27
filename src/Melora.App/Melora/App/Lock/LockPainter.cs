using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Melora.App.Desktop;
using Melora.Desktop;
using Melora.Lock;
using Melora.Rendering;
using Melora.Symbols;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Direct2D1.Effects;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Windows.UI.Composition;

namespace Melora.App.Lock;

internal sealed class LockPainter(Graphics g, Fonts fonts) : IDisposable
{
	private readonly ID2D1DeviceContext recorder = g.D2D.CreateDeviceContext(DeviceContextOptions.None);

	public Graphics G => g;

	public Fonts Fonts => fonts;

	public Compositor Compositor => g.Compositor;

	public static Color4 White(double a)
	{
		return new Color4(1f, 1f, 1f, (float)a);
	}

	public static Color4 Black(double a)
	{
		return new Color4(0f, 0f, 0f, (float)a);
	}

	public static Color4 Gray(double w, double a = 1.0)
	{
		return new Color4((float)w, (float)w, (float)w, (float)a);
	}

	public CompositionSurfaceBrush Brush(Vector2 dips, float scale, Action<ID2D1DeviceContext> draw)
	{
		Vector2 pixels = new Vector2(MathF.Max(1f, MathF.Ceiling(dips.X * scale)), MathF.Max(1f, MathF.Ceiling(dips.Y * scale)));
		CompositionDrawingSurface surface = g.Surface(pixels, delegate(ID2D1DeviceContext ctx)
		{
			ctx.Transform = Matrix3x2.CreateScale(scale) * ctx.Transform;
			ctx.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
			draw(ctx);
		}, "LockPainter");
		CompositionSurfaceBrush compositionSurfaceBrush = g.Compositor.CreateSurfaceBrush(surface);
		compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
		return compositionSurfaceBrush;
	}

	public ID2D1CommandList Record(Action<ID2D1DeviceContext> draw)
	{
		ID2D1CommandList iD2D1CommandList = recorder.CreateCommandList();
		recorder.Target = iD2D1CommandList;
		recorder.BeginDraw();
		recorder.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
		recorder.Transform = Matrix3x2.Identity;
		draw(recorder);
		recorder.EndDraw();
		recorder.Target = null;
		iD2D1CommandList.Close();
		return iD2D1CommandList;
	}

	public IDWriteTextLayout Layout(string text, float size, Weight weight, FontDesign design = FontDesign.Default, float maxWidth = 4000f, bool tabular = false, bool trim = false)
	{
		using IDWriteTextFormat iDWriteTextFormat = fonts.Format(size, weight, design);
		iDWriteTextFormat.WordWrapping = WordWrapping.NoWrap;
		IDWriteInlineObject iDWriteInlineObject = null;
		if (trim)
		{
			iDWriteInlineObject = g.DWrite.CreateEllipsisTrimmingSign(iDWriteTextFormat);
			iDWriteTextFormat.SetTrimming(new Trimming
			{
				Granularity = TrimmingGranularity.Character
			}, iDWriteInlineObject);
		}
		IDWriteTextLayout iDWriteTextLayout = fonts.Layout(text, iDWriteTextFormat, maxWidth, size * 3f);
		iDWriteInlineObject?.Dispose();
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
		return iDWriteTextLayout;
	}

	public static float Baseline(IDWriteTextLayout layout)
	{
		LineMetrics[] array = new LineMetrics[4];
		layout.GetLineMetrics(array, out var _);
		return array[0].Baseline;
	}

	public static float Width(IDWriteTextLayout layout)
	{
		return layout.Metrics.Width;
	}

	public static float Height(IDWriteTextLayout layout)
	{
		return layout.Metrics.Height;
	}

	public void Text(ID2D1DeviceContext ctx, IDWriteTextLayout layout, Vector2 topLeft, Color4 color)
	{
		using ID2D1SolidColorBrush defaultFillBrush = ctx.CreateSolidColorBrush(color);
		ctx.DrawTextLayout(topLeft, layout, defaultFillBrush, DrawTextOptions.EnableColorFont);
	}

	public void Glyph(ID2D1DeviceContext ctx, string sf, float size, Vector2 centre, Color4 color)
	{
		Glyph? glyph = Icons.For(sf);
		if (!glyph.HasValue)
		{
			return;
		}
		Glyph valueOrDefault = glyph.GetValueOrDefault();
		float num = size * 1.15f;
		using IDWriteTextFormat iDWriteTextFormat = fonts.IconFormat(num, valueOrDefault.Filled);
		iDWriteTextFormat.TextAlignment = TextAlignment.Center;
		iDWriteTextFormat.ParagraphAlignment = ParagraphAlignment.Center;
		float num2 = num * 2f;
		using IDWriteTextLayout textLayout = fonts.Layout(valueOrDefault.Text, iDWriteTextFormat, num2, num2);
		using ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(color);
		ctx.DrawTextLayout(centre - new Vector2(num2 / 2f, num2 / 2f), textLayout, defaultForegroundBrush);
	}

	public static float OutputGlyph(string symbol, float size)
	{
		if (!(symbol == "laptopcomputer"))
		{
			return size;
		}
		return size * 1.45f;
	}

	public ID2D1Bitmap1 Backdrop(Artwork? art, float w, float h, float scale, double blurRadius = 70.0, double saturation = 1.25, double placeholder = 0.16, bool frosted = false)
	{
		double num = Math.Max(0.0, blurRadius) / 2.0 * (double)scale;
		float x = LockBackdrops.Divisor(num);
		x = MathF.Max(x, MathF.Max(w, h) * scale / 4096f);
		int tw = Math.Max(8, (int)MathF.Ceiling(w * scale / x));
		int th = Math.Max(8, (int)MathF.Ceiling(h * scale / x));
		PixelFormat pixelFormat = new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
		ID2D1Bitmap1 iD2D1Bitmap = recorder.CreateBitmap(new SizeI(tw, th), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.Target));
		ID2D1Bitmap1 picture = ((art == null) ? null : ArtBitmap(recorder, art));
		ID2D1CommandList iD2D1CommandList = ((picture == null) ? null : Record(delegate(ID2D1DeviceContext c)
		{
			DrawFill(c, picture, art.Width, art.Height, new RectangleF(0f, 0f, tw, th));
		}));
		recorder.Target = iD2D1Bitmap;
		recorder.BeginDraw();
		recorder.Transform = Matrix3x2.Identity;
		recorder.Clear(Gray(placeholder));
		if (iD2D1CommandList != null && num > 0.01 && !frosted)
		{
			using GaussianBlur gaussianBlur = new GaussianBlur(recorder)
			{
				StandardDeviation = (float)(num / (double)x),
				BorderMode = BorderMode.Hard,
				Optimization = GaussianBlurOptimization.Quality
			};
			gaussianBlur.SetInput(0u, iD2D1CommandList, true);
			using Saturation saturation2 = new Saturation(recorder)
			{
				Value = (float)saturation
			};
			saturation2.SetInputEffect(0u, gaussianBlur);
			recorder.DrawImage(saturation2.Output, Vector2.Zero, null, InterpolationMode.Linear, CompositeMode.SourceOver);
		}
		else if (iD2D1CommandList != null)
		{
			using Saturation saturation3 = new Saturation(recorder)
			{
				Value = (float)saturation
			};
			saturation3.SetInput(0u, iD2D1CommandList, true);
			recorder.DrawImage(saturation3.Output, Vector2.Zero, null, InterpolationMode.Linear, CompositeMode.SourceOver);
		}
		recorder.EndDraw();
		recorder.Target = null;
		iD2D1CommandList?.Dispose();
		return iD2D1Bitmap;
	}

	public static void DrawFill(ID2D1DeviceContext ctx, ID2D1Bitmap1 bitmap, int width, int height, RectangleF rect, ID2D1Geometry? shape = null)
	{
		float num = MathF.Max(rect.Width / (float)width, rect.Height / (float)height);
		using ID2D1BitmapBrush1 iD2D1BitmapBrush = ctx.CreateBitmapBrush(bitmap, new BitmapBrushProperties1(ExtendMode.Clamp, ExtendMode.Clamp, InterpolationMode.HighQualityCubic));
		iD2D1BitmapBrush.Transform = Matrix3x2.CreateScale(num) * Matrix3x2.CreateTranslation(rect.X + (rect.Width - (float)width * num) / 2f, rect.Y + (rect.Height - (float)height * num) / 2f);
		if (shape != null)
		{
			ctx.FillGeometry(shape, iD2D1BitmapBrush);
		}
		else
		{
			ctx.FillRectangle(rect, iD2D1BitmapBrush);
		}
	}

	public static ID2D1Bitmap1 ArtBitmap(ID2D1DeviceContext ctx, Artwork art)
	{
		return CoverBitmaps.For(ctx, art);
	}

	public static void DrawBackdrop(ID2D1DeviceContext ctx, ID2D1Bitmap1? backdrop, float w, float h, double darken, Color4? flat = null)
	{
		if (backdrop != null)
		{
			ctx.DrawBitmap(backdrop, new RectangleF(0f, 0f, w, h), 1f, InterpolationMode.Linear, null, null);
		}
		else
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(flat ?? Gray(0.16));
			ctx.FillRectangle(new RectangleF(0f, 0f, w, h), brush);
		}
		DrawFilm(ctx, w, h, darken);
	}

	public static void DrawFilm(ID2D1DeviceContext ctx, float w, float h, double darken)
	{
		if (darken > 0.0)
		{
			using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(Black(darken)))
			{
				ctx.FillRectangle(new RectangleF(0f, 0f, w, h), brush);
			}
		}
	}

	public SpriteVisual? Frost(Vector2 size, double radius)
	{
		if (!(radius <= 0.01))
		{
			CompositionEffectFactory compositionEffectFactory = FrostEffect.Adjustable(g.Compositor);
			if ((object)compositionEffectFactory != null)
			{
				CompositionEffectBrush compositionEffectBrush = compositionEffectFactory.CreateBrush();
				compositionEffectBrush.SetSourceParameter("backdrop", g.Compositor.CreateBackdropBrush());
				compositionEffectBrush.Properties.InsertScalar("Frost.BlurAmount", (float)(radius / 2.0));
				SpriteVisual spriteVisual = g.Compositor.CreateSpriteVisual();
				spriteVisual.Size = size;
				spriteVisual.Brush = compositionEffectBrush;
				return spriteVisual;
			}
		}
		return null;
	}

	public bool Frosts(double radius)
	{
		if (radius > 0.01)
		{
			return FrostEffect.Adjustable(g.Compositor) != null;
		}
		return false;
	}

	public static (FontDesign design, Weight weight, float size) Face(LockTypeface f, double size)
	{
		return (design: f.Design switch
		{
			"Rounded" => FontDesign.Rounded, 
			"Serif" => FontDesign.Serif, 
			"Monospaced" => FontDesign.Monospaced, 
			"Compressed" => FontDesign.Compressed, 
			_ => FontDesign.Default, 
		}, weight: (Weight)f.Weight, size: (float)(size * f.SizeFactor));
	}

	public void LockFace(ID2D1DeviceContext ctx, float width, DateTime now, LockClockFont font, bool glass, bool dark, float yOffset = 0f, double clockSize = 1.0)
	{
		if (LockClockFonts.Weekday(font))
		{
			WeekdayFace(ctx, width, now, glass, dark, yOffset, clockSize);
			return;
		}
		LockClockPlace lockClockPlace = Melora.Lock.LockFace.At(clockSize);
		(FontDesign design, Weight weight, float size) tuple = Face(LockClockFonts.DateFace(font), lockClockPlace.DateSize);
		FontDesign item = tuple.design;
		Weight item2 = tuple.weight;
		float item3 = tuple.size;
		(FontDesign design, Weight weight, float size) tuple2 = Face(LockClockFonts.Face(font), lockClockPlace.TimeSize);
		FontDesign item4 = tuple2.design;
		Weight item5 = tuple2.weight;
		float item6 = tuple2.size;
		string text = LockText.Date(now);
		string text2 = LockText.Time(now);
		if (glass && !dark)
		{
			GlassLine(ctx, text, item3, item2, item, width, (float)lockClockPlace.DateBaseline + yOffset, (float)(0.9 * lockClockPlace.Size), 0.32);
			GlassLine(ctx, text2, item6, item5, item4, width, (float)lockClockPlace.TimeBaseline + yOffset, (float)(lockClockPlace.TimeSize * 0.012), 0.16);
		}
		else
		{
			PlainLine(ctx, text, item3, item2, item, width, (float)lockClockPlace.DateBaseline + yOffset, 0.7, dark);
			PlainLine(ctx, text2, item6, item5, item4, width, (float)lockClockPlace.TimeBaseline + yOffset, 0.8, dark);
		}
	}

	private void PlainLine(ID2D1DeviceContext ctx, string text, float size, Weight weight, FontDesign design, float width, float baseline, double opacity, bool dark)
	{
		using IDWriteTextLayout layout = Layout(text, size, weight, design);
		Vector2 topLeft = new Vector2((width - Width(layout)) / 2f, baseline - Baseline(layout));
		if (dark)
		{
			Text(ctx, layout, topLeft, Black(opacity));
			return;
		}
		PrimitiveBlend primitiveBlend = ctx.PrimitiveBlend;
		ctx.PrimitiveBlend = PrimitiveBlend.Add;
		Text(ctx, layout, topLeft, White(opacity));
		ctx.PrimitiveBlend = primitiveBlend;
	}

	private void GlassLine(ID2D1DeviceContext ctx, string text, float size, Weight weight, FontDesign design, float width, float baseline, float rim, double fill)
	{
		IDWriteTextLayout layout = Layout(text, size, weight, design);
		try
		{
			Vector2 at = new Vector2((width - Width(layout)) / 2f, baseline - Baseline(layout));
			Glass(ctx, delegate(ID2D1DeviceContext c, Vector2 shift, Color4 colour)
			{
				Text(c, layout, at + shift, colour);
			}, rim, fill);
		}
		finally
		{
			if ((object)layout != null)
			{
				((IDisposable)layout).Dispose();
			}
		}
	}

	private void Glass(ID2D1DeviceContext ctx, Action<ID2D1DeviceContext, Vector2, Color4> draw, float rim, double fill)
	{
		draw(ctx, Vector2.Zero, White(fill));
		Edge(ctx, draw, new Vector2(rim * 0.4f, rim), 0.9);
		Edge(ctx, draw, new Vector2((0f - rim) * 0.4f, 0f - rim), 0.3);
	}

	private void Edge(ID2D1DeviceContext ctx, Action<ID2D1DeviceContext, Vector2, Color4> draw, Vector2 shift, double opacity)
	{
		using ID2D1CommandList input = Record(delegate(ID2D1DeviceContext c)
		{
			draw(c, Vector2.Zero, White(opacity));
		});
		using ID2D1CommandList input2 = Record(delegate(ID2D1DeviceContext c)
		{
			draw(c, shift, White(1.0));
		});
		using Composite composite = new Composite(ctx)
		{
			Mode = CompositeMode.DestinationOut
		};
		composite.SetInput(0u, input, true);
		composite.SetInput(1u, input2, true);
		ctx.DrawImage(composite.Output, Vector2.Zero, null, InterpolationMode.Linear, CompositeMode.SourceOver);
	}

	private void WeekdayFace(ID2D1DeviceContext ctx, float width, DateTime now, bool glass, bool dark, float yOffset, double clockSize)
	{
		WeekdayLines weekdayLines = Melora.Lock.LockFace.Weekday(width, clockSize);
		string word = ClockText.Day(now);
		string text = ClockText.Date(now);
		string text2 = ClockText.TimeLine(now, CultureInfo.CurrentCulture);
		double num = ClockPieces.Letters.Width(word, ClockPieces.OtherWidth);
		float num2 = (float)weekdayLines.Cap;
		float num3 = (float)(num * (double)num2);
		ID2D1PathGeometry shape = ClockPieces.Shape(at: new Vector2((width - num3) / 2f, (float)weekdayLines.DayBaseline + yOffset - num2), factory: ctx.Factory, word: word, cap: num2);
		IDWriteTextLayout dateLine;
		IDWriteTextLayout timeLine;
		Vector2 dateAt;
		Vector2 timeAt;
		try
		{
			dateLine = SmallLine(text, weekdayLines.DateCap, Weight.Semibold, 0.08);
			try
			{
				timeLine = SmallLine(text2, weekdayLines.TimeCap, Weight.Medium, 0.12);
				try
				{
					dateAt = new Vector2((width - Width(dateLine)) / 2f, (float)weekdayLines.DateBaseline + yOffset - Baseline(dateLine));
					timeAt = new Vector2((width - Width(timeLine)) / 2f, (float)weekdayLines.TimeBaseline + yOffset - Baseline(timeLine));
					if (glass && !dark)
					{
						Glass(ctx, Day, num2 * 0.02f, 0.16);
						Glass(ctx, Lines, (float)(0.9 * weekdayLines.DateCap / 20.294), 0.32);
						return;
					}
					if (dark)
					{
						Day(ctx, Vector2.Zero, Black(0.8));
						Lines(ctx, Vector2.Zero, Black(0.7));
						return;
					}
					PrimitiveBlend primitiveBlend = ctx.PrimitiveBlend;
					ctx.PrimitiveBlend = PrimitiveBlend.Add;
					Day(ctx, Vector2.Zero, White(0.8));
					Lines(ctx, Vector2.Zero, White(0.7));
					ctx.PrimitiveBlend = primitiveBlend;
				}
				finally
				{
					if ((object)timeLine != null)
					{
						((IDisposable)timeLine).Dispose();
					}
				}
			}
			finally
			{
				if ((object)dateLine != null)
				{
					((IDisposable)dateLine).Dispose();
				}
			}
		}
		finally
		{
			if ((object)shape != null)
			{
				((IDisposable)shape).Dispose();
			}
		}
		void Day(ID2D1DeviceContext c, Vector2 shift, Color4 colour)
		{
			using ID2D1SolidColorBrush brush = c.CreateSolidColorBrush(colour);
			Matrix3x2 transform = c.Transform;
			c.Transform = Matrix3x2.CreateTranslation(shift) * transform;
			c.FillGeometry(shape, brush);
			c.Transform = transform;
		}
		void Lines(ID2D1DeviceContext c, Vector2 shift, Color4 colour)
		{
			Text(c, dateLine, dateAt + shift, colour);
			Text(c, timeLine, timeAt + shift, colour);
		}
	}

	private IDWriteTextLayout SmallLine(string text, double cap, Weight weight, double spacing)
	{
		return ClockPieces.TextLayout(this, text, (float)(cap / 0.7), weight, spacing);
	}

	public ID2D1RoundedRectangleGeometry Rounded(RectangleF r, float radius)
	{
		return g.D2D.Factory.CreateRoundedRectangleGeometry(new RoundedRectangle
		{
			Rect = r,
			RadiusX = radius,
			RadiusY = radius
		});
	}

	public static RectangleF Inset(RectangleF r, float by)
	{
		return new RectangleF(r.X + by, r.Y + by, r.Width - 2f * by, r.Height - 2f * by);
	}

	public void Blurred(ID2D1DeviceContext ctx, double radius, Action<ID2D1DeviceContext> draw)
	{
		using ID2D1CommandList input = Record(draw);
		using GaussianBlur gaussianBlur = new GaussianBlur(ctx)
		{
			StandardDeviation = (float)(radius / 2.0),
			BorderMode = BorderMode.Soft
		};
		gaussianBlur.SetInput(0u, input, true);
		ctx.DrawImage(gaussianBlur.Output, Vector2.Zero, null, InterpolationMode.Linear, CompositeMode.SourceOver);
	}

	public void Shadow(ID2D1DeviceContext ctx, double radius, float y, double opacity, Action<ID2D1DeviceContext> draw, bool andDrawing = true)
	{
		using ID2D1CommandList iD2D1CommandList = Record(draw);
		using Shadow shadow = new Shadow(ctx)
		{
			BlurStandardDeviation = (float)(radius / 2.0),
			Color = new Vector4(0f, 0f, 0f, (float)opacity)
		};
		shadow.SetInput(0u, iD2D1CommandList, true);
		ctx.DrawImage(shadow.Output, new Vector2(0f, y), null, InterpolationMode.Linear, CompositeMode.SourceOver);
		if (andDrawing)
		{
			ctx.DrawImage(iD2D1CommandList, Vector2.Zero, null, InterpolationMode.Linear, CompositeMode.SourceOver);
		}
	}

	public static void Angular(ID2D1DeviceContext ctx, Vector2 c, float outer, double startDegrees, (double at, double alpha)[] stops)
	{
		ID2D1Factory factory = ctx.Factory;
		for (int i = 0; i < 360; i++)
		{
			double num = ((double)i + 0.5) / 360.0;
			double num2 = 0.0;
			for (int j = 0; j < stops.Length - 1; j++)
			{
				if (num >= stops[j].at && num <= stops[j + 1].at)
				{
					num2 = stops[j].alpha + (stops[j + 1].alpha - stops[j].alpha) * (num - stops[j].at) / Math.Max(1E-09, stops[j + 1].at - stops[j].at);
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
				iD2D1GeometrySink.BeginFigure(c, FigureBegin.Filled);
				iD2D1GeometrySink.AddLine(P(a));
				iD2D1GeometrySink.AddLine(P(a2));
				iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
				iD2D1GeometrySink.Close();
			}
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(White(num2));
			ctx.FillGeometry(iD2D1PathGeometry, brush);
		}
		Vector2 P(double num3)
		{
			return new Vector2(c.X + outer * (float)Math.Cos(num3), c.Y + outer * (float)Math.Sin(num3));
		}
	}

	public static ID2D1LinearGradientBrush UnitGradient(ID2D1DeviceContext ctx, RectangleF r, Vector2 from, Vector2 to, params (float at, Color4 color)[] stops)
	{
		using ID2D1GradientStopCollection gradientStopCollection = ctx.CreateGradientStopCollection(stops.Select(((float at, Color4 color) s) => new GradientStop(s.at, in s.color)).ToArray());
		ID2D1LinearGradientBrush iD2D1LinearGradientBrush = ctx.CreateLinearGradientBrush(new LinearGradientBrushProperties(in from, in to), gradientStopCollection);
		iD2D1LinearGradientBrush.Transform = Matrix3x2.CreateScale(r.Width, r.Height) * Matrix3x2.CreateTranslation(r.X, r.Y);
		return iD2D1LinearGradientBrush;
	}

	public void CardGlass(ID2D1DeviceContext ctx, RectangleF r, float corner, float u, string style)
	{
		ID2D1RoundedRectangleGeometry shape = Rounded(r, corner);
		try
		{
			if (!(style == "frosted"))
			{
				if (style == "dark")
				{
					Fill(Black(0.3));
					Fill(Black(0.32));
				}
				else
				{
					Fill(White(0.015));
					Fill(Black(0.03));
				}
			}
			else
			{
				Fill(White(0.1));
				Fill(White(0.08));
			}
			bool flag = style == "dark";
			bool flag2 = ((style == "frosted" || style == "dark") ? true : false);
			bool liquid = !flag2;
			using (ID2D1LinearGradientBrush brush = UnitGradient(ctx, r, Vector2.Zero, Vector2.One, (0f, White(flag ? 0.05 : 0.09)), (0.3f, White(0.02)), (0.5f, White(0.0))))
			{
				ctx.FillGeometry(shape, brush);
			}
			ClipTo(ctx, shape, delegate
			{
				Blurred(ctx, 3f * u, delegate(ID2D1DeviceContext c)
				{
					using ID2D1SolidColorBrush brush3 = c.CreateSolidColorBrush(White(liquid ? 0.06 : 0.07));
					c.DrawRoundedRectangle(new RoundedRectangle
					{
						Rect = Inset(r, 2f * u),
						RadiusX = corner - 2f * u,
						RadiusY = corner - 2f * u
					}, brush3, 4f * u);
				});
			});
			if (!flag)
			{
				ClipTo(ctx, shape, delegate
				{
					Blurred(ctx, 1.2 * (double)u, delegate(ID2D1DeviceContext c)
					{
						using ID2D1LinearGradientBrush brush3 = UnitGradient(c, r, new Vector2(0f, 0f), new Vector2(0f, 1f), (0f, Black(0.0)), (0.5f, Black(0.0)), (1f, Black(0.12)));
						c.DrawRoundedRectangle(new RoundedRectangle
						{
							Rect = Inset(r, 1.25f * u),
							RadiusX = corner - 1.25f * u,
							RadiusY = corner - 1.25f * u
						}, brush3, 2.5f * u);
					});
				});
			}
			float num = MathF.Max(0.5f, 0.6f * u);
			using (ID2D1LinearGradientBrush brush2 = UnitGradient(ctx, r, new Vector2(0f, 0f), new Vector2(0f, 1f), (0f, White(0.6)), (0.45f, White(0.18)), (1f, White(0.3))))
			{
				ctx.DrawRoundedRectangle(new RoundedRectangle
				{
					Rect = Inset(r, num / 2f),
					RadiusX = corner - num / 2f,
					RadiusY = corner - num / 2f
				}, brush2, num);
			}
			float num2 = MathF.Max(0.8f, 1.1f * u);
			Vector2 centre = new Vector2(r.X + r.Width / 2f, r.Y + r.Height / 2f);
			float reach = MathF.Max(r.Width, r.Height);
			ID2D1PathGeometry band = g.D2D.Factory.CreatePathGeometry();
			try
			{
				using (ID2D1GeometrySink iD2D1GeometrySink = band.Open())
				{
					using ID2D1RoundedRectangleGeometry iD2D1RoundedRectangleGeometry = Rounded(r, corner);
					using ID2D1RoundedRectangleGeometry inputGeometry = Rounded(Inset(r, num2), corner - num2);
					iD2D1RoundedRectangleGeometry.CombineWithGeometry(inputGeometry, CombineMode.Exclude, null, 0.05f, iD2D1GeometrySink);
					iD2D1GeometrySink.Close();
				}
				using ID2D1CommandList input = Record(delegate(ID2D1DeviceContext c)
				{
					ClipTo(c, band, delegate
					{
						Angular(c, centre, reach, 0.0, new(double, double)[8]
						{
							(0.0, 0.0),
							(0.1, 0.5),
							(0.22, 0.0),
							(0.5, 0.0),
							(0.62, 0.85),
							(0.72, 0.35),
							(0.82, 0.0),
							(1.0, 0.0)
						});
					});
				});
				using GaussianBlur gaussianBlur = new GaussianBlur(ctx)
				{
					StandardDeviation = 0.2f * u,
					BorderMode = BorderMode.Soft
				};
				gaussianBlur.SetInput(0u, input, true);
				using Opacity opacity = new Opacity(ctx)
				{
					Value = (flag ? 0.6f : 1f)
				};
				opacity.SetInputEffect(0u, gaussianBlur);
				ctx.DrawImage(opacity.Output, Vector2.Zero, null, InterpolationMode.Linear, CompositeMode.SourceOver);
			}
			finally
			{
				if ((object)band != null)
				{
					((IDisposable)band).Dispose();
				}
			}
		}
		finally
		{
			if ((object)shape != null)
			{
				((IDisposable)shape).Dispose();
			}
		}
		void Fill(Color4 c)
		{
			using ID2D1SolidColorBrush brush3 = ctx.CreateSolidColorBrush(c);
			ctx.FillGeometry(shape, brush3);
		}
	}

	public byte[] Snapshot(int pw, int ph, Action<ID2D1DeviceContext> draw)
	{
		PixelFormat pixelFormat = new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
		using ID2D1Bitmap1 iD2D1Bitmap = recorder.CreateBitmap(new SizeI(pw, ph), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.Target));
		recorder.Target = iD2D1Bitmap;
		recorder.BeginDraw();
		recorder.Transform = Matrix3x2.Identity;
		recorder.Clear(Black(0.0));
		draw(recorder);
		recorder.EndDraw();
		recorder.Target = null;
		using ID2D1Bitmap1 iD2D1Bitmap2 = recorder.CreateBitmap(new SizeI(pw, ph), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.CannotDraw | BitmapOptions.CpuRead));
		iD2D1Bitmap2.CopyFromBitmap(iD2D1Bitmap);
		MappedRectangle mappedRectangle = iD2D1Bitmap2.Map(MapOptions.Read);
		try
		{
			byte[] array = new byte[pw * ph * 4];
			for (int i = 0; i < ph; i++)
			{
				Marshal.Copy(mappedRectangle.Bits + i * (int)mappedRectangle.Pitch, array, i * pw * 4, pw * 4);
			}
			return array;
		}
		finally
		{
			iD2D1Bitmap2.Unmap();
		}
	}

	public static void ClipTo(ID2D1DeviceContext ctx, ID2D1Geometry shape, Action draw)
	{
		ctx.PushLayer(new LayerParameters1
		{
			ContentBounds = new RectangleF(-100000f, -100000f, 200000f, 200000f),
			GeometricMask = shape,
			MaskAntialiasMode = AntialiasMode.PerPrimitive,
			MaskTransform = Matrix3x2.Identity,
			Opacity = 1f
		}, null);
		draw();
		ctx.PopLayer();
	}

	public void Dispose()
	{
		recorder.Dispose();
	}
}
