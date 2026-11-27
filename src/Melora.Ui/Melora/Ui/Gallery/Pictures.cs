using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Melora.Diagnostics;
using Melora.Diary;
using Melora.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.UI;

namespace Melora.Ui.Gallery;

internal static class Pictures
{
	public static readonly FontFamily Rounded = new FontFamily("ms-appx:///Assets/Fonts/Nunito.ttf#Nunito");

	private static readonly Dictionary<string, WriteableBitmap> shadows = new Dictionary<string, WriteableBitmap>();

	public static Color Of(Rgb c, double a = 1.0)
	{
		return Color.FromArgb((byte)Math.Round(a * 255.0), c.R8, c.G8, c.B8);
	}

	public static async Task<Pixels?> DecodeAsync(byte[] bytes, int maxPixels, int coverW = 0, int coverH = 0)
	{
		_ = 2;
		try
		{
			using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
			await stream.WriteAsync(bytes.AsBuffer());
			stream.Seek(0uL);
			BitmapDecoder obj = await BitmapDecoder.CreateAsync(stream);
			var (transform, sw, sh) = Scaled(obj, maxPixels, coverW, coverH);
			return new Pixels(sw, sh, (await obj.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, transform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.ColorManageToSRgb)).DetachPixelData());
		}
		catch (Exception ex)
		{
			Log.Warn("picture couldn't be read: " + ex.Message);
			return null;
		}
	}

	private static (BitmapTransform Transform, int W, int H) Scaled(BitmapDecoder decoder, int maxPixels, int coverW, int coverH)
	{
		(int W, int H) tuple = PictureSize.Fit((int)decoder.OrientedPixelWidth, (int)decoder.OrientedPixelHeight, maxPixels, coverW, coverH);
		int item = tuple.W;
		int item2 = tuple.H;
		bool flag = decoder.OrientedPixelWidth != decoder.PixelWidth;
		return (Transform: new BitmapTransform
		{
			ScaledWidth = (uint)(flag ? item2 : item),
			ScaledHeight = (uint)(flag ? item : item2),
			InterpolationMode = BitmapInterpolationMode.Fant
		}, W: item, H: item2);
	}

	public static async Task<WriteableBitmap?> DecodeBitmapFileAsync(string path, int maxPixels, int coverW = 0, int coverH = 0)
	{
		_ = 3;
		try
		{
			byte[] source = await File.ReadAllBytesAsync(path);
			using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
			await stream.WriteAsync(source.AsBuffer());
			stream.Seek(0uL);
			BitmapDecoder obj = await BitmapDecoder.CreateAsync(stream);
			BitmapTransform item = Scaled(obj, maxPixels, coverW, coverH).Transform;
			using SoftwareBitmap softwareBitmap = await obj.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, item, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.ColorManageToSRgb);
			WriteableBitmap writeableBitmap = new WriteableBitmap(softwareBitmap.PixelWidth, softwareBitmap.PixelHeight);
			softwareBitmap.CopyToBuffer(writeableBitmap.PixelBuffer);
			writeableBitmap.Invalidate();
			return writeableBitmap;
		}
		catch (IOException)
		{
			return null;
		}
		catch (UnauthorizedAccessException)
		{
			return null;
		}
		catch (Exception ex3)
		{
			Log.Warn("picture couldn't be read: " + ex3.Message);
			return null;
		}
	}

	public static WriteableBitmap Bitmap(Pixels p)
	{
		WriteableBitmap writeableBitmap = new WriteableBitmap(p.Width, p.Height);
		using (Stream stream = writeableBitmap.PixelBuffer.AsStream())
		{
			stream.Write(p.Bgra, 0, p.Bgra.Length);
		}
		writeableBitmap.Invalidate();
		return writeableBitmap;
	}

	public static Pixels PixelsOf(WriteableBitmap bmp)
	{
		return new Pixels(bmp.PixelWidth, bmp.PixelHeight, bmp.PixelBuffer.ToArray());
	}

	public static void ForgetShadows()
	{
		shadows.Clear();
	}

	public static Canvas Shadow(double w, double h, double corner, double radius, double opacity, double dy)
	{
		double num = Math.Ceiling(radius * 1.5);
		int num2 = (int)Math.Ceiling(w + 2.0 * num);
		int num3 = (int)Math.Ceiling(h + 2.0 * num);
		string key = FormattableString.Invariant($"{w}x{h}r{corner}b{radius}o{opacity}");
		if (!shadows.TryGetValue(key, out WriteableBitmap value))
		{
			byte[] array = new byte[num2 * num3 * 4];
			for (int i = 0; i < num3; i++)
			{
				for (int j = 0; j < num2; j++)
				{
					double num4 = (double)j + 0.5 - num;
					double num5 = (double)i + 0.5 - num;
					double num6 = Math.Clamp(num4, corner, w - corner);
					double num7 = Math.Clamp(num5, corner, h - corner);
					if (num4 >= 0.0 && num5 >= 0.0 && num4 <= w && num5 <= h && (num4 - num6) * (num4 - num6) + (num5 - num7) * (num5 - num7) <= corner * corner)
					{
						array[(i * num2 + j) * 4 + 3] = (byte)Math.Round(255.0 * opacity);
					}
				}
			}
			value = Bitmap(SoftImage.Blur(new Pixels(num2, num3, array), radius / 2.0));
			shadows[key] = value;
		}
		Image image = new Image
		{
			Source = value,
			Stretch = Stretch.Fill,
			Width = num2,
			Height = num3
		};
		Canvas.SetLeft(image, 0.0 - num);
		Canvas.SetTop(image, 0.0 - num + dy);
		return new Canvas
		{
			Width = w,
			Height = h,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			IsHitTestVisible = false,
			Children = { (UIElement)image }
		};
	}

	public static Pixels Aura(Pixels cover)
	{
		return SoftImage.Saturate(SoftImage.Blur(SoftImage.Resize(cover, 96, 96), 7.0), 1.35);
	}
}
