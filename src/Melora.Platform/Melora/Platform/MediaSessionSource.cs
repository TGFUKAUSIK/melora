using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Media;
using Windows.Foundation;
using Windows.Media;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Windows.System;

namespace Melora.Platform;

public sealed class MediaSessionSource : IDisposable
{
	private sealed class Watched
	{
		public required string Id;

		public required GlobalSystemMediaTransportControlsSession Session;

		public string Title = "";

		public string Artist = "";

		public string Album = "";

		public string AlbumArtist = "";

		public string ArtworkKey = "";

		public byte[]? Artwork;

		public byte[]? Sharp;

		public string SharpSong = "";

		public string SharpOf = "";

		public string? NotMusic;

		public string NotMusicSaid = "";

		public DateTimeOffset LastPlayed = DateTimeOffset.MinValue;

		public bool WasPlaying;

		public int PropertiesVersion;

		public TypedEventHandler<GlobalSystemMediaTransportControlsSession, MediaPropertiesChangedEventArgs>? OnProperties;

		public TypedEventHandler<GlobalSystemMediaTransportControlsSession, PlaybackInfoChangedEventArgs>? OnPlayback;

		public TypedEventHandler<GlobalSystemMediaTransportControlsSession, TimelinePropertiesChangedEventArgs>? OnTimeline;
	}

	private readonly DispatcherQueue ui;

	private readonly DispatcherQueueTimer gather;

	private readonly DispatcherQueueTimer again;

	private readonly Dictionary<string, Watched> watched = new Dictionary<string, Watched>();

	private GlobalSystemMediaTransportControlsSessionManager? events;

	private GlobalSystemMediaTransportControlsSessionManager? manager;

	private bool refreshing;

	private bool refreshAgain;

	private readonly SessionLooks looks = new SessionLooks();

	private readonly ArtworkLookup? lookup;

	private long lastRefresh = -4611686018427387904L;

	private string seen = "";

	public MediaSession? Current { get; private set; }

	public byte[]? Artwork
	{
		get
		{
			if (!(Current != null) || !watched.TryGetValue(Current.Aumid, out Watched value))
			{
				return null;
			}
			return value.Artwork;
		}
	}

	private Watched? Target
	{
		get
		{
			if (!(Current != null) || !watched.TryGetValue(Current.Aumid, out Watched value))
			{
				return watched.Values.OrderByDescending((Watched x) => x.LastPlayed).FirstOrDefault();
			}
			return value;
		}
	}

	public event Action? Changed;

	public MediaSessionSource(DispatcherQueue ui, bool sharperCovers = true, bool askForCovers = true)
	{
		this.ui = ui;
		lookup = (sharperCovers ? new ArtworkLookup
		{
			KeptOnly = !askForCovers
		} : null);
		gather = ui.CreateTimer();
		gather.Interval = TimeSpan.FromMilliseconds(30L);
		gather.IsRepeating = false;
		gather.Tick += delegate
		{
			gather.Stop();
			Rebuild();
		};
		again = ui.CreateTimer();
		again.Interval = TimeSpan.FromSeconds(1.5);
		again.IsRepeating = false;
		again.Tick += delegate
		{
			again.Stop();
			RefreshAsync();
		};
	}

	public async Task StartAsync()
	{
		events = await Task.Run(async () => await GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
		events.SessionsChanged += delegate
		{
			ui.TryEnqueue(delegate
			{
				RefreshAsync();
			});
		};
		events.CurrentSessionChanged += delegate
		{
			ui.TryEnqueue(delegate
			{
				RefreshAsync();
			});
		};
		manager = events;
		SyncSessions(manager);
		Log.Info($"media sessions: {watched.Count} at start");
	}

	public void Resync()
	{
		ui.TryEnqueue(delegate
		{
			if (!(events == null))
			{
				if (Environment.TickCount64 - lastRefresh >= 500)
				{
					RefreshAsync();
				}
				again.Stop();
				again.Start();
			}
		});
	}

	private async Task RefreshAsync()
	{
		if (events == null)
		{
			return;
		}
		if (refreshing)
		{
			refreshAgain = true;
			return;
		}
		refreshing = true;
		try
		{
			do
			{
				refreshAgain = false;
				lastRefresh = Environment.TickCount64;
				GlobalSystemMediaTransportControlsSessionManager globalSystemMediaTransportControlsSessionManager = await Task.Run(async () => await GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
				if (globalSystemMediaTransportControlsSessionManager != null)
				{
					manager = globalSystemMediaTransportControlsSessionManager;
				}
				SyncSessions(globalSystemMediaTransportControlsSessionManager);
			}
			while (refreshAgain);
		}
		catch (Exception e)
		{
			Log.Warn("media sessions", e);
		}
		finally
		{
			refreshing = false;
		}
	}

	private void Soon(Action a)
	{
		ui.TryEnqueue(delegate
		{
			try
			{
				a();
			}
			catch (Exception e)
			{
				Log.Warn("media sessions", e);
			}
		});
	}

	private void Poke()
	{
		ui.TryEnqueue(delegate
		{
			if (!gather.IsRunning)
			{
				gather.Start();
			}
		});
	}

	private void SyncSessions(GlobalSystemMediaTransportControlsSessionManager? m)
	{
		if (m == null)
		{
			if (looks.Done(complete: false))
			{
				LookAgain();
			}
			return;
		}
		SessionListing<GlobalSystemMediaTransportControlsSession> listing = SessionListing.Read(() => m.GetSessions(), (GlobalSystemMediaTransportControlsSession s) => s.SourceAppUserModelId);
		Exception failure = listing.Failure;
		if (failure != null)
		{
			Log.Warn("media sessions: one couldn't be read", failure);
		}
		if (looks.MayDrop(listing.Complete))
		{
			foreach (string item in this.watched.Keys.Where((string k) => !listing.Sessions.ContainsKey(k)).ToList())
			{
				Detach(this.watched[item]);
				this.watched.Remove(item);
			}
		}
		bool complete = listing.Complete;
		foreach (var (text2, globalSystemMediaTransportControlsSession2) in listing.Sessions)
		{
			if (this.watched.TryGetValue(text2, out Watched value) && ((object)value.Session == globalSystemMediaTransportControlsSession2 || !Stale(value.Session, globalSystemMediaTransportControlsSession2)))
			{
				continue;
			}
			Watched watched = new Watched
			{
				Id = text2,
				Session = globalSystemMediaTransportControlsSession2,
				LastPlayed = (value?.LastPlayed ?? DateTimeOffset.MinValue),
				WasPlaying = (value?.WasPlaying ?? false),
				Title = (value?.Title ?? ""),
				Artist = (value?.Artist ?? ""),
				Album = (value?.Album ?? ""),
				AlbumArtist = (value?.AlbumArtist ?? ""),
				ArtworkKey = (value?.ArtworkKey ?? ""),
				Artwork = value?.Artwork,
				Sharp = value?.Sharp,
				SharpSong = (value?.SharpSong ?? ""),
				SharpOf = (value?.SharpOf ?? ""),
				NotMusic = value?.NotMusic,
				NotMusicSaid = (value?.NotMusicSaid ?? "")
			};
			if (!Attach(watched))
			{
				complete = false;
				continue;
			}
			if (value != null)
			{
				Detach(value);
			}
			this.watched[text2] = watched;
			ReadPropertiesAsync(watched);
		}
		if (looks.Done(complete))
		{
			Log.Info("media sessions: one couldn't be read (a player closing?): looking again in a moment");
			LookAgain();
		}
		string text3 = string.Join(", ", this.watched.Keys.Order<string>(StringComparer.OrdinalIgnoreCase));
		if (text3 != seen)
		{
			Log.Info("media sessions: " + ((text3.Length > 0) ? text3 : "none"));
		}
		seen = text3;
		Poke();
	}

	private void LookAgain()
	{
		if (!again.IsRunning)
		{
			again.Start();
		}
	}

	private bool Attach(Watched w)
	{
		w.OnProperties = delegate
		{
			Soon(delegate
			{
				ReadPropertiesAsync(w);
			});
		};
		w.OnPlayback = delegate
		{
			Poke();
		};
		w.OnTimeline = delegate
		{
			Poke();
		};
		try
		{
			w.Session.MediaPropertiesChanged += w.OnProperties;
			w.Session.PlaybackInfoChanged += w.OnPlayback;
			w.Session.TimelinePropertiesChanged += w.OnTimeline;
			return true;
		}
		catch (Exception e)
		{
			Log.Warn("media session " + w.Id + ": its events", e);
			Detach(w);
			return false;
		}
	}

	private static bool Stale(GlobalSystemMediaTransportControlsSession held, GlobalSystemMediaTransportControlsSession now)
	{
		try
		{
			return held.GetPlaybackInfo().PlaybackStatus != now.GetPlaybackInfo().PlaybackStatus;
		}
		catch (Exception)
		{
			return true;
		}
	}

	private static void Detach(Watched w)
	{
		try
		{
			if (w.OnProperties != null)
			{
				w.Session.MediaPropertiesChanged -= w.OnProperties;
			}
			if (w.OnPlayback != null)
			{
				w.Session.PlaybackInfoChanged -= w.OnPlayback;
			}
			if (w.OnTimeline != null)
			{
				w.Session.TimelinePropertiesChanged -= w.OnTimeline;
			}
		}
		catch (Exception)
		{
		}
	}

	private async Task ReadPropertiesAsync(Watched w)
	{
		int version = ++w.PropertiesVersion;
		try
		{
			GlobalSystemMediaTransportControlsSessionMediaProperties globalSystemMediaTransportControlsSessionMediaProperties = await w.Session.TryGetMediaPropertiesAsync();
			if (version != w.PropertiesVersion || globalSystemMediaTransportControlsSessionMediaProperties == null)
			{
				return;
			}
			w.Title = globalSystemMediaTransportControlsSessionMediaProperties.Title ?? "";
			w.Artist = globalSystemMediaTransportControlsSessionMediaProperties.Artist ?? "";
			w.Album = globalSystemMediaTransportControlsSessionMediaProperties.AlbumTitle ?? "";
			w.AlbumArtist = globalSystemMediaTransportControlsSessionMediaProperties.AlbumArtist ?? "";
			(string App, PlayerKind Kind, int Priority) tuple = Players.Classify(w.Id);
			string item = tuple.App;
			PlayerKind item2 = tuple.Kind;
			w.NotMusic = MediaKind.Decide(w.NotMusic, w.Id, w.Title, w.Artist, w.Album, item2 == PlayerKind.Browser, Kind(globalSystemMediaTransportControlsSessionMediaProperties.PlaybackType));
			string notMusic = w.NotMusic;
			if (notMusic != null)
			{
				if (w.NotMusicSaid != Song(w) && !MediaKind.SaysNothing(w.Title, w.Artist))
				{
					Log.Info("not music (" + notMusic + "): the app's icon, no cover or lyrics lookup");
					w.NotMusicSaid = Song(w);
				}
				byte[] array = await AppIcons.TileAsync(w.Id, item);
				if (version == w.PropertiesVersion)
				{
					w.ArtworkKey = Key(array);
					w.Artwork = array;
					Poke();
				}
				return;
			}
			byte[] bytes = null;
			IRandomAccessStreamReference thumbnail = globalSystemMediaTransportControlsSessionMediaProperties.Thumbnail;
			bool flag = thumbnail != null;
			IRandomAccessStreamWithContentType stream = default(IRandomAccessStreamWithContentType);
			if (flag)
			{
				stream = await thumbnail.OpenReadAsync();
				flag = stream != null;
			}
			if (flag)
			{
				using (stream)
				{
					bytes = new byte[stream.Size];
					using DataReader reader = new DataReader(stream.GetInputStreamAt(0uL));
					await reader.LoadAsync((uint)stream.Size);
					reader.ReadBytes(bytes);
				}
				flag = SpotifyThumbnail.From(w.Id);
				byte[] cover = default(byte[]);
				if (flag)
				{
					cover = await SpotifyThumbnail.CoverAsync(bytes);
					flag = cover != null;
				}
				if (flag)
				{
					bytes = cover;
				}
			}
			if (version != w.PropertiesVersion)
			{
				return;
			}
			byte[] ask = null;
			string song = Song(w);
			if (bytes != null && bytes.Length > 0 && lookup != null && Players.Classify(w.Id).Kind == PlayerKind.Music)
			{
				string of = Key(bytes);
				if (w.Sharp != null && w.SharpSong == song && w.SharpOf == of)
				{
					bytes = w.Sharp;
				}
				else
				{
					var (array2, flag2) = await lookup.KeptAsync(w.Artist, w.Title, w.Album, bytes);
					if (version != w.PropertiesVersion)
					{
						return;
					}
					if (flag2)
					{
						ask = bytes;
					}
					if (array2 != null)
					{
						byte[] sharp;
						bytes = (sharp = array2);
						w.Sharp = sharp;
						w.SharpSong = song;
						w.SharpOf = of;
					}
				}
			}
			string text = Key(bytes);
			if (text.Length > 0 || w.Artwork == null)
			{
				w.ArtworkKey = text;
				w.Artwork = bytes;
			}
			if (ask != null)
			{
				SharpenAsync(w, song, ask);
			}
		}
		catch (Exception e)
		{
			Log.Warn("media properties of " + w.Id, e);
		}
		Poke();
	}

	private static string Key(byte[]? bytes)
	{
		if (bytes == null || bytes.Length <= 0)
		{
			return "";
		}
		return Convert.ToHexString(SHA256.HashData(bytes)).Substring(0, 16);
	}

	private static string Song(Watched w)
	{
		return $"{w.Artist}\n{w.Title}\n{w.Album}";
	}

	private static PlaybackKind Kind(MediaPlaybackType? type)
	{
		return type switch
		{
			MediaPlaybackType.Music => PlaybackKind.Music, 
			MediaPlaybackType.Video => PlaybackKind.Video, 
			MediaPlaybackType.Image => PlaybackKind.Image, 
			_ => PlaybackKind.Unknown, 
		};
	}

	private async Task SharpenAsync(Watched w, string song, byte[] local)
	{
		if (lookup == null)
		{
			return;
		}
		byte[] sharp = await lookup.FindAsync(w.Artist, w.Title, w.Album, local);
		if (sharp == null)
		{
			return;
		}
		string of = Key(local);
		Soon(delegate
		{
			Watched value;
			foreach (Watched item in ((!watched.TryGetValue(w.Id, out value) || value == w) ? new Watched[1] { w } : new Watched[2] { w, value }).Where((Watched x) => Song(x) == song && (x.ArtworkKey == of || (x.SharpOf == of && x.SharpSong == song && x.ArtworkKey == Key(x.Sharp)))))
			{
				item.Sharp = (item.Artwork = sharp);
				item.SharpSong = song;
				item.SharpOf = of;
				item.ArtworkKey = Key(sharp);
			}
			Poke();
		});
	}

	private void Rebuild()
	{
		DateTimeOffset now = DateTimeOffset.Now;
		List<MediaSession> list = new List<MediaSession>();
		foreach (var (text2, watched2) in this.watched)
		{
			try
			{
				GlobalSystemMediaTransportControlsSessionPlaybackInfo playbackInfo = watched2.Session.GetPlaybackInfo();
				GlobalSystemMediaTransportControlsSessionTimelineProperties timelineProperties = watched2.Session.GetTimelineProperties();
				if (!(playbackInfo == null) && !(timelineProperties == null))
				{
					bool flag = playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
					if (flag || watched2.WasPlaying)
					{
						watched2.LastPlayed = now;
					}
					watched2.WasPlaying = flag;
					(string App, PlayerKind Kind, int Priority) tuple = Players.Classify(text2);
					string item = tuple.App;
					PlayerKind item2 = tuple.Kind;
					int item3 = tuple.Priority;
					double num = Math.Max(0.0, (timelineProperties.EndTime - timelineProperties.StartTime).TotalSeconds);
					double num2 = timelineProperties.Position.TotalSeconds;
					if (flag && timelineProperties.LastUpdatedTime.Year > 2000)
					{
						num2 += Math.Max(0.0, (now - timelineProperties.LastUpdatedTime).TotalSeconds) * (playbackInfo.PlaybackRate ?? 1.0);
					}
					if (num > 0.0)
					{
						num2 = Math.Min(num2, num);
					}
					GlobalSystemMediaTransportControlsSessionPlaybackControls controls = playbackInfo.Controls;
					Track track = new Track(item, watched2.Title, watched2.Artist, flag, num2, num, watched2.ArtworkKey, watched2.Album, watched2.AlbumArtist, item2 == PlayerKind.Browser, (item2 == PlayerKind.Browser) ? item : "", controls != null && (controls.IsPlayPauseToggleEnabled || controls.IsPauseEnabled || controls.IsPlayEnabled), (item2 == PlayerKind.Browser || (object)controls == null || !controls.IsShuffleEnabled) ? ((bool?)null) : playbackInfo.IsShuffleActive, watched2.NotMusic != null);
					list.Add(new MediaSession(text2, item, item2, item3, track, watched2.LastPlayed));
				}
			}
			catch (Exception e)
			{
				Log.Warn("media session " + text2, e);
			}
		}
		Current = SessionPicker.Pick(list, now);
		this.Changed?.Invoke();
	}

	public void PlayPause()
	{
		Send((GlobalSystemMediaTransportControlsSession s) => s.TryTogglePlayPauseAsync());
	}

	public void Next()
	{
		Send((GlobalSystemMediaTransportControlsSession s) => s.TrySkipNextAsync());
	}

	public void Previous()
	{
		Send((GlobalSystemMediaTransportControlsSession s) => s.TrySkipPreviousAsync());
	}

	public void Seek(double seconds)
	{
		Send((GlobalSystemMediaTransportControlsSession s) => s.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(Math.Max(0.0, seconds)).Ticks));
	}

	public void SetShuffle(bool on)
	{
		Send((GlobalSystemMediaTransportControlsSession s) => s.TryChangeShuffleActiveAsync(on));
	}

	private void Send(Func<GlobalSystemMediaTransportControlsSession, IAsyncOperation<bool>> command)
	{
		Watched target = Target;
		if (target == null)
		{
			return;
		}
		GlobalSystemMediaTransportControlsSession session = target.Session;
		string id = target.Id;
		string id2 = id;
		GlobalSystemMediaTransportControlsSession s = session;
		Task.Run(async delegate
		{
			try
			{
				if (!(await command(s)))
				{
					Log.Warn(id2 + " refused a command");
				}
			}
			catch (Exception e)
			{
				Log.Warn("command to " + id2, e);
			}
		});
	}

	public void Dispose()
	{
		gather.Stop();
		again.Stop();
	}
}
