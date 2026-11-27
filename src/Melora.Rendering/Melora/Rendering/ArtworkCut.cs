using System;

namespace Melora.Rendering;

public static class ArtworkCut
{
	public static Artwork? Cut(Artwork art, int x, int y, int width, int height)
	{
		int num = Math.Clamp(x, 0, art.Width);
		int num2 = Math.Clamp(y, 0, art.Height);
		int num3 = Math.Clamp(x + width, num, art.Width);
		int num4 = Math.Clamp(y + height, num2, art.Height);
		int num5 = num3 - num;
		int num6 = num4 - num2;
		if (num5 <= 0 || num6 <= 0)
		{
			return null;
		}
		if (num5 == art.Width && num6 == art.Height)
		{
			return art;
		}
		int num7 = art.Width * 4;
		int num8 = num5 * 4;
		if (art.Pixels.Length < num7 * art.Height)
		{
			return art;
		}
		byte[] array = new byte[num8 * num6];
		for (int i = 0; i < num6; i++)
		{
			Buffer.BlockCopy(art.Pixels, (num2 + i) * num7 + num * 4, array, i * num8, num8);
		}
		return new Artwork
		{
			Key = $"{art.Key}#{num},{num2},{num5}x{num6}",
			Width = num5,
			Height = num6,
			Pixels = array,
			Average = art.Average,
			Tint = art.Tint
		};
	}
}
