using System;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Melora.Platform;

public static class SpotifyThumbnail
{
	public static bool From(string appId)
	{
		return appId.Contains("Spotify", StringComparison.OrdinalIgnoreCase);
	}

	public static async Task<byte[]?> CoverAsync(byte[] bytes)
	{
		_ = 5;
		try
		{
			uint w;
			byte[] px;
			using (InMemoryRandomAccessStream input = new InMemoryRandomAccessStream())
			{
				await input.WriteAsync(bytes.AsBuffer());
				input.Seek(0uL);
				BitmapDecoder decoder = await BitmapDecoder.CreateAsync(input);
				w = decoder.PixelWidth;
				uint h = decoder.PixelHeight;
				if (w != h || w < 100)
				{
					return null;
				}
				px = (await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, new BitmapTransform(), ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage)).DetachPixelData();
				if (!Dark(2u, h - 3) || !Dark(w - 3, h - 3) || !Dark(4u, h / 2))
				{
					return null;
				}
				var (left, size) = Cut(w, Dark);
				if (left + size > w || size > h || size < w / 2)
				{
					return null;
				}
				using InMemoryRandomAccessStream output = new InMemoryRandomAccessStream();
				BitmapEncoder obj = await BitmapEncoder.CreateForTranscodingAsync(output, decoder);
				obj.BitmapTransform.Bounds = new BitmapBounds
				{
					X = left,
					Y = 0u,
					Width = size,
					Height = size
				};
				await obj.FlushAsync();
				byte[] cut = new byte[output.Size];
				output.Seek(0uL);
				await output.ReadAsync(cut.AsBuffer(), (uint)cut.Length, InputStreamOptions.None);
				return cut;
			}
			bool Dark(uint x, uint y)
			{
				long num = ((long)y * (long)w + x) * 4;
				return px[num] + px[num + 1] + px[num + 2] < 40;
			}
		}
		catch (Exception ex)
		{
			Log.Warn("spotify cover: kept whole (" + ex.Message + ")");
			return null;
		}
	}

	public static (uint Left, uint Size) Cut(uint w, Func<uint, uint, bool> dark)
	{
		uint arg = 5u;
		uint num = 0u;
		uint num2 = w - 1;
		for (; num < w / 2 && dark(num, arg); num++)
		{
		}
		while (num2 > w / 2 && dark(num2, arg))
		{
			num2--;
		}
		uint num3 = ((num2 >= num) ? (num2 - num + 1) : 0u);
		if ((double)num3 >= (double)w * 0.7 && (double)num3 <= (double)w * 0.86 && Math.Abs((int)(num - (w - 1 - num2))) <= 2)
		{
			return (Left: num, Size: num3);
		}
		return (Left: (uint)Math.Round((double)(w * 33) / 300.0), Size: (uint)Math.Round((double)(w * 234) / 300.0));
	}
}
