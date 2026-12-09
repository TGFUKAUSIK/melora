using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls;
using Melora.Diagnostics;
using Melora.Ipc;
using Melora.Lyrics;
using Melora.Media;
using Melora.Rendering;
using Melora.Rendering.Lyrics;
using Melora.Settings;
using WinRT;

namespace Melora.Ui.Mini;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class LyricsPreview : Grid
{
	private sealed record Live(MeloraSettings Settings, TrackState? Track, IReadOnlyList<LyricWord> Words, Artwork? Art);

	private readonly SwapChainPanel panel = new SwapChainPanel();

	private LyricsStage? stage;

	private volatile Live live;

	private string lyricsFor = "";

	private string artFor = "";

	private bool shown = true;

	private bool lyricsReading;

	private bool lyricsKept;

	private long lyricsLookedAt;

	private bool making;

	private int rebuilds;

	private static readonly Guid SwapChainPanelNative = new Guid("63aad0b8-7c24-40ff-85a8-640d944cc325");

	public LyricsPreview(MeloraSettings settings)
	{
		live = new Live(settings, null, Array.Empty<LyricWord>(), null);
		base.Children.Add(panel);
		panel.Loaded += delegate
		{
			Start();
		};
		panel.Unloaded += delegate
		{
			Stop();
		};
		panel.SizeChanged += delegate
		{
			Resize();
		};
		panel.CompositionScaleChanged += delegate
		{
			Resize();
		};
	}

	public void Update(MeloraSettings settings)
	{
		UiMessage state = App.State;
		live = live with
		{
			Settings = settings,
			Track = state.Track
		};
		Track track = state.Track?.Track;
		string text = ((track == null || track.Video || track.NotMusic) ? "" : (track.Title + "|" + track.Artist));
		if (text != lyricsFor)
		{
			lyricsFor = text;
			lyricsKept = false;
			live = live with
			{
				Words = Array.Empty<LyricWord>()
			};
			if (track != null && text.Length > 0)
			{
				LoadLyrics(track.Title, track.Artist, text);
			}
		}
		else if (track != null && text.Length > 0 && !lyricsKept && !lyricsReading && Environment.TickCount64 - lyricsLookedAt > 2000)
		{
			LoadLyrics(track.Title, track.Artist, text);
		}
		string text2 = state.Track?.ArtworkKey ?? "";
		if (text2 != artFor)
		{
			artFor = text2;
			live = live with
			{
				Art = null
			};
			byte[] artwork = state.Artwork;
			if (artwork != null && text2.Length > 0)
			{
				LoadArt(artwork, text2);
			}
		}
		stage?.Poke();
	}

	public void Seen(bool on)
	{
		shown = on;
		if (stage != null)
		{
			stage.Visible = on;
		}
	}

	private async Task LoadLyrics(string title, string artist, string key)
	{
		lyricsReading = true;
		lyricsLookedAt = Environment.TickCount64;
		LyricsLookup.Result result;
		try
		{
			result = await Task.Run(() => new LyricsCache(LyricsCache.DefaultFolder).Load(title, artist));
		}
		finally
		{
			lyricsReading = false;
		}
		if (!(key != lyricsFor))
		{
			lyricsKept = result != null;
			if ((object)result != null && result.Status == LyricsStatus.Synced)
			{
				live = live with
				{
					Words = WordTiming.Words(result.Lines)
				};
			}
			stage?.Poke();
		}
	}

	private async Task LoadArt(byte[] bytes, string key)
	{
		Artwork art = await Artwork.DecodeAsync(bytes, key, 1600);
		if (!(key != artFor))
		{
			live = live with
			{
				Art = art
			};
			stage?.Poke();
		}
	}

	private LyricsFrame? Frame()
	{
		Live live = this.live;
		DateTimeOffset now = DateTimeOffset.Now;
		int num;
		IReadOnlyList<LyricWord> words;
		if (live.Words.Count > 0)
		{
			TrackState track = live.Track;
			if ((object)track != null)
			{
				Track track2 = track.Track;
				if ((object)track2 != null)
				{
					num = (track2.Playing ? 1 : 0);
					if (num == 0)
					{
						goto IL_0046;
					}
					words = live.Words;
					goto IL_0053;
				}
			}
			num = 0;
		}
		else
		{
			num = 0;
		}
		goto IL_0046;
		IL_0046:
		words = WordDemo.Words;
		goto IL_0053;
		IL_0053:
		IReadOnlyList<LyricWord> words2 = words;
		double position = ((num != 0) ? (live.Track.Position + (double)(now.ToUnixTimeMilliseconds() - live.Track.AtUnixMs) / 1000.0 + LyricsOffset.For(live.Settings, live.Track.Track?.Title, live.Track.Track?.Artist)) : (WordDemo.Position(now) + live.Settings.LyricsSyncSeconds));
		return new LyricsFrame(LyricsScene.From(live.Settings, words2, position, live.Art, 0.0), Running: true);
	}

	private (int w, int h) Pixels()
	{
		return (w: (int)Math.Ceiling(panel.ActualWidth * (double)panel.CompositionScaleX), h: (int)Math.Ceiling(panel.ActualHeight * (double)panel.CompositionScaleY));
	}

	private async void Start()
	{
		if (stage != null || making || MiniShell.PosedDark.HasValue)
		{
			return;
		}
		(int, int) tuple = Pixels();
		int w = tuple.Item1;
		int h = tuple.Item2;
		making = true;
		LyricsStage made = null;
		try
		{
			made = await Task.Run(() => LyricsStage.TryCreate(Frame, Math.Max(w, 1), Math.Max(h, 1)));
		}
		catch (Exception e)
		{
			Log.Error("lyrics preview", e);
		}
		finally
		{
			making = false;
		}
		if (made == null)
		{
			return;
		}
		if (!panel.IsLoaded || stage != null)
		{
			Let(made);
			return;
		}
		stage = made;
		stage.SetScale(panel.CompositionScaleX);
		stage.Visible = shown;
		DispatcherQueue ui = base.DispatcherQueue;
		stage.DeviceLost += delegate
		{
			ui.TryEnqueue(delegate
			{
				Lost(made);
			});
		};
		if (!SetSwapChain(panel, stage.SwapChain))
		{
			stage = null;
			Let(made);
		}
		else
		{
			Resize();
		}
	}

	private static void Let(LyricsStage old)
	{
		Task.Run((Action)old.Dispose);
	}

	private void Lost(LyricsStage lostOne)
	{
		if (stage == lostOne)
		{
			Stop();
			if (++rebuilds > 3)
			{
				Log.Warn("lyrics preview: the graphics device keeps getting lost; no preview");
			}
			else if (panel.IsLoaded)
			{
				Start();
			}
		}
	}

	private void Stop()
	{
		if (stage != null)
		{
			SetSwapChain(panel, 0);
			Let(stage);
			stage = null;
		}
	}

	private void Resize()
	{
		if (stage != null)
		{
			var (w, h) = Pixels();
			stage.SetScale(panel.CompositionScaleX);
			stage.Resize(w, h);
		}
	}

	private unsafe static bool SetSwapChain(SwapChainPanel panel, nint swapChain)
	{
		try
		{
			nint thisPtr = ((IWinRTObject)panel).NativeObject.ThisPtr;
			Guid iid = SwapChainPanelNative;
			int num = Marshal.QueryInterface(thisPtr, in iid, out var ppv);
			if (num < 0)
			{
				Log.Warn($"lyrics preview: no ISwapChainPanelNative (0x{num:X8})");
				return false;
			}
			try
			{
				num = ((delegate* unmanaged[Stdcall]<nint, nint, int>)(*(IntPtr*)((nint)(*(IntPtr*)ppv) + (nint)3 * (nint)sizeof(nint))))(ppv, swapChain);
				if (num < 0)
				{
					Log.Warn($"lyrics preview: SetSwapChain failed (0x{num:X8})");
				}
				return num >= 0;
			}
			finally
			{
				Marshal.Release(ppv);
			}
		}
		catch (Exception e)
		{
			Log.Error("lyrics preview", e);
			return false;
		}
	}
}
