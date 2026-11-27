using System;
using System.Drawing;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using Melora.Desktop;
using Melora.Diagnostics;
using Vortice.Direct2D1;
using Windows.Graphics.Imaging;
using Windows.UI.Composition;

namespace Melora.Rendering.WallpaperFx;

public static class WallpaperPicture
{
	public static async Task<Artwork?> DecodeFillAsync(string path, int width, int height)
	{
		return (await DecodeFillSizedAsync(path, width, height).ConfigureAwait(continueOnCapturedContext: false))?.Item1;
	}

	public static Task<(Artwork Art, int FileWidth, int FileHeight)?> DecodeFillSizedAsync(string path, int width, int height)
	{
		return Task.Run(async delegate
		{
			_ = 2;
			try
			{
				using MemoryStream stream = new MemoryStream(await File.ReadAllBytesAsync(path).ConfigureAwait(continueOnCapturedContext: false));
				BitmapDecoder bitmapDecoder = await BitmapDecoder.CreateAsync(stream.AsRandomAccessStream());
				int w = (int)bitmapDecoder.OrientedPixelWidth;
				int h = (int)bitmapDecoder.OrientedPixelHeight;
				var (sw, sh) = Parallax.FillDecode(w, h, width, height);
				if (sw <= 0 || sh <= 0)
				{
					return ((Artwork, int, int)?)null;
				}
				BitmapTransform bitmapTransform = new BitmapTransform();
				if (sw != w || sh != h)
				{
					bool flag = bitmapDecoder.OrientedPixelWidth != bitmapDecoder.PixelWidth;
					bitmapTransform.ScaledWidth = (uint)(flag ? sh : sw);
					bitmapTransform.ScaledHeight = (uint)(flag ? sw : sh);
					bitmapTransform.InterpolationMode = Windows.Graphics.Imaging.BitmapInterpolationMode.Fant;
				}
				PixelDataProvider pixelDataProvider = await bitmapDecoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, bitmapTransform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.ColorManageToSRgb);
				return (new Artwork
				{
					Key = "wallpaper-fx:" + path,
					Width = sw,
					Height = sh,
					Pixels = pixelDataProvider.DetachPixelData()
				}, w, h);
			}
			catch (Exception ex)
			{
				Log.Warn("wallpaper effects: the picture couldn't be read (" + ex.Message + ")");
				return ((Artwork, int, int)?)null;
			}
		});
	}

	public static CompositionDrawingSurface Surface(Graphics g, Artwork art, int width, int height)
	{
		return g.Surface(new Vector2(width, height), delegate(ID2D1DeviceContext ctx)
		{
			Fill(ctx, art, new RectangleF(0f, 0f, width, height));
		}, "wallpaper effects");
	}

	public static void Fill(ID2D1DeviceContext ctx, Artwork art, RectangleF rect)
	{
		using ID2D1Bitmap1 bitmap = CoverBitmaps.Upload(ctx, art);
		float num = MathF.Max(rect.Width / (float)art.Width, rect.Height / (float)art.Height);
		RectangleF value = new RectangleF(rect.X + (rect.Width - (float)art.Width * num) / 2f, rect.Y + (rect.Height - (float)art.Height * num) / 2f, (float)art.Width * num, (float)art.Height * num);
		ctx.PushAxisAlignedClip(rect, AntialiasMode.Aliased);
		ctx.DrawBitmap(bitmap, value, 1f, InterpolationMode.HighQualityCubic, null, null);
		ctx.PopAxisAlignedClip();
	}
}
