using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Mathematics;

namespace Melora.Rendering.M9;

public static class M9Art
{
	public static readonly Color4 Accent = Sketch.Hex(689407u);

	public static readonly Color4 Orange = Sketch.Hex(16752394u);

	public static readonly Color4 LevelGreen = new Color4(0.27f, 0.87f, 0.43f);

	public static Color4 White(float a)
	{
		return new Color4(1f, 1f, 1f, a);
	}

	public static Color4 BatteryColor(int? battery)
	{
		int num = battery ?? 100;
		if (num >= 10)
		{
			if (num < 20)
			{
				return new Color4(1f, 0.62f, 0.04f);
			}
			return new Color4(0.2f, 0.8f, 0.35f);
		}
		return new Color4(1f, 0.27f, 0.23f);
	}

	public static void Ring(ID2D1DeviceContext ctx, Vector2 centre, float d, float lineWidth, double fraction, Color4 color)
	{
		float num = d / 2f;
		using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(White(0.18f)))
		{
			ctx.DrawEllipse(new Ellipse(in centre, num, num), brush, lineWidth);
		}
		fraction = Math.Clamp(fraction, 0.0, 1.0);
		if (fraction <= 0.0)
		{
			return;
		}
		using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(color);
		using ID2D1StrokeStyle strokeStyle = ctx.Factory.CreateStrokeStyle(new StrokeStyleProperties
		{
			StartCap = CapStyle.Round,
			EndCap = CapStyle.Round
		});
		if (fraction >= 0.9999)
		{
			ctx.DrawEllipse(new Ellipse(in centre, num, num), brush2, lineWidth);
			return;
		}
		double num2 = fraction * 2.0 * Math.PI;
		Vector2 startPoint = centre + new Vector2(0f, 0f - num);
		Vector2 point = centre + new Vector2((float)((double)num * Math.Sin(num2)), (float)((double)(0f - num) * Math.Cos(num2)));
		using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
		using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
		{
			iD2D1GeometrySink.BeginFigure(startPoint, FigureBegin.Hollow);
			iD2D1GeometrySink.AddArc(new ArcSegment
			{
				Point = point,
				Size = new Size(num, num),
				RotationAngle = 0f,
				SweepDirection = SweepDirection.Clockwise,
				ArcSize = ((fraction > 0.5) ? ArcSize.Large : ArcSize.Small)
			});
			iD2D1GeometrySink.EndFigure(FigureEnd.Open);
			iD2D1GeometrySink.Close();
		}
		ctx.DrawGeometry(iD2D1PathGeometry, brush2, lineWidth, strokeStyle);
	}

	public static Color4 WeatherColor(string sf)
	{
		if (sf == "sun.max.fill" || sf == "sun.min.fill")
		{
			return new Color4(1f, 0.84f, 0.04f);
		}
		return White(1f);
	}

	public unsafe static ID2D1Bitmap1? Bitmap(ID2D1DeviceContext ctx, Artwork? art)
	{
		if (art == null)
		{
			return null;
		}
		fixed (byte* pixels = art.Pixels)
		{
			return ctx.CreateBitmap(new SizeI(art.Width, art.Height), (nint)pixels, (uint)(art.Width * 4), new BitmapProperties1(new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied)));
		}
	}

	public static byte[] Offscreen(Graphics g, int w, int h, Action<ID2D1DeviceContext> draw)
	{
		PixelFormat pixelFormat = new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
		using ID2D1DeviceContext iD2D1DeviceContext = g.D2D.CreateDeviceContext(DeviceContextOptions.None);
		using ID2D1Bitmap1 iD2D1Bitmap = iD2D1DeviceContext.CreateBitmap(new SizeI(w, h), 0, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.Target | BitmapOptions.CannotDraw));
		iD2D1DeviceContext.Target = iD2D1Bitmap;
		iD2D1DeviceContext.TextAntialiasMode = TextAntialiasMode.Grayscale;
		iD2D1DeviceContext.BeginDraw();
		iD2D1DeviceContext.Clear(new Color4(0f, 0f, 0f, 0f));
		draw(iD2D1DeviceContext);
		iD2D1DeviceContext.EndDraw();
		iD2D1DeviceContext.Target = null;
		using ID2D1Bitmap1 iD2D1Bitmap2 = iD2D1DeviceContext.CreateBitmap(new SizeI(w, h), 0, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.CannotDraw | BitmapOptions.CpuRead));
		iD2D1Bitmap2.CopyFromBitmap(iD2D1Bitmap);
		MappedRectangle mappedRectangle = iD2D1Bitmap2.Map(MapOptions.Read);
		byte[] array = new byte[w * h * 4];
		try
		{
			for (int i = 0; i < h; i++)
			{
				Marshal.Copy(mappedRectangle.Bits + i * (int)mappedRectangle.Pitch, array, i * w * 4, w * 4);
			}
		}
		finally
		{
			iD2D1Bitmap2.Unmap();
		}
		return array;
	}
}
