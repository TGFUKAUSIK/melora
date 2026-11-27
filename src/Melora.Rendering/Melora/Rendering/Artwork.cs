using System;
using System.IO;
using System.Threading.Tasks;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Imaging;
using Melora.Live;
using Melora.Lyrics;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.UI;

namespace Melora.Rendering;

public sealed class Artwork
{
	public static readonly Color NoTint = Color.FromArgb((byte)Math.Round(216.75), byte.MaxValue, byte.MaxValue, byte.MaxValue);

	public const int CoverSide = 1600;

	private readonly Lazy<Melora.Desktop.CoverPalette> scenePalette;

	private readonly Lazy<LivePalette> livePalette;

	private readonly Lazy<Melora.Lyrics.CoverPalette> lyricsPalette;

	public required string Key { get; init; }

	public required int Width { get; init; }

	public required int Height { get; init; }

	public required byte[] Pixels { get; init; }

	public Color Average { get; init; }

	public Color Tint { get; init; }

	public Task Prepared { get; private set; } = Task.CompletedTask;

	public Melora.Desktop.CoverPalette ScenePalette => scenePalette.Value;

	public LivePalette LivePalette => livePalette.Value;

	public Melora.Lyrics.CoverPalette LyricsPalette => lyricsPalette.Value;

	public static Task<Artwork?> DecodeAsync(byte[] bytes, string key, int maxSide = 0)
	{
		return Task.Run(() => Decode(bytes, key, maxSide));
	}

	public static async Task<Artwork?> DecodeCoverAsync(byte[] bytes, string key)
	{
		Artwork art = await DecodeAsync(bytes, key, 1600).ConfigureAwait(continueOnCapturedContext: false);
		if (art != null)
		{
			art.Prepared = Task.Run(delegate
			{
				try
				{
					art.Prepare();
				}
				catch (Exception ex)
				{
					Log.Warn("cover colours couldn't be worked out: " + ex.Message);
				}
			});
		}
		return art;
	}

	public Artwork()
	{
		scenePalette = new Lazy<Melora.Desktop.CoverPalette>(() => Melora.Desktop.CoverPalette.Of(Pixels, Width, Height));
		livePalette = new Lazy<LivePalette>(() => LivePalette.Of(Pixels, Width, Height));
		lyricsPalette = new Lazy<Melora.Lyrics.CoverPalette>(() => Melora.Lyrics.CoverPalette.From(Melora.Lyrics.CoverPalette.Shrink(Pixels, Width, Height), bgra: true));
	}

	public void Prepare()
	{
		_ = ScenePalette;
		_ = LivePalette;
		_ = LyricsPalette;
	}

	private static async Task<Artwork?> Decode(byte[] bytes, string key, int maxSide)
	{
		_ = 1;
		try
		{
			using MemoryStream stream = new MemoryStream(bytes);
			BitmapDecoder bitmapDecoder = await BitmapDecoder.CreateAsync(stream.AsRandomAccessStream());
			int w = (int)bitmapDecoder.OrientedPixelWidth;
			int h = (int)bitmapDecoder.OrientedPixelHeight;
			BitmapTransform bitmapTransform = new BitmapTransform();
			var (num, num2) = PictureSize.Fit(w, h, maxSide);
			if (num != w || num2 != h)
			{
				bool flag = bitmapDecoder.OrientedPixelWidth != bitmapDecoder.PixelWidth;
				bitmapTransform.ScaledWidth = (uint)(flag ? num2 : num);
				bitmapTransform.ScaledHeight = (uint)(flag ? num : num2);
				bitmapTransform.InterpolationMode = BitmapInterpolationMode.Fant;
				int num3 = num;
				int num4 = num2;
				h = num4;
				w = num3;
			}
			byte[] array = (await bitmapDecoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, bitmapTransform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.ColorManageToSRgb)).DetachPixelData();
			Color color = Average_(array);
			return new Artwork
			{
				Key = key,
				Width = w,
				Height = h,
				Pixels = array,
				Average = color,
				Tint = Lighten(color, 0.45)
			};
		}
		catch (Exception ex)
		{
			Log.Warn("cover couldn't be read: " + ex.Message);
			return null;
		}
	}

	public async Task<byte[]> EncodePngAsync()
	{
		using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
		BitmapEncoder obj = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
		obj.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, (uint)Width, (uint)Height, 96.0, 96.0, Pixels);
		await obj.FlushAsync();
		byte[] bytes = new byte[stream.Size];
		using DataReader reader = new DataReader(stream.GetInputStreamAt(0uL));
		await reader.LoadAsync((uint)stream.Size);
		reader.ReadBytes(bytes);
		return bytes;
	}

	private static Color Average_(byte[] bgra)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		for (int i = 0; i < bgra.Length; i += 4)
		{
			num3 += (double)(int)bgra[i];
			num2 += (double)(int)bgra[i + 1];
			num += (double)(int)bgra[i + 2];
			num4 += (double)(int)bgra[i + 3];
		}
		if (num4 == 0.0)
		{
			return Color.FromArgb(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
		}
		num /= num4;
		num2 /= num4;
		num3 /= num4;
		var (h, num5, val) = Hsv(num, num2, num3);
		return FromHsv(h, Math.Min(1.0, num5 * 1.35), Math.Max(0.22, val));
	}

	public static Color Lighten(Color c, double fraction)
	{
		return Color.FromArgb(byte.MaxValue, (byte)Math.Round((double)(int)c.R + (double)(255 - c.R) * fraction), (byte)Math.Round((double)(int)c.G + (double)(255 - c.G) * fraction), (byte)Math.Round((double)(int)c.B + (double)(255 - c.B) * fraction));
	}

	public static (double h, double s, double v) Hsv(double r, double g, double b)
	{
		double num = Math.Max(r, Math.Max(g, b));
		double num2 = Math.Min(r, Math.Min(g, b));
		double num3 = num - num2;
		return (h: (((num3 == 0.0) ? 0.0 : ((num == r) ? ((g - b) / num3 % 6.0) : ((num == g) ? ((b - r) / num3 + 2.0) : ((r - g) / num3 + 4.0)))) * 60.0 + 360.0) % 360.0, s: (num == 0.0) ? 0.0 : (num3 / num), v: num);
	}

	public static Color FromHsv(double h, double s, double v)
	{
		double num = v * s;
		double num2 = num * (1.0 - Math.Abs(h / 60.0 % 2.0 - 1.0));
		double num3 = v - num;
		var (num4, num5, num6) = ((h < 60.0) ? (num, num2, 0.0) : ((h < 120.0) ? (num2, num, 0.0) : ((h < 180.0) ? (0.0, num, num2) : ((h < 240.0) ? (0.0, num2, num) : ((!(h < 300.0)) ? (num, 0.0, num2) : (num2, 0.0, num))))));
		return Color.FromArgb(byte.MaxValue, (byte)Math.Round((num4 + num3) * 255.0), (byte)Math.Round((num5 + num3) * 255.0), (byte)Math.Round((num6 + num3) * 255.0));
	}
}
