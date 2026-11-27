using System;
using System.Drawing;
using System.Linq;
using System.Numerics;
using Melora.Desktop;
using Vortice;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Direct2D1.Effects;
using Vortice.DirectWrite;
using Vortice.Mathematics;

namespace Melora.Rendering.Desktop;

internal static class Draw
{
	private static byte[]? grainTile;

	public static Color4 W(double white, double alpha = 1.0)
	{
		return new Color4((float)white, (float)white, (float)white, (float)alpha);
	}

	public static Color4 C(Rgb c, double alpha = 1.0)
	{
		return new Color4((float)c.R, (float)c.G, (float)c.B, (float)alpha);
	}

	public static Color4 C(double r, double g, double b, double a = 1.0)
	{
		return new Color4((float)r, (float)g, (float)b, (float)a);
	}

	public static RectangleF R(double x, double y, double w, double h)
	{
		return new RectangleF((float)x, (float)y, (float)w, (float)h);
	}

	public static ID2D1GradientStopCollection Stops(ID2D1DeviceContext ctx, params (double at, Color4 c)[] stops)
	{
		return ctx.CreateGradientStopCollection(stops.Select(((double at, Color4 c) s) => new GradientStop((float)s.at, in s.c)).ToArray());
	}

	public static ID2D1GradientStopCollection Even(ID2D1DeviceContext ctx, params Color4[] colors)
	{
		return Stops(ctx, colors.Select((Color4 c, int i) => ((double)i / (double)Math.Max(1, colors.Length - 1), c: c)).ToArray());
	}

	public static ID2D1LinearGradientBrush Linear(ID2D1DeviceContext ctx, Vector2 from, Vector2 to, ID2D1GradientStopCollection stops)
	{
		return ctx.CreateLinearGradientBrush(new LinearGradientBrushProperties(in from, in to), stops);
	}

	public static ID2D1LinearGradientBrush Diagonal(ID2D1DeviceContext ctx, RectangleF r, params Color4[] colors)
	{
		using ID2D1GradientStopCollection stops = Even(ctx, colors);
		return Linear(ctx, new Vector2(r.Left, r.Top), new Vector2(r.Right, r.Bottom), stops);
	}

	public static ID2D1LinearGradientBrush Across(ID2D1DeviceContext ctx, RectangleF r, params Color4[] colors)
	{
		using ID2D1GradientStopCollection stops = Even(ctx, colors);
		return Linear(ctx, new Vector2(r.Left, r.Top), new Vector2(r.Right, r.Top), stops);
	}

	public static ID2D1RadialGradientBrush Radial(ID2D1DeviceContext ctx, Vector2 centre, double radius, params (double at, Color4 c)[] stops)
	{
		using ID2D1GradientStopCollection gradientStopCollection = Stops(ctx, stops);
		return ctx.CreateRadialGradientBrush(new RadialGradientBrushProperties(in centre, Vector2.Zero, (float)radius, (float)radius), gradientStopCollection);
	}

	public static ID2D1RadialGradientBrush RadialFrom(ID2D1DeviceContext ctx, Vector2 centre, double start, double end, Color4 inner, Color4 outer)
	{
		double item = ((end <= 0.0) ? 0.0 : (start / end));
		return Radial(ctx, centre, end, (0.0, inner), (item, inner), (1.0, outer));
	}

	public static RoundedRectangle Round(RectangleF r, double radius)
	{
		return new RoundedRectangle(r, (float)radius, (float)radius);
	}

	public static void FillRound(ID2D1DeviceContext ctx, RectangleF r, double radius, ID2D1Brush brush)
	{
		ctx.FillRoundedRectangle(Round(r, radius), brush);
	}

	public static void BorderRound(ID2D1DeviceContext ctx, RectangleF r, double radius, ID2D1Brush brush, double width)
	{
		float num = (float)width / 2f;
		RectangleF r2 = new RectangleF(r.X + num, r.Y + num, r.Width - 2f * num, r.Height - 2f * num);
		ctx.DrawRoundedRectangle(Round(r2, Math.Max(0.0, radius - (double)num)), brush, (float)width);
	}

	public static void FillCircle(ID2D1DeviceContext ctx, Vector2 c, double r, ID2D1Brush brush)
	{
		ctx.FillEllipse(new Ellipse(in c, (float)r, (float)r), brush);
	}

	public static void BorderCircle(ID2D1DeviceContext ctx, Vector2 c, double r, ID2D1Brush brush, double width)
	{
		ctx.DrawEllipse(new Ellipse(in c, (float)(r - width / 2.0), (float)(r - width / 2.0)), brush, (float)width);
	}

	public static void Solid(ID2D1DeviceContext ctx, Color4 c, Action<ID2D1Brush> use)
	{
		using ID2D1SolidColorBrush obj = ctx.CreateSolidColorBrush(c);
		use(obj);
	}

	public static ID2D1CommandList Record(ID2D1DeviceContext ctx, Action<ID2D1DeviceContext> draw)
	{
		ID2D1CommandList iD2D1CommandList = ctx.CreateCommandList();
		ID2D1Image target = ctx.Target;
		Matrix3x2 transform = ctx.Transform;
		ctx.Target = iD2D1CommandList;
		ctx.Transform = Matrix3x2.Identity;
		draw(ctx);
		ctx.Target = target;
		ctx.Transform = transform;
		target?.Dispose();
		iD2D1CommandList.Close();
		return iD2D1CommandList;
	}

	public static void WithShadow(ID2D1DeviceContext ctx, Color4 colour, double radius, double x, double y, Action<ID2D1DeviceContext> draw)
	{
		using (ID2D1CommandList content = Record(ctx, draw))
		{
			Shadow(ctx, content, colour, radius, x, y);
		}
		using ID2D1CommandList image = Record(ctx, draw);
		ctx.DrawImage(image);
	}

	public static void Shadow(ID2D1DeviceContext ctx, ID2D1Image content, Color4 colour, double radius, double x, double y)
	{
		using Shadow shadow = new Shadow(ctx);
		shadow.SetInput(0u, content, true);
		shadow.BlurStandardDeviation = (float)Math.Max(0.01, radius / 2.0);
		shadow.Optimization = ShadowOptimization.Quality;
		shadow.Color = new Vector4(colour.R, colour.G, colour.B, colour.A);
		using ID2D1Image image = shadow.Output;
		ctx.DrawImage(image, new Vector2((float)x, (float)y));
	}

	public static void Blurred(ID2D1DeviceContext ctx, double radius, bool opaque, Action<ID2D1DeviceContext> draw, RectangleF? clip = null)
	{
		using ID2D1CommandList input = Record(ctx, draw);
		using GaussianBlur gaussianBlur = new GaussianBlur(ctx);
		gaussianBlur.SetInput(0u, input, true);
		gaussianBlur.StandardDeviation = (float)Math.Max(0.01, radius / 2.0);
		gaussianBlur.Optimization = GaussianBlurOptimization.Quality;
		gaussianBlur.BorderMode = (opaque ? BorderMode.Hard : BorderMode.Soft);
		gaussianBlur.Optimization = GaussianBlurOptimization.Quality;
		using ID2D1Image image = gaussianBlur.Output;
		if (clip.HasValue)
		{
			ctx.PushAxisAlignedClip(clip.GetValueOrDefault(), AntialiasMode.Aliased);
		}
		ctx.DrawImage(image);
		if (clip.HasValue)
		{
			ctx.PopAxisAlignedClip();
		}
	}

	public static void Clipped(ID2D1DeviceContext ctx, ID2D1Geometry shape, Action draw)
	{
		LayerParameters1 layerParameters = new LayerParameters1
		{
			ContentBounds = new RawRectF(-1000000f, -1000000f, 1000000f, 1000000f),
			GeometricMask = shape,
			MaskAntialiasMode = AntialiasMode.PerPrimitive,
			MaskTransform = Matrix3x2.Identity,
			Opacity = 1f,
			LayerOptions = LayerOptions1.None
		};
		ctx.PushLayer(layerParameters, null);
		draw();
		ctx.PopLayer();
	}

	public unsafe static ID2D1Bitmap1 Bitmap(ID2D1DeviceContext ctx, byte[] bgra, int width, int height, float dpi = 96f)
	{
		PixelFormat pixelFormat = new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
		fixed (byte* sourceData = bgra)
		{
			return ctx.CreateBitmap(new SizeI(width, height), (nint)sourceData, (uint)(width * 4), new BitmapProperties1(pixelFormat, dpi, dpi, BitmapOptions.None));
		}
	}

	public static ID2D1Geometry Circle(ID2D1DeviceContext ctx, Vector2 c, double r)
	{
		return ctx.Factory.CreateEllipseGeometry(new Ellipse(in c, (float)r, (float)r));
	}

	public static ID2D1Geometry RoundRect(ID2D1DeviceContext ctx, RectangleF r, double radius)
	{
		return ctx.Factory.CreateRoundedRectangleGeometry(Round(r, radius));
	}

	public static ID2D1Geometry Ring(ID2D1DeviceContext ctx, Vector2 c, double outer, double inner)
	{
		using ID2D1Geometry iD2D1Geometry = Circle(ctx, c, outer);
		using ID2D1Geometry iD2D1Geometry2 = Circle(ctx, c, inner);
		return ctx.Factory.CreateGeometryGroup(FillMode.Alternate, new ID2D1Geometry[2] { iD2D1Geometry, iD2D1Geometry2 });
	}

	public static void Conic(ID2D1DeviceContext ctx, Vector2 centre, double radius, double startDegrees, (double at, Color4 c)[] stops, bool add = false)
	{
		using ID2D1Geometry shape = Circle(ctx, centre, radius);
		Clipped(ctx, shape, delegate
		{
			AntialiasMode antialiasMode = ctx.AntialiasMode;
			PrimitiveBlend primitiveBlend = ctx.PrimitiveBlend;
			ctx.AntialiasMode = AntialiasMode.Aliased;
			if (add)
			{
				ctx.PrimitiveBlend = PrimitiveBlend.Add;
			}
			double num = radius * 1.05;
			using ID2D1SolidColorBrush iD2D1SolidColorBrush = ctx.CreateSolidColorBrush(W(0.0));
			for (int i = 0; i < 720; i++)
			{
				double t = ((double)i + 0.5) / 720.0;
				Color4 color = At(stops, t);
				if (!(color.A <= 0.001f))
				{
					iD2D1SolidColorBrush.Color = color;
					double num2 = (startDegrees + 360.0 * (double)i / 720.0) * Math.PI / 180.0;
					double num3 = (startDegrees + 360.0 * ((double)i + 1.02) / 720.0) * Math.PI / 180.0;
					using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
					using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
					{
						iD2D1GeometrySink.BeginFigure(centre, FigureBegin.Filled);
						iD2D1GeometrySink.AddLine(centre + new Vector2((float)(num * Math.Cos(num2)), (float)(num * Math.Sin(num2))));
						iD2D1GeometrySink.AddLine(centre + new Vector2((float)(num * Math.Cos(num3)), (float)(num * Math.Sin(num3))));
						iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
						iD2D1GeometrySink.Close();
					}
					ctx.FillGeometry(iD2D1PathGeometry, iD2D1SolidColorBrush);
				}
			}
			ctx.AntialiasMode = antialiasMode;
			ctx.PrimitiveBlend = primitiveBlend;
		});
	}

	private static Color4 At((double at, Color4 c)[] stops, double t)
	{
		if (t <= stops[0].at)
		{
			return stops[0].c;
		}
		for (int i = 1; i < stops.Length; i++)
		{
			if (!(t > stops[i].at))
			{
				double num = (t - stops[i - 1].at) / Math.Max(1E-09, stops[i].at - stops[i - 1].at);
				Color4 item = stops[i - 1].c;
				Color4 item2 = stops[i].c;
				return new Color4(item.R + (item2.R - item.R) * (float)num, item.G + (item2.G - item.G) * (float)num, item.B + (item2.B - item.B) * (float)num, item.A + (item2.A - item.A) * (float)num);
			}
		}
		return stops[^1].c;
	}

	private static byte[] GrainTile()
	{
		if (grainTile != null)
		{
			return grainTile;
		}
		byte[] array = new byte[147456];
		uint num = 2654435769u;
		for (int i = 0; i < 36864; i++)
		{
			num ^= num << 13;
			num ^= num >> 17;
			num ^= num << 5;
			byte b = (byte)num;
			array[i * 4] = (array[i * 4 + 1] = (array[i * 4 + 2] = b));
			array[i * 4 + 3] = byte.MaxValue;
		}
		return grainTile = array;
	}

	public static void Dither(ID2D1DeviceContext ctx, RectangleF rect, double most)
	{
		byte[] array = GrainTile();
		byte[] array2 = new byte[147456];
		for (int i = 0; i < 36864; i++)
		{
			array2[i * 4 + 3] = (byte)Math.Round((double)(int)array[i * 4] / 255.0 * most * 255.0);
		}
		using ID2D1Bitmap1 bitmap = Bitmap(ctx, array2, 192, 192, ctx.Dpi.Width);
		using ID2D1BitmapBrush1 brush = ctx.CreateBitmapBrush(bitmap, new BitmapBrushProperties1
		{
			ExtendModeX = ExtendMode.Wrap,
			ExtendModeY = ExtendMode.Wrap,
			InterpolationMode = InterpolationMode.NearestNeighbor
		});
		ctx.FillRectangle(rect, brush);
	}

	public static void Grain(ID2D1DeviceContext ctx, ID2D1Image backdrop, ID2D1Geometry shape, double opacity)
	{
		using ID2D1Bitmap1 bitmap = Bitmap(ctx, GrainTile(), 192, 192, 192f);
		ID2D1BitmapBrush1 brush = ctx.CreateBitmapBrush(bitmap, new BitmapBrushProperties1
		{
			ExtendModeX = ExtendMode.Wrap,
			ExtendModeY = ExtendMode.Wrap,
			InterpolationMode = InterpolationMode.Linear
		});
		try
		{
			RawRectF bounds = shape.GetBounds();
			using ID2D1CommandList input = Record(ctx, delegate(ID2D1DeviceContext c)
			{
				c.FillRectangle(new RectangleF(bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top), brush);
			});
			using Vortice.Direct2D1.Effects.Blend blend = new Vortice.Direct2D1.Effects.Blend(ctx);
			blend.Mode = BlendMode.Overlay;
			blend.SetInput(0u, backdrop, true);
			blend.SetInput(1u, input, true);
			ArithmeticComposite mix = new ArithmeticComposite(ctx);
			try
			{
				mix.Coefficients = new Vector4(0f, (float)(1.0 - opacity), (float)opacity, 0f);
				mix.SetInput(0u, backdrop, true);
				using (ID2D1Image input2 = blend.Output)
				{
					mix.SetInput(1u, input2, true);
				}
				Clipped(ctx, shape, delegate
				{
					using ID2D1Image image = mix.Output;
					ctx.DrawImage(image, InterpolationMode.Linear, CompositeMode.SourceCopy);
				});
			}
			finally
			{
				if ((object)mix != null)
				{
					((IDisposable)mix).Dispose();
				}
			}
		}
		finally
		{
			if ((object)brush != null)
			{
				((IDisposable)brush).Dispose();
			}
		}
	}

	public static void Grained(ID2D1DeviceContext ctx, ID2D1Geometry shape, double opacity, Action<ID2D1DeviceContext> draw)
	{
		using (ID2D1CommandList image = Record(ctx, draw))
		{
			ctx.DrawImage(image);
		}
		using ID2D1CommandList backdrop = Record(ctx, draw);
		Grain(ctx, backdrop, shape, opacity);
	}

	public static IDWriteTextLayout Text(Fonts fonts, IDWriteFactory dwrite, string text, double size, Weight weight, double maxWidth, TextAlignment align = TextAlignment.Leading, bool tabular = false)
	{
		using IDWriteTextFormat iDWriteTextFormat = fonts.Format((float)size, weight);
		iDWriteTextFormat.WordWrapping = WordWrapping.NoWrap;
		iDWriteTextFormat.TextAlignment = align;
		using IDWriteInlineObject trimmingSign = dwrite.CreateEllipsisTrimmingSign(iDWriteTextFormat);
		iDWriteTextFormat.SetTrimming(new Trimming
		{
			Granularity = TrimmingGranularity.Character
		}, trimmingSign);
		IDWriteTextLayout iDWriteTextLayout = fonts.Layout(text, iDWriteTextFormat, (float)maxWidth, (float)(size * 3.0));
		if (tabular)
		{
			using IDWriteTypography iDWriteTypography = dwrite.CreateTypography();
			iDWriteTypography.AddFontFeature(new FontFeature
			{
				NameTag = FontFeatureTag.TabularFigures,
				Parameter = 1u
			});
			iDWriteTextLayout.SetTypography(iDWriteTypography, new TextRange(0u, (uint)text.Length));
		}
		return iDWriteTextLayout;
	}
}
