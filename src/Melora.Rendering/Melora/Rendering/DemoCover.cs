using System;
using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Windows.UI;

namespace Melora.Rendering;

public static class DemoCover
{
	public static Artwork Make(Graphics g, Fonts fonts)
	{
		using (ID2D1DeviceContext iD2D1DeviceContext = g.D2D.CreateDeviceContext(DeviceContextOptions.None))
		{
			PixelFormat pixelFormat = new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
			using ID2D1Bitmap1 iD2D1Bitmap = iD2D1DeviceContext.CreateBitmap(new SizeI(640, 640), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.Target | BitmapOptions.CannotDraw));
			using ID2D1Bitmap1 iD2D1Bitmap2 = iD2D1DeviceContext.CreateBitmap(new SizeI(640, 640), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.CannotDraw | BitmapOptions.CpuRead));
			iD2D1DeviceContext.Target = iD2D1Bitmap;
			iD2D1DeviceContext.BeginDraw();
			using (ID2D1GradientStopCollection gradientStopCollection = iD2D1DeviceContext.CreateGradientStopCollection(new GradientStop[3]
			{
				new GradientStop(0f, Rgb(0.99, 0.66, 0.36)),
				new GradientStop(0.5f, Rgb(0.88, 0.3, 0.43)),
				new GradientStop(1f, Rgb(0.24, 0.15, 0.43))
			}))
			{
				using ID2D1LinearGradientBrush brush = iD2D1DeviceContext.CreateLinearGradientBrush(new LinearGradientBrushProperties(new Vector2(0f, 0f), new Vector2(0f, 640f)), gradientStopCollection);
				iD2D1DeviceContext.FillRectangle(new RectangleF(0f, 0f, 640f, 640f), brush);
			}
			using (ID2D1GradientStopCollection gradientStopCollection2 = iD2D1DeviceContext.CreateGradientStopCollection(new GradientStop[2]
			{
				new GradientStop(0f, Rgb(1.0, 0.95, 0.78)),
				new GradientStop(1f, Rgb(1.0, 0.72, 0.42, 0.0))
			}))
			{
				using ID2D1RadialGradientBrush brush2 = iD2D1DeviceContext.CreateRadialGradientBrush(new RadialGradientBrushProperties(new Vector2(320f, 390f), Vector2.Zero, 190f, 190f), gradientStopCollection2);
				iD2D1DeviceContext.FillEllipse(new Ellipse(new Vector2(320f, 390f), 190f, 190f), brush2);
			}
			using (ID2D1SolidColorBrush brush3 = iD2D1DeviceContext.CreateSolidColorBrush(Rgb(0.2, 0.11, 0.34, 0.62)))
			{
				float num = 440f;
				for (int i = 0; i < 8; i++)
				{
					float num2 = 3 + i * 3;
					iD2D1DeviceContext.FillRectangle(new RectangleF(0f, num, 640f, num2), brush3);
					num += num2 + 13f;
				}
			}
			using (ID2D1SolidColorBrush defaultForegroundBrush = iD2D1DeviceContext.CreateSolidColorBrush(Rgb(1.0, 1.0, 1.0, 0.93)))
			{
				using IDWriteTextFormat format = fonts.Format(22f, Weight.Heavy);
				using IDWriteTextLayout iDWriteTextLayout = fonts.Layout("NOVA LANE", format);
				using IDWriteTextLayout1 iDWriteTextLayout2 = iDWriteTextLayout.QueryInterface<IDWriteTextLayout1>();
				iDWriteTextLayout2.SetCharacterSpacing(0f, 7f, 0f, new TextRange(0u, 9u));
				iD2D1DeviceContext.DrawTextLayout(new Vector2(40f, 40f), iDWriteTextLayout, defaultForegroundBrush);
				using IDWriteTextFormat format2 = fonts.Format(34f, Weight.Regular, FontDesign.Serif, italic: true);
				using IDWriteTextLayout textLayout = fonts.Layout("Golden Hour", format2);
				iD2D1DeviceContext.DrawTextLayout(new Vector2(40f, 40f + iDWriteTextLayout.Metrics.Height + 6f), textLayout, defaultForegroundBrush);
			}
			iD2D1DeviceContext.EndDraw();
			iD2D1Bitmap2.CopyFromBitmap(iD2D1Bitmap);
			MappedRectangle mappedRectangle = iD2D1Bitmap2.Map(MapOptions.Read);
			byte[] array = new byte[1638400];
			for (int j = 0; j < 640; j++)
			{
				Marshal.Copy(mappedRectangle.Bits + (nint)(j * mappedRectangle.Pitch), array, j * 640 * 4, 2560);
			}
			iD2D1Bitmap2.Unmap();
			Windows.UI.Color color = AverageOf(array);
			return new Artwork
			{
				Key = "demo:golden-hour",
				Width = 640,
				Height = 640,
				Pixels = array,
				Average = color,
				Tint = Artwork.Lighten(color, 0.45)
			};
		}
		static Color4 Rgb(double r, double gg, double b, double a = 1.0)
		{
			return new Color4((float)r, (float)gg, (float)b, (float)a);
		}
	}

	private static Windows.UI.Color AverageOf(byte[] bgra)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = bgra.Length / 4;
		for (int i = 0; i < bgra.Length; i += 4)
		{
			num3 += (double)(int)bgra[i];
			num2 += (double)(int)bgra[i + 1];
			num += (double)(int)bgra[i + 2];
		}
		var (h, num5, val) = Artwork.Hsv(num / num4 / 255.0, num2 / num4 / 255.0, num3 / num4 / 255.0);
		return Artwork.FromHsv(h, Math.Min(1.0, num5 * 1.35), Math.Max(0.22, val));
	}
}
