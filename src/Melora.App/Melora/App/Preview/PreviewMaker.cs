using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Melora.App.Desktop;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Ipc;
using Melora.Live;
using Melora.Lock;
using Melora.Media;
using Melora.Platform;
using Melora.Platform.Lock;
using Melora.Rendering;
using Melora.Rendering.WallpaperFx;
using Melora.Settings;
using Melora.Storage;
using Melora.Weather;

namespace Melora.App.Preview;

internal sealed class PreviewMaker(Graphics g, Fonts fonts, Func<PreviewWorld> world, Action<UiMessage> answer)
{
	private const long BudgetMs = 20L;

	private const int KeptPerSlot = 3;

	private const int KeptPictures = 3;

	private const int LiveSide = 1280;

	private readonly Dictionary<string, PreviewMessage> waiting = new Dictionary<string, PreviewMessage>();

	private readonly List<string> order = new List<string>();

	private bool working;

	private bool cleared;

	private LockPainter? painter;

	private Artwork? demoCover;

	private readonly Dictionary<string, Queue<string>> files = new Dictionary<string, Queue<string>>();

	private readonly List<(string Key, Artwork Picture)> pictures = new List<(string, Artwork)>();

	private readonly Dictionary<string, Task<Artwork?>> reading = new Dictionary<string, Task<Artwork>>();

	private int rests;

	private LockPainter Painter => painter ?? (painter = new LockPainter(g, fonts));

	public void Ask(PreviewMessage asked)
	{
		string text = Previews.Slot(asked.Kind, asked.Part);
		if (!waiting.ContainsKey(text))
		{
			order.Add(text);
		}
		waiting[text] = asked;
		if (!working)
		{
			Work();
		}
	}

	private async Task Work()
	{
		working = true;
		try
		{
			while (order.Count > 0)
			{
				string text = order[0];
				order.RemoveAt(0);
				if (waiting.Remove(text, out PreviewMessage asked))
				{
					await Guard.RunAsync("preview: " + text, () => Make(asked));
				}
			}
		}
		finally
		{
			working = false;
		}
	}

	private async Task Make(PreviewMessage asked)
	{
		int at = rests;
		try
		{
			string kind = asked.Kind;
			(byte[], int, int) tuple = ((kind == "lock") ? (await LockPicture(asked)) : ((!(kind == "desktop")) ? (await EffectsPicture(asked)) : (await DesktopPicture(asked))));
			(byte[] Pixels, int Width, int Height) made = tuple;
			if (at == rests)
			{
				string path = await Write(asked, made.Pixels, made.Width, made.Height);
				answer(Previews.Answer(asked, path, made.Width, made.Height));
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"preview: {Previews.Slot(asked.Kind, asked.Part)} couldn't be drawn ({ex.GetType().Name}: {ex.Message})");
			answer(Previews.Failed(asked, ex.Message));
		}
	}

	private (Track Track, Artwork? Art) Song(PreviewWorld w)
	{
		Track track = w.Track;
		if ((object)track == null)
		{
			return (Track: Track.Demo, Art: demoCover ?? (demoCover = DemoCover.Make(g, fonts)));
		}
		return (Track: track, Art: w.Art);
	}

	private static (byte[] Pixels, int Width, int Height) Timed(string slot, int pw, int ph, Func<byte[]> draw)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		byte[] item = draw();
		long elapsedMilliseconds = stopwatch.ElapsedMilliseconds;
		if (elapsedMilliseconds > 20)
		{
			Log.Info($"preview: {slot} {pw}x{ph} drawn in {elapsedMilliseconds} ms (over the {20} ms budget)");
		}
		return (Pixels: item, Width: pw, Height: ph);
	}

	private async Task<(byte[] Pixels, int Width, int Height)> LockPicture(PreviewMessage asked)
	{
		PreviewWorld previewWorld = world();
		MeloraSettings s = previewWorld.Settings;
		MonitorInfo monitorInfo = Monitors.Primary();
		float sw = (float)((double)monitorInfo.Bounds.Width / monitorInfo.Scale);
		float sh = (float)((double)monitorInfo.Bounds.Height / monitorInfo.Scale);
		(Track, Artwork) tuple = Song(previewWorld);
		Track track = tuple.Item1;
		Artwork art = tuple.Item2;
		string wallpaper = Melora.Platform.Lock.DesktopWallpaper.Path(monitorInfo.Bounds);
		LockBackgroundKind lockBackgroundKind = Looks.Background(s);
		bool lockPictureOk = lockBackgroundKind == LockBackgroundKind.Picture && !string.IsNullOrWhiteSpace(s.LockWallpaper) && File.Exists(s.LockWallpaper);
		LiveSceneKind? desktopLive = ((s.DesktopMonitor == "all" || Monitors.Pick(s.DesktopMonitor).Device == monitorInfo.Device) ? LockBackdrops.DesktopLive(s, music: true, allowed: true, previewWorld.Licence) : ((LiveSceneKind?)null));
		LockBackdrop backdrop = LockBackdrops.For(lockBackgroundKind, music: true, wallpaper, s.LockWallpaper, lockPictureOk, desktopLive, LockBackdrops.LockScene(s, previewWorld.Licence), previewWorld.LiveCan);
		int side = (int)Math.Clamp((double)Math.Max(asked.Width, asked.Height) * 1.5, 320.0, 1600.0);
		Artwork artwork;
		switch (backdrop.Kind)
		{
		case LockBackdropKind.Cover:
			artwork = art;
			break;
		case LockBackdropKind.Live:
		{
			Artwork artwork2 = await LiveStill(backdrop.Scene, 1280, (int)Math.Round(1280f * sh / Math.Max(1f, sw)));
			if (artwork2 == null)
			{
				artwork2 = await Read(backdrop.Picture, side, sw / sh);
			}
			artwork = artwork2;
			break;
		}
		default:
			artwork = await Read(backdrop.Picture, side, sw / sh);
			break;
		}
		Artwork artwork3 = artwork;
		if (artwork3 == null && backdrop.Kind == LockBackdropKind.Picture && backdrop.Picture != wallpaper)
		{
			artwork3 = await Read(wallpaper, side, sw / sh);
		}
		LockLook look = LockLook.From(s, backdrop.Kind, artwork3, track, art, DateTime.Now);
		return Timed(Previews.Slot(asked.Kind, asked.Part), asked.Width, asked.Height, () => PreviewPainter.LockScreen(g, Painter, look, sw, sh, asked.Part, asked.Width, asked.Height));
	}

	private async Task<(byte[] Pixels, int Width, int Height)> DesktopPicture(PreviewMessage asked)
	{
		PreviewWorld previewWorld = world();
		MeloraSettings s = previewWorld.Settings;
		bool forPlayer = asked.Part == "player";
		string text = (forPlayer ? DesktopPlayerRules.Choice(s) : ClockMonitors.Choice(s));
		MonitorInfo m = ((text == "all") ? Monitors.Primary() : Monitors.Pick(text));
		PreviewMonitor monitor = new PreviewMonitor((double)m.Bounds.Width / m.Scale, (double)m.Bounds.Height / m.Scale, new SceneRect((double)(m.Work.Left - m.Bounds.Left) / m.Scale, (double)(m.Work.Top - m.Bounds.Top) / m.Scale, (double)m.Work.Width / m.Scale, (double)m.Work.Height / m.Scale));
		bool clockHere = OnMonitor(ClockMonitors.Choice(s), m);
		bool playerHere = OnMonitor(DesktopPlayerRules.Choice(s), m);
		(Track, Artwork) tuple = Song(previewWorld);
		Track track = tuple.Item1;
		Artwork art = tuple.Item2;
		int side = (int)Math.Clamp((double)Math.Max(asked.Width, asked.Height) * (forPlayer ? 3.0 : 1.5), 320.0, 2400.0);
		Artwork wallpaper = await Read(Melora.Platform.Lock.DesktopWallpaper.Path(m.Bounds), side, monitor.Width / Math.Max(1.0, monitor.Height));
		bool clockShown = clockHere && (s.DesktopClock || !forPlayer);
		bool playerShown = playerHere && (s.DesktopPlayer || forPlayer);
		DeskPlaces places = DesktopPlaces.Of(s);
		ClockLook clockLook = ClockLook.From(s);
		WallpaperSample wallpaperSample = ((!clockShown || clockLook.Ink != ClockInk.Wallpaper) ? null : (await WallpaperSamples.For(m.Bounds, Melora.Platform.DesktopWallpaper.OwnSet)));
		WallpaperSample sample = wallpaperSample;
		DeskLook look = new DeskLook(wallpaper, clockLook, places.Clock, clockShown, !s.DesktopClock, playerShown, !s.DesktopPlayer, places.PlayerUnderClock, places.Player, Looks.DesktopPlayerSize(s), Looks.DesktopPlayerOpacity(s), track, art, DateTime.Now, CultureInfo.CurrentCulture)
		{
			Sample = sample
		};
		return Timed(Previews.Slot(asked.Kind, asked.Part), asked.Width, asked.Height, () => PreviewPainter.DesktopScreen(g, Painter, look, monitor, asked.Part, asked.Width, asked.Height));
	}

	private static bool OnMonitor(string choice, MonitorInfo m)
	{
		if (!(choice == "all"))
		{
			return Monitors.Pick(choice).Device == m.Device;
		}
		return true;
	}

	private async Task<(byte[] Pixels, int Width, int Height)> EffectsPicture(PreviewMessage asked)
	{
		PreviewWorld w = world();
		MeloraSettings s = w.Settings;
		IReadOnlyList<MonitorInfo> all = Monitors.All();
		WallpaperLayout layout = Melora.Platform.DesktopWallpaper.Layout();
		bool span = s.WallpaperSpan && all.Count > 1;
		List<FxMonitor> list = new List<FxMonitor>();
		Artwork spanPicture = null;
		IReadOnlyList<MonitorInfo> chosen = Monitors.Resolve(FxMonitors.Choice(s));
		if (span)
		{
			string path = layout?.Monitors.Select<(Native.RECT, string), string>(((Native.RECT Bounds, string Path) x) => x.Path).FirstOrDefault((string p) => p.Length > 0) ?? PathOf(Monitors.Primary());
			List<FxRect> list2 = new List<FxRect>();
			list2.AddRange(all.Select(Bounds));
			FxRect fxRect = FxRect.Around(new global::_003C_003Ez__ReadOnlyList<FxRect>(list2));
			spanPicture = await Read(path, (int)Math.Clamp((double)Math.Max(asked.Width, asked.Height) * 1.5, 320.0, 2400.0), fxRect.Width / Math.Max(1.0, fxRect.Height));
			foreach (MonitorInfo item in all)
			{
				list.Add(new FxMonitor(Bounds(item), item.Scale, item.Primary, null, Chosen(item)));
			}
		}
		else
		{
			MonitorInfo shown = chosen.FirstOrDefault() ?? all.FirstOrDefault((MonitorInfo x) => x.Primary) ?? Monitors.Primary();
			Artwork picture = await Read(PathOf(shown), (int)Math.Clamp((double)Math.Max(asked.Width, asked.Height) * 1.5, 320.0, 2400.0), (double)shown.Bounds.Width / (double)Math.Max(1, shown.Bounds.Height));
			list.Add(new FxMonitor(Bounds(shown), shown.Scale, shown.Primary, picture));
		}
		Precip weather = null;
		if (s.WallpaperWeather)
		{
			Precip precip = Precipitation.Now(w.Forecast, DateTimeOffset.Now);
			weather = ((precip.Kind == PrecipKind.None) ? new Precip(PrecipKind.Rain, 0.7, Thunder: false) : precip);
		}
		FxLook look = new FxLook(list, spanPicture, span, s.WallpaperParallax, Looks.ParallaxAmount(s), weather);
		return Timed(Previews.Slot(asked.Kind, asked.Part), asked.Width, asked.Height, () => PreviewPainter.WallpaperFx(g, look, asked.Width, asked.Height));
		bool Chosen(MonitorInfo m)
		{
			return chosen.Any((MonitorInfo c) => c.Device == m.Device);
		}
		string PathOf(MonitorInfo m)
		{
			if (layout == null)
			{
				return Melora.Platform.Lock.DesktopWallpaper.Path(m.Bounds) ?? "";
			}
			foreach (var (rECT, result) in layout.Monitors)
			{
				if (rECT.Left == m.Bounds.Left && rECT.Top == m.Bounds.Top && rECT.Right == m.Bounds.Right && rECT.Bottom == m.Bounds.Bottom)
				{
					return result;
				}
			}
			return Melora.Platform.Lock.DesktopWallpaper.Path(m.Bounds) ?? "";
		}
	}

	private static FxRect Bounds(MonitorInfo m)
	{
		return new FxRect(m.Bounds.Left, m.Bounds.Top, m.Bounds.Width, m.Bounds.Height);
	}

	private async Task<Artwork?> Read(string? path, int side, double aspect)
	{
		if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
		{
			return null;
		}
		long ticks;
		try
		{
			ticks = File.GetLastWriteTimeUtc(path).Ticks;
		}
		catch (Exception)
		{
			return null;
		}
		(int Width, int Height) tuple = PreviewViews.DecodeFrame(side, aspect);
		int item = tuple.Width;
		int item2 = tuple.Height;
		string key = $"{path}|{ticks}|{item}x{item2}";
		int num = pictures.FindIndex(((string Key, Artwork Picture) x) => x.Key == key);
		if (num >= 0)
		{
			return pictures[num].Picture;
		}
		int at = rests;
		if (!reading.TryGetValue(key, out Task<Artwork> value))
		{
			value = (reading[key] = WallpaperPicture.DecodeFillAsync(path, item, item2));
		}
		Artwork artwork = await value;
		reading.Remove(key);
		if (artwork != null)
		{
			Keep(key, artwork, at);
		}
		return artwork;
	}

	private async Task<Artwork?> LiveStill(LiveSceneKind scene, int width, int height)
	{
		string key = $"live:{LiveCatalog.Raw(scene)}|{width}x{height}";
		int num = pictures.FindIndex(((string Key, Artwork Picture) x) => x.Key == key);
		if (num >= 0)
		{
			return pictures[num].Picture;
		}
		int at = rests;
		Artwork artwork = await Task.Run(() => LockLiveStill.Picture(scene, width, height, LivePalette.Plain));
		if (artwork != null)
		{
			Keep(key, artwork, at);
		}
		return artwork;
	}

	private void Keep(string key, Artwork picture, int at)
	{
		if (at == rests)
		{
			pictures.RemoveAll(((string Key, Artwork Picture) x) => x.Key == key);
			pictures.Add((key, picture));
			while (pictures.Count > 3)
			{
				pictures.RemoveAt(0);
			}
		}
	}

	private async Task<string> Write(PreviewMessage asked, byte[] pixels, int width, int height)
	{
		string previewsFolder = MeloraData.PreviewsFolder;
		Directory.CreateDirectory(previewsFolder);
		if (!cleared)
		{
			cleared = true;
			foreach (string item in Directory.EnumerateFiles(previewsFolder, "*.png"))
			{
				Delete(item);
			}
		}
		string path = Path.Combine(previewsFolder, Previews.FileName(asked));
		await VisualCapture.WritePngAsync(pixels, width, height, path);
		string key = Previews.Slot(asked.Kind, asked.Part);
		if (!files.TryGetValue(key, out Queue<string> value))
		{
			value = (files[key] = new Queue<string>());
		}
		value.Enqueue(path);
		while (value.Count > 3)
		{
			Delete(value.Dequeue());
		}
		return path;
	}

	private static void Delete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	public void Rest()
	{
		rests++;
		waiting.Clear();
		order.Clear();
		pictures.Clear();
		demoCover = null;
		painter?.Dispose();
		painter = null;
	}

	public void Clear()
	{
		foreach (Queue<string> value in files.Values)
		{
			while (value.Count > 0)
			{
				Delete(value.Dequeue());
			}
		}
		Rest();
	}
}
