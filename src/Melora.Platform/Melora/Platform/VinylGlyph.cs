using System;

namespace Melora.Platform;

public static class VinylGlyph
{
	public static double Coverage(double x, double y, double pixel)
	{
		double r = Math.Sqrt((x - 0.5) * (x - 0.5) + (y - 0.5) * (y - 0.5));
		double num = Math.Max(0.085, 1.4 * pixel);
		double num2 = Ring(0.44 - num / 2.0, num);
		double num3 = Ring(0.3, num * 0.55) * 0.75;
		double num4 = Ring(0.13, num);
		double num5 = Math.Atan2(y - 0.5, x - 0.5);
		double num6 = ((num5 > -2.6 && num5 < -1.6) ? (Ring(0.22, num * 0.6) * 0.9) : 0.0);
		return Math.Min(1.0, num2 + num3 + num4 + num6);
		double Ring(double radius, double width)
		{
			return Math.Clamp((width / 2.0 - Math.Abs(r - radius)) / pixel + 0.5, 0.0, 1.0);
		}
	}

	public unsafe static nint CreateIcon(int size, bool light)
	{
		Native.BITMAPV5HEADER bmi = new Native.BITMAPV5HEADER
		{
			bV5Size = sizeof(Native.BITMAPV5HEADER),
			bV5Width = size,
			bV5Height = -size,
			bV5Planes = 1,
			bV5BitCount = 32,
			bV5Compression = 3u,
			bV5RedMask = 16711680u,
			bV5GreenMask = 65280u,
			bV5BlueMask = 255u,
			bV5AlphaMask = 4278190080u
		};
		void* bits;
		nint num = Native.CreateDIBSection(0, in bmi, 0u, out bits, 0, 0u);
		byte b = (byte)(light ? 26 : byte.MaxValue);
		Span<uint> span = new Span<uint>(bits, size * size);
		double num2 = 1.0 / (double)size;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				double num3 = 0.0;
				for (int k = 0; k < 16; k++)
				{
					num3 += Coverage(((double)j + ((double)(k % 4) + 0.5) / 4.0) * num2, ((double)i + ((double)(k / 4) + 0.5) / 4.0) * num2, num2);
				}
				byte b2 = (byte)Math.Round(num3 / 16.0 * 255.0);
				byte b3 = (byte)(b * b2 / 255);
				span[i * size + j] = (uint)((b2 << 24) | (b3 << 16) | (b3 << 8) | b3);
			}
		}
		nint num4 = Native.CreateBitmap(size, size, 1u, 1u, null);
		nint result = Native.CreateIconIndirect(new Native.ICONINFO
		{
			fIcon = 1,
			hbmMask = num4,
			hbmColor = num
		});
		Native.DeleteObject(num);
		Native.DeleteObject(num4);
		return result;
	}
}
