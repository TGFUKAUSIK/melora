using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Win32;
using Melora.Diagnostics;
using Melora.Taskbar;
using Windows.Graphics.Imaging;

namespace Melora.Platform.Taskbar;

public static class TaskbarWallpaper
{
	private const string Desktop = "HKEY_CURRENT_USER\\Control Panel\\Desktop";

	public static Task<double?> LumaUnderBarAsync(MonitorInfo main)
	{
		return Task.Run(() => Read(main));
	}

	private static async Task<double?> Read(MonitorInfo main)
	{
		_ = 2;
		try
		{
			double? colour = TaskbarBackdrop.ColourLuma(Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Colors", "Background", null) as string);
			string text = Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Desktop", "WallPaper", null) as string;
			if (string.IsNullOrEmpty(text))
			{
				return colour;
			}
			if (!File.Exists(text))
			{
				text = Environment.ExpandEnvironmentVariables("%APPDATA%\\Microsoft\\Windows\\Themes\\TranscodedWallpaper");
			}
			if (!File.Exists(text))
			{
				return colour;
			}
			WallpaperFit fit = TaskbarBackdrop.Fit(Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Desktop", "WallpaperStyle", null) as string, Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Desktop", "TileWallpaper", null) as string);
			double bar = main.Bounds.Bottom - main.Work.Bottom;
			if (bar <= 0.0)
			{
				bar = 48.0 * main.Scale;
			}
			using MemoryStream stream = new MemoryStream(await File.ReadAllBytesAsync(text));
			BitmapDecoder bitmapDecoder = await BitmapDecoder.CreateAsync(stream.AsRandomAccessStream());
			uint pixelWidth = bitmapDecoder.PixelWidth;
			uint pixelHeight = bitmapDecoder.PixelHeight;
			WallpaperStrip? wallpaperStrip = TaskbarBackdrop.Under(pixelWidth, pixelHeight, main.Bounds.Width, main.Bounds.Height, bar, fit);
			if (wallpaperStrip.HasValue)
			{
				WallpaperStrip strip = wallpaperStrip.GetValueOrDefault();
				if (strip.Colour >= 1.0)
				{
					return colour;
				}
				uint w = Math.Min(pixelWidth, 128u);
				uint scaledHeight = Math.Max(1u, (uint)Math.Round((double)pixelHeight * (double)w / (double)pixelWidth));
				byte[] array = (await bitmapDecoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, new BitmapTransform
				{
					ScaledWidth = w,
					ScaledHeight = scaledHeight,
					InterpolationMode = BitmapInterpolationMode.Fant
				}, ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage)).DetachPixelData();
				int num = array.Length / 4 / (int)w;
				if (num <= 0)
				{
					return null;
				}
				int num2 = Math.Clamp((int)Math.Floor(strip.Top * (double)num), 0, num - 1);
				int num3 = Math.Clamp((int)Math.Ceiling(strip.Bottom * (double)num), num2 + 1, num);
				double num4 = 0.0;
				int num5 = 0;
				for (int i = num2; i < num3; i++)
				{
					int num6 = 0;
					while (num6 < w)
					{
						int num7 = (i * (int)w + num6) * 4;
						num4 += TaskbarBackdrop.Luma(array[num7 + 2], array[num7 + 1], array[num7]);
						num6++;
						num5++;
					}
				}
				return TaskbarBackdrop.Mix(strip, (num5 > 0) ? new double?(num4 / (double)num5) : ((double?)null), colour);
			}
			return null;
		}
		catch (Exception ex)
		{
			Log.Warn("taskbar: the wallpaper's shade: " + ex.Message);
			return null;
		}
	}
}
