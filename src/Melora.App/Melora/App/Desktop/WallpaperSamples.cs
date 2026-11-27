using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Platform;
using Melora.Rendering;
using Melora.Rendering.WallpaperFx;
using Melora.Wallpapers;

namespace Melora.App.Desktop;

internal static class WallpaperSamples
{
	private static readonly object gate = new object();

	private static readonly Dictionary<string, WallpaperSample?> kept = new Dictionary<string, WallpaperSample>();

	private static readonly List<string> order = new List<string>();

	private const int Keep = 8;

	public static Task<WallpaperSample?> For(Native.RECT bounds, OwnWallpaperSet? own)
	{
		return Task.Run(async delegate
		{
			try
			{
				WallpaperLayout wallpaperLayout = DesktopWallpaper.Layout();
				if (wallpaperLayout == null || wallpaperLayout.Monitors.Count == 0)
				{
					return (WallpaperSample)null;
				}
				FxRect monitor = Rect(bounds);
				string text = PathFor(wallpaperLayout, bounds);
				if (own != null)
				{
					text = own.Seen(text, null, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
				}
				if (text.Length == 0 || !File.Exists(text))
				{
					return (WallpaperSample)null;
				}
				FxRect frame = Parallax.Frame(wallpaperLayout.Span, monitor, FxRect.Around(wallpaperLayout.Monitors.Select<(Native.RECT, string), FxRect>(((Native.RECT Bounds, string Path) m) => Rect(m.Bounds))));
				string key = $"{text}|{File.GetLastWriteTimeUtc(text).Ticks}|{frame}|{monitor}";
				lock (gate)
				{
					if (kept.TryGetValue(key, out WallpaperSample value))
					{
						return value;
					}
				}
				(int Width, int Height) tuple = WallpaperInk.DecodeFor(frame, monitor);
				int item = tuple.Width;
				int item2 = tuple.Height;
				Artwork artwork = await WallpaperPicture.DecodeFillAsync(text, item, item2).ConfigureAwait(continueOnCapturedContext: false);
				byte[] array = artwork?.Pixels;
				WallpaperSample wallpaperSample = ((array != null) ? WallpaperInk.Slice(array, artwork.Width, artwork.Height, frame, monitor) : null);
				lock (gate)
				{
					if (kept.TryAdd(key, wallpaperSample))
					{
						order.Add(key);
					}
					while (order.Count > 8)
					{
						kept.Remove(order[0]);
						order.RemoveAt(0);
					}
				}
				return wallpaperSample;
			}
			catch (Exception ex)
			{
				Log.Warn("desktop clock: the wallpaper's colour (" + ex.Message + ")");
				return (WallpaperSample)null;
			}
		});
	}

	private static string PathFor(WallpaperLayout layout, Native.RECT bounds)
	{
		if (layout.Span)
		{
			return layout.Monitors.Select<(Native.RECT, string), string>(((Native.RECT Bounds, string Path) m) => m.Path).FirstOrDefault((string p) => p.Length > 0) ?? "";
		}
		foreach (var (rECT, result) in layout.Monitors)
		{
			if (rECT.Left == bounds.Left && rECT.Top == bounds.Top && rECT.Right == bounds.Right && rECT.Bottom == bounds.Bottom)
			{
				return result;
			}
		}
		if (layout.Monitors.Count != 1)
		{
			return "";
		}
		return layout.Monitors[0].Path;
	}

	private static FxRect Rect(Native.RECT r)
	{
		return new FxRect(r.Left, r.Top, r.Width, r.Height);
	}
}
