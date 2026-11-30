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

		public bool Video;

		public WholeSecondClock Clock = new WholeSecondClock();

		public MediaSession? Shown;

		public DateTimeOffset ShownAt;

		public bool Named;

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

	private readonly DispatcherQueueTimer release;

	private readonly Dictionary<string, Watched> watched = new Dictionary<string, Watched>();

	private readonly SessionHold hold = new SessionHold();

	private readonly Dictionary<string, Watched> left = new Dictionary<string, Watched>();

	private GlobalSystemMediaTransportControlsSessionManager? events;

	private GlobalSystemMediaTransportControlsSessionManager? manager;

	private bool refreshing;

	private bool refreshAgain;

	private readonly SessionLooks looks = new SessionLooks();

	private readonly ArtworkLookup? lookup;

	private long lastRefresh = -4611686018427387904L;

	private string seen = "";

	private AppleMusicScrubber? scrubber;

	public MediaSession? Current { get; private set; }

	public bool BrowserVideos { get; set; } = true;

	public byte[]? Artwork
	{
		get
		{
			MediaSession current = Current;
			if ((object)current == null)
			{
				return null;
			}
			return ShownFrom(current.Aumid)?.Artwork;
		}
	}

	private Watched? Target
	{
		get
		{
			if (!(Current != null) || !watched.TryGetValue(Current.Aumid, out Watched value))
			{
				if (!(Current != null) || !hold.Holds(Current.Aumid, DateTimeOffset.Now))
				{
					return watched.Values.OrderByDescending((Watched x) => x.LastPlayed).FirstOrDefault();
				}
				return null;
			}
			return value;
		}
	}

	public TimeSpan? SeekHold
	{
		get
		{
			Watched target = Target;
			if (target == null || !AppleMusicSeek.ThroughScrubber(target.Id, PositionEnabled(target.Session)) || !Length(target.Session).HasValue)
			{
				return null;
			}
			return AppleMusicSeek.Hold;
		}
	}

	public event Action? Changed;

	private Watched? ShownFrom(string id)
	{
		if (!watched.TryGetValue(id, out Watched value) || (!value.Named && left.ContainsKey(id)))
		{
			if (!left.TryGetValue(id, out Watched value2))
			{
				return value;
			}
			return value2;
		}
		return value;
	}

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
		release = ui.CreateTimer();
		release.IsRepeating = false;
		release.Tick += delegate
		{
			release.Stop();
			Rebuild();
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
				Watched watched = this.watched[item];
				Detach(watched);
				this.watched.Remove(item);
				if (hold.Gone(watched.Shown, watched.ShownAt, DateTimeOffset.Now))
				{
					left[item] = watched;
				}
			}
		}
		bool complete = listing.Complete;
		foreach (var (text2, globalSystemMediaTransportControlsSession2) in listing.Sessions)
		{
			if (this.watched.TryGetValue(text2, out Watched value) && ((object)value.Session == globalSystemMediaTransportControlsSession2 || !Stale(value.Session, globalSystemMediaTransportControlsSession2)))
			{
				continue;
			}
			left.TryGetValue(text2, out Watched value2);
			Watched watched2 = new Watched
			{
				Id = text2,
				Session = globalSystemMediaTransportControlsSession2,
				LastPlayed = ((value ?? value2)?.LastPlayed ?? DateTimeOffset.MinValue),
				WasPlaying = ((value ?? value2)?.WasPlaying ?? false),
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
				NotMusicSaid = (value?.NotMusicSaid ?? ""),
				Video = (value?.Video ?? (Players.Classify(text2).Kind == PlayerKind.Browser)),
				Clock = ((value ?? value2)?.Clock ?? WholeSecondClock.For(text2))
			};
			if (!Attach(watched2))
			{
				complete = false;
				continue;
			}
			if (value != null)
			{
				Detach(value);
			}
			this.watched[text2] = watched2;
			ReadPropertiesAsync(watched2);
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
			if (AppleMusicSeek.IsAppleMusic(w.Id))
			{
				scrubber?.Changed();
			}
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
			if (!w.Named && MediaKind.Settled(Players.Classify(w.Id).Kind == PlayerKind.Browser, w.Title, w.Artist, w.Album))
			{
				w.Named = true;
				Soon(delegate
				{
					if (watched.TryGetValue(w.Id, out Watched value) && value == w)
					{
						hold.Back(w.Id);
					}
				});
			}
			var (app, playerKind, _) = Players.Classify(w.Id);
			w.NotMusic = MediaKind.Decide(w.NotMusic, w.Id, w.Title, w.Artist, w.Album, playerKind == PlayerKind.Browser, Kind(globalSystemMediaTransportControlsSessionMediaProperties.PlaybackType));
			w.Video = MediaKind.IsVideo(playerKind == PlayerKind.Browser, w.NotMusic, w.Title, w.Artist, w.Video);
			string notMusic = w.NotMusic;
			if (notMusic != null)
			{
				if (w.NotMusicSaid != Song(w) && !MediaKind.SaysNothing(w.Title, w.Artist))
				{
					Log.Info("not music (" + notMusic + "): the app's icon, no cover or lyrics lookup");
					w.NotMusicSaid = Song(w);
				}
				byte[] array = await AppIcons.TileAsync(w.Id, app);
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
			if (bytes != null && bytes.Length > 0 && lookup != null && !w.Video)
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
						Watched obj = w;
						byte[] sharp;
						bytes = (sharp = array2);
						obj.Sharp = sharp;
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
		List<MediaSession> list2 = hold.At(now);
		foreach (MediaSession item4 in list2)
		{
			if (!this.watched.TryGetValue(item4.Aumid, out Watched value) || !value.Named)
			{
				list.Add(item4);
			}
		}
		foreach (string item5 in left.Keys.Where((string k) => !hold.Holds(k, now)).ToList())
		{
			left.Remove(item5);
		}
		release.Stop();
		DateTimeOffset? next = hold.Next;
		if (next.HasValue)
		{
			DateTimeOffset valueOrDefault = next.GetValueOrDefault();
			TimeSpan timeSpan = valueOrDefault - now;
			release.Interval = ((timeSpan > TimeSpan.FromMilliseconds(10L)) ? timeSpan : TimeSpan.FromMilliseconds(10L));
			release.Start();
		}
		foreach (KeyValuePair<string, Watched> item6 in this.watched)
		{
			item6.Deconstruct(out var key, out var value2);
			string id = key;
			Watched watched = value2;
			if (!watched.Named && list2.Any((MediaSession h) => h.Aumid == id))
			{
				continue;
			}
			try
			{
				GlobalSystemMediaTransportControlsSessionPlaybackInfo playbackInfo = watched.Session.GetPlaybackInfo();
				GlobalSystemMediaTransportControlsSessionTimelineProperties timelineProperties = watched.Session.GetTimelineProperties();
				if (!(playbackInfo == null) && !(timelineProperties == null))
				{
					bool flag = playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
					if (flag || watched.WasPlaying)
					{
						watched.LastPlayed = now;
					}
					watched.WasPlaying = flag;
					(string App, PlayerKind Kind, int Priority) tuple = Players.Classify(id);
					string item = tuple.App;
					PlayerKind item2 = tuple.Kind;
					int item3 = tuple.Priority;
					double num = Math.Max(0.0, (timelineProperties.EndTime - timelineProperties.StartTime).TotalSeconds);
					double num2 = watched.Clock.Position(Song(watched), timelineProperties.Position.TotalSeconds, timelineProperties.LastUpdatedTime, flag, playbackInfo.PlaybackRate ?? 1.0, now);
					if (num > 0.0)
					{
						num2 = Math.Min(num2, num);
					}
					GlobalSystemMediaTransportControlsSessionPlaybackControls controls = playbackInfo.Controls;
					Track track = new Track(item, watched.Title, watched.Artist, flag, num2, num, watched.ArtworkKey, watched.Album, watched.AlbumArtist, watched.Video, watched.Video ? item : "", controls != null && (controls.IsPlayPauseToggleEnabled || controls.IsPauseEnabled || controls.IsPlayEnabled), (item2 == PlayerKind.Browser || (object)controls == null || !controls.IsShuffleEnabled) ? ((bool?)null) : playbackInfo.IsShuffleActive, watched.NotMusic != null);
					MediaSession mediaSession = new MediaSession(id, item, item2, item3, track, watched.LastPlayed);
					value2 = watched;
					MediaSession shown = mediaSession;
					DateTimeOffset shownAt = now;
					watched.Shown = shown;
					value2.ShownAt = shownAt;
					list.Add(mediaSession);
				}
			}
			catch (Exception e)
			{
				Log.Warn("media session " + id, e);
			}
		}
		if (!BrowserVideos)
		{
			list.RemoveAll((MediaSession s) => s.Kind == PlayerKind.Browser && s.Track.Video);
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

	public void SetShuffle(bool on)
	{
		Send((GlobalSystemMediaTransportControlsSession s) => s.TryChangeShuffleActiveAsync(on));
	}

	public void Seek(double seconds)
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
		seconds = Math.Max(0.0, seconds);
		long ticks = TimeSpan.FromSeconds(seconds).Ticks;
		if (AppleMusicSeek.ThroughScrubber(id2, PositionEnabled(s)))
		{
			double? num = Length(s);
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				(scrubber ?? (scrubber = new AppleMusicScrubber())).Seek(new AppleMusicScrubber.Request(seconds, valueOrDefault, () => Probe(s), Controls));
				return;
			}
		}
		Controls();
		void Controls()
		{
			Run(s, id2, (GlobalSystemMediaTransportControlsSession x) => x.TryChangePlaybackPositionAsync(ticks));
		}
	}

	private static bool PositionEnabled(GlobalSystemMediaTransportControlsSession s)
	{
		try
		{
			return s.GetPlaybackInfo()?.Controls?.IsPlaybackPositionEnabled ?? true;
		}
		catch (Exception)
		{
			return true;
		}
	}

	private static double? Length(GlobalSystemMediaTransportControlsSession s)
	{
		try
		{
			GlobalSystemMediaTransportControlsSessionTimelineProperties timelineProperties = s.GetTimelineProperties();
			double? result;
			if ((object)timelineProperties != null)
			{
				double totalSeconds = (timelineProperties.EndTime - timelineProperties.StartTime).TotalSeconds;
				if (totalSeconds > 0.0)
				{
					result = totalSeconds;
					goto IL_0041;
				}
			}
			result = null;
			goto IL_0041;
			IL_0041:
			return result;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static AppleMusicScrubber.Reading? Probe(GlobalSystemMediaTransportControlsSession s)
	{
		try
		{
			GlobalSystemMediaTransportControlsSessionTimelineProperties timelineProperties = s.GetTimelineProperties();
			GlobalSystemMediaTransportControlsSessionPlaybackInfo playbackInfo = s.GetPlaybackInfo();
			GlobalSystemMediaTransportControlsSessionTimelineProperties globalSystemMediaTransportControlsSessionTimelineProperties = timelineProperties;
			if (globalSystemMediaTransportControlsSessionTimelineProperties == null || playbackInfo == null)
			{
				return null;
			}
			return new AppleMusicScrubber.Reading(globalSystemMediaTransportControlsSessionTimelineProperties.Position.TotalSeconds, globalSystemMediaTransportControlsSessionTimelineProperties.LastUpdatedTime, playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing, Math.Max(0.0, (globalSystemMediaTransportControlsSessionTimelineProperties.EndTime - globalSystemMediaTransportControlsSessionTimelineProperties.StartTime).TotalSeconds));
		}
		catch (Exception)
		{
			return null;
		}
	}

	private void Send(Func<GlobalSystemMediaTransportControlsSession, IAsyncOperation<bool>> command)
	{
		Watched target = Target;
		if (target != null)
		{
			Run(target.Session, target.Id, command);
		}
	}

	private static void Run(GlobalSystemMediaTransportControlsSession s, string id, Func<GlobalSystemMediaTransportControlsSession, IAsyncOperation<bool>> command)
	{
		Task.Run(async delegate
		{
			try
			{
				if (!(await command(s)))
				{
					Log.Warn(id + " refused a command");
				}
			}
			catch (Exception e)
			{
				Log.Warn("command to " + id, e);
			}
		});
	}

	public void Dispose()
	{
		gather.Stop();
		again.Stop();
		release.Stop();
		scrubber?.Dispose();
	}
}
