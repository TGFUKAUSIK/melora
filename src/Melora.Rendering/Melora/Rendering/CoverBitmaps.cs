using System;
using System.Collections.Generic;
using System.Linq;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Mathematics;

namespace Melora.Rendering;

public static class CoverBitmaps
{
	private sealed record Entry(nint Device, ID2D1Device Owner, WeakReference<Artwork> Art, long Pixels, ID2D1Bitmap1 Bitmap)
	{
		public bool Gone
		{
			get
			{
				Artwork target;
				return !Art.TryGetTarget(out target);
			}
		}

		public bool Holds(Artwork art)
		{
			if (Art.TryGetTarget(out Artwork target))
			{
				return target == art;
			}
			return false;
		}
	}

	public const int Kept = 4;

	public const long KeptPixels = 12000000L;

	private static readonly List<Entry> kept = new List<Entry>();

	public static int Uploads { get; private set; }

	public static int Count
	{
		get
		{
			lock (kept)
			{
				return kept.Count;
			}
		}
	}

	public static ID2D1Bitmap1 For(ID2D1DeviceContext ctx, Artwork art)
	{
		ID2D1Device device = ctx.Device;
		nint key = device.NativePointer;
		lock (kept)
		{
			DropGone();
			int num = kept.FindIndex((Entry e) => e.Device == key && e.Holds(art));
			if (num >= 0)
			{
				Entry entry = kept[num];
				kept.RemoveAt(num);
				kept.Add(entry);
				device.Dispose();
				return entry.Bitmap;
			}
		}
		ID2D1Bitmap1 iD2D1Bitmap = Upload(ctx, art);
		lock (kept)
		{
			Uploads++;
			kept.Add(new Entry(key, device, new WeakReference<Artwork>(art), (long)art.Width * (long)art.Height, iD2D1Bitmap));
			long num2 = kept.Sum((Entry e) => e.Pixels);
			while (kept.Count > 1 && (kept.Count > 4 || num2 > 12000000))
			{
				Entry entry2 = kept[0];
				kept.RemoveAt(0);
				num2 -= entry2.Pixels;
				Release(entry2);
			}
		}
		return iD2D1Bitmap;
	}

	public static void Forget(ID2D1Device device)
	{
		lock (kept)
		{
			foreach (Entry item in kept.Where((Entry e) => e.Device == device.NativePointer).ToList())
			{
				kept.Remove(item);
				Release(item);
			}
		}
	}

	private static void DropGone()
	{
		for (int num = kept.Count - 1; num >= 0; num--)
		{
			if (kept[num].Gone)
			{
				Release(kept[num]);
				kept.RemoveAt(num);
			}
		}
	}

	private static void Release(Entry e)
	{
		e.Bitmap.Dispose();
		e.Owner.Dispose();
	}

	public unsafe static ID2D1Bitmap1 Upload(ID2D1DeviceContext ctx, Artwork art)
	{
		PixelFormat pixelFormat = new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
		fixed (byte* pixels = art.Pixels)
		{
			return ctx.CreateBitmap(new SizeI(art.Width, art.Height), (nint)pixels, (uint)(art.Width * 4), new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.None));
		}
	}
}
