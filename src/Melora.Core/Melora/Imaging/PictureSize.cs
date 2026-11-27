using System;

namespace Melora.Imaging;

public static class PictureSize
{
	public static (int W, int H) Fit(int w, int h, int maxLong, int coverW = 0, int coverH = 0)
	{
		if (w <= 0 || h <= 0)
		{
			return (W: Math.Max(1, w), H: Math.Max(1, h));
		}
		double num = 1.0;
		if (maxLong > 0)
		{
			num = Math.Min(num, (double)maxLong / (double)Math.Max(w, h));
		}
		if (coverW > 0 && coverH > 0)
		{
			num = Math.Min(num, Math.Max((double)coverW / (double)w, (double)coverH / (double)h));
		}
		if (num >= 1.0)
		{
			return (W: w, H: h);
		}
		return (W: Math.Clamp((int)Math.Ceiling((double)w * num - 1E-09), 1, w), H: Math.Clamp((int)Math.Ceiling((double)h * num - 1E-09), 1, h));
	}
}
