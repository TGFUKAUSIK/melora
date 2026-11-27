using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Melora.Platform;
using Melora.Rendering;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;

namespace Melora.App;

internal static class TrayGlyphs
{
	private const char Note16 = '\ue853';

	private const char Note20 = '\ue854';

	private const char Note24 = '\ue855';

	public static byte[] MusicNotePixels(Graphics g, Fonts fonts, int size, bool light)
	{
		char glyph = ((size < 18) ? '\ue853' : ((size < 22) ? '\ue854' : '\ue855'));
		using ID2D1DeviceContext ctx = g.D2D.CreateDeviceContext(DeviceContextOptions.None);
		byte[] bgra = null;
		double num = -1.0;
		for (int i = 0; i < 16; i++)
		{
			byte[] array = Draw(ctx, fonts, glyph, size, new Vector2((float)(i % 4) * 0.25f, (float)(i / 4) * 0.25f), light);
			double num2 = Crispness(array);
			if (num2 > num)
			{
				num = num2;
				bgra = array;
			}
		}
		return Centred(bgra, size);
	}

	private static byte[] Centred(byte[] bgra, int size)
	{
		int num = size;
		int num2 = size;
		int num3 = -1;
		int num4 = -1;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				if (bgra[(i * size + j) * 4 + 3] > 40)
				{
					num = Math.Min(num, j);
					num3 = Math.Max(num3, j);
					num2 = Math.Min(num2, i);
					num4 = Math.Max(num4, i);
				}
			}
		}
		if (num3 < 0)
		{
			return bgra;
		}
		int num5 = (size - 1 - num3 - num) / 2;
		int num6 = (size - 1 - num4 - num2) / 2;
		if (num5 == 0 && num6 == 0)
		{
			return bgra;
		}
		byte[] array = new byte[bgra.Length];
		for (int k = 0; k < size; k++)
		{
			for (int l = 0; l < size; l++)
			{
				int num7 = l - num5;
				int num8 = k - num6;
				if (num7 >= 0 && num8 >= 0 && num7 < size && num8 < size)
				{
					Array.Copy(bgra, (num8 * size + num7) * 4, array, (k * size + l) * 4, 4);
				}
			}
		}
		return array;
	}

	public static nint MusicNote(Graphics g, Fonts fonts, int size, bool light)
	{
		return TrayIcon.IconFromPixels(size, MusicNotePixels(g, fonts, size, light));
	}

	private static double Crispness(byte[] bgra)
	{
		double num = 0.0;
		for (int i = 3; i < bgra.Length; i += 4)
		{
			num += (double)(int)bgra[i] * (double)(int)bgra[i];
		}
		return num;
	}

	private static byte[] Draw(ID2D1DeviceContext ctx, Fonts fonts, char glyph, int size, Vector2 offset, bool light)
	{
		PixelFormat pixelFormat = new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
		using ID2D1Bitmap1 iD2D1Bitmap = ctx.CreateBitmap(new SizeI(size, size), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.Target));
		ctx.Target = iD2D1Bitmap;
		ctx.BeginDraw();
		ctx.Transform = Matrix3x2.Identity;
		ctx.Clear(new Color4(0f, 0f, 0f, 0f));
		ctx.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
		using (IDWriteTextFormat iDWriteTextFormat = fonts.IconFormat(size, filled: false))
		{
			iDWriteTextFormat.TextAlignment = TextAlignment.Center;
			iDWriteTextFormat.ParagraphAlignment = ParagraphAlignment.Center;
			using IDWriteTextLayout textLayout = fonts.Layout(glyph.ToString(), iDWriteTextFormat, size, size);
			float num = (light ? 0.101960786f : 1f);
			using ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(new Color4(num, num, num));
			ctx.DrawTextLayout(offset, textLayout, defaultForegroundBrush);
		}
		ctx.EndDraw();
		ctx.Target = null;
		using ID2D1Bitmap1 iD2D1Bitmap2 = ctx.CreateBitmap(new SizeI(size, size), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.CannotDraw | BitmapOptions.CpuRead));
		iD2D1Bitmap2.CopyFromBitmap(iD2D1Bitmap);
		MappedRectangle mappedRectangle = iD2D1Bitmap2.Map(MapOptions.Read);
		try
		{
			byte[] array = new byte[size * size * 4];
			for (int i = 0; i < size; i++)
			{
				Marshal.Copy(mappedRectangle.Bits + i * (int)mappedRectangle.Pitch, array, i * size * 4, size * 4);
			}
			return array;
		}
		finally
		{
			iD2D1Bitmap2.Unmap();
		}
	}
}
