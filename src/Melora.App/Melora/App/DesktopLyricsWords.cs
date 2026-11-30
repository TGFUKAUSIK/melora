using System;
using System.Numerics;
using System.Threading.Tasks;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Lyrics;
using Melora.Media;
using Melora.Platform;
using Melora.Rendering;
using Melora.Rendering.Lyrics;
using Melora.Settings;
using Windows.System;
using Windows.UI.Composition;

namespace Melora.App;

internal sealed class DesktopLyricsWords : IDesktopWords, IDisposable
{
	private sealed record Anchor(Track? Track, double Position, DateTimeOffset At);

	private readonly LyricsHost lyrics;

	private readonly Func<MeloraSettings> settings;

	private readonly Fonts fonts;

	private readonly SpriteVisual root;

	private readonly Compositor compositor;

	private readonly DispatcherQueue? queue;

	private volatile LyricsStage? stage;

	private int pixelWidth = 1;

	private int pixelHeight = 1;

	private int rebuilds;

	private bool shown;

	private bool disposed;

	private volatile Anchor anchor = new Anchor(null, 0.0, DateTimeOffset.Now);

	private volatile Artwork? art;

	public object Root => root;

	public DesktopLyricsWords(Graphics graphics, Fonts fonts, LyricsHost lyrics, Func<MeloraSettings> settings)
	{
		this.lyrics = lyrics;
		this.settings = settings;
		this.fonts = fonts;
		compositor = graphics.Compositor;
		queue = DispatcherQueue.GetForCurrentThread();
		root = compositor.CreateSpriteVisual();
		MakeStage();
		lyrics.Changed += Poke;
	}

	private void MakeStage()
	{
		stage = LyricsStage.TryCreate(Frame, pixelWidth, pixelHeight, fonts);
		if (stage == null)
		{
			root.Brush = null;
			return;
		}
		LyricsStage made = stage;
		stage.Visible = shown;
		stage.DeviceLost += delegate
		{
			queue?.TryEnqueue(delegate
			{
				Guard.Run("desktop lyrics: device lost", delegate
				{
					Remake(made);
				});
			});
		};
		root.Brush = stage.Brush(compositor);
	}

	private void Remake(LyricsStage lostOne)
	{
		if (!disposed && stage == lostOne)
		{
			lostOne.Dispose();
			stage = null;
			root.Brush = null;
			if (++rebuilds > 3)
			{
				Log.Warn("desktop words: the graphics device keeps getting lost; no words until Melora restarts");
			}
			else
			{
				MakeStage();
			}
		}
	}

	public void Resize(double width, double height)
	{
		root.Size = new Vector2((float)Math.Max(width, 1.0), (float)Math.Max(height, 1.0));
		double scale = Monitors.Primary().Scale;
		pixelWidth = (int)Math.Round(Math.Max(width, 1.0) * scale);
		pixelHeight = (int)Math.Round(Math.Max(height, 1.0) * scale);
		stage?.Resize(pixelWidth, pixelHeight);
	}

	public void SetTrack(Track? track, Func<DateTimeOffset, double> positionAt)
	{
		DateTimeOffset now = DateTimeOffset.Now;
		anchor = new Anchor(track, (track == null) ? 0.0 : positionAt(now), now);
		Poke();
	}

	public void SetArtwork(object? artwork)
	{
		art = artwork as Artwork;
		Poke();
	}

	public void SetShown(bool shown)
	{
		this.shown = shown;
		if (stage != null)
		{
			stage.Visible = shown;
		}
	}

	private void Poke()
	{
		try
		{
			stage?.Poke();
		}
		catch (ObjectDisposedException)
		{
		}
	}

	private LyricsScene Scene(DateTimeOffset now)
	{
		return Scene(now, anchor, lyrics.Current);
	}

	private LyricsScene Scene(DateTimeOffset now, Anchor a, LyricsHost.Snapshot snap)
	{
		bool flag = a.Track?.Playing ?? false;
		MeloraSettings MeloraSettings = settings();
		double position = a.Position + (flag ? (now - a.At).TotalSeconds : 0.0) + ((a.Track != null) ? MeloraSettings.LyricsSyncSeconds : 0.0);
		LyricsStatus status = ((!(a.Track == null)) ? snap.Status : LyricsStatus.None);
		return LyricsScene.From(MeloraSettings, snap.Words, position, art, 0.0, 0.5, DesktopStyle(LyricsLook.Style(MeloraSettings.LyricsStyle)), status);
	}

	public static LyricsStyle DesktopStyle(LyricsStyle picked)
	{
		return picked;
	}

	private LyricsFrame? Frame()
	{
		Anchor anchor = this.anchor;
		LyricsHost.Snapshot current = lyrics.Current;
		if (current.Key != LyricsFeed.KeyOf(anchor.Track))
		{
			return null;
		}
		return new LyricsFrame(Scene(DateTimeOffset.Now, anchor, current), anchor.Track?.Playing ?? false);
	}

	public Task<byte[]?> RenderAsync(int pixelWidth, int pixelHeight, double scale)
	{
		using LyricsEngine lyricsEngine = new LyricsEngine(fonts);
		using LyricsViewState lyricsViewState = new LyricsViewState();
		lyricsViewState.Settle();
		return Task.FromResult(lyricsEngine.Picture(Scene(DateTimeOffset.Now), lyricsViewState, pixelWidth, pixelHeight));
	}

	public void Dispose()
	{
		disposed = true;
		lyrics.Changed -= Poke;
		stage?.Dispose();
		stage = null;
	}
}
