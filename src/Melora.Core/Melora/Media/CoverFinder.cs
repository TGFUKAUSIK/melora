using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;

namespace Melora.Media;

public sealed class CoverFinder
{
	private readonly CoverCache? _003Ccache_003EP;

	private readonly Io _003Cio_003EP;

	public sealed record Picture(int Width, int Height, float[] Print);

	public sealed record Io(Func<string, CancellationToken, Task<string?>> Text, Func<string, CancellationToken, Task<byte[]?>> Bytes, Func<byte[], Task<Picture?>> Read)
	{
		public Func<TimeSpan, CancellationToken, Task> Sleep { get; init; } = Task.Delay;
	}

	public sealed record SourceAnswer(CoverSource Source, bool Answered, IReadOnlyList<CoverCandidate> Found);

	private enum Ending
	{
		Found,
		None,
		NoneForNow,
		CouldNotAsk
	}

	private sealed record Outcome(Ending Ending, byte[]? Bytes = null);

	private sealed record Found(CoverCandidate Candidate, byte[] Bytes, Picture Picture);

	public const int ApplePerMinute = 18;

	public const int DeezerPerFiveSeconds = 40;

	public static readonly TimeSpan MusicBrainzGap = TimeSpan.FromSeconds(1.1);

	public const int Tries = 3;

	public static readonly TimeSpan QuietAfterFailure = TimeSpan.FromMinutes(10L);

	public static readonly TimeSpan MissingWithoutLastSource = TimeSpan.FromHours(2);

	public static readonly TimeSpan Patience = TimeSpan.FromSeconds(30L);

	public static readonly TimeSpan EnlargePatience = TimeSpan.FromSeconds(60L);

	private readonly Func<DateTimeOffset> now;

	private readonly object gate;

	private readonly Dictionary<string, Task<byte[]?>> running;

	private readonly Dictionary<string, string> newest;

	private readonly Dictionary<string, DateTimeOffset> failed;

	private readonly SemaphoreSlim turn;

	private readonly Pace apple;

	private readonly Pace deezer;

	private readonly Pace musicBrainz;

	public static readonly TimeSpan WaitForAnother = Patience + EnlargePatience + TimeSpan.FromSeconds(10L);

	public string Store { get; set; }

	public Func<byte[], CancellationToken, Task<byte[]?>>? Enlarge { get; set; }

	public bool Patient { get; set; }

	public CoverFinder(CoverCache? cache, Io io, Func<DateTimeOffset>? clock = null)
	{
		_003Ccache_003EP = cache;
		_003Cio_003EP = io;
		Store = "us";
		now = clock ?? ((Func<DateTimeOffset>)(() => DateTimeOffset.UtcNow));
		gate = new object();
		running = new Dictionary<string, Task<byte[]>>();
		newest = new Dictionary<string, string>();
		failed = new Dictionary<string, DateTimeOffset>();
		turn = new SemaphoreSlim(1, 1);
		apple = new Pace(18, TimeSpan.FromMinutes(1L));
		deezer = new Pace(40, TimeSpan.FromSeconds(5L));
		musicBrainz = new Pace(1, MusicBrainzGap);
	}

	public static string CoverKey(string artist, string title, string album)
	{
		string text = CoverMatch.Fold(CoverMatch.MainArtist(artist));
		string text2 = CoverMatch.Loose(album);
		if (text2.Length <= 0)
		{
			return "song|" + text + "|" + CoverMatch.Loose(title);
		}
		return "album|" + text + "|" + text2;
	}

	public static string SongKey(string artist, string title)
	{
		return "song|" + CoverMatch.Fold(CoverMatch.MainArtist(artist)) + "|" + CoverMatch.Loose(title);
	}

	public static string MissKey(string artist, string title)
	{
		return "miss2|" + CoverMatch.Fold(CoverMatch.MainArtist(artist)) + "|" + CoverMatch.Loose(title);
	}

	public async Task<(byte[]? Sharp, bool Ask)> KeptAsync(string artist, string title, string album, byte[] local)
	{
		_ = 2;
		try
		{
			Picture mine = await Small(artist, title, local);
			if ((object)mine == null)
			{
				return (Sharp: null, Ask: false);
			}
			if (_003Ccache_003EP == null)
			{
				return (Sharp: null, Ask: true);
			}
			string key = CoverKey(artist, title, album);
			byte[] array = await Same(_003Ccache_003EP.Load(key, now()), mine);
			if (array != null)
			{
				return (Sharp: array, Ask: false);
			}
			byte[] array2 = await Same(_003Ccache_003EP.LoadEnlarged(key, now()), mine);
			if (!_003Ccache_003EP.Missing(MissKey(artist, title), now()))
			{
				return (Sharp: array2, Ask: true);
			}
			if (array2 != null)
			{
				return (Sharp: array2, Ask: false);
			}
			return (Sharp: null, Ask: Enlargeable(mine) && !Quiet(SongKey(artist, title)));
		}
		catch (Exception ex)
		{
			Log.Warn("sharper cover: " + ex.Message);
			return (Sharp: null, Ask: false);
		}
	}

	public async Task<byte[]?> KeptByAnotherAsync(string artist, string title, string album, byte[] local, TimeSpan most, CancellationToken cancel = default(CancellationToken))
	{
		if (_003Ccache_003EP == null)
		{
			return null;
		}
		try
		{
			TaskCompletionSource kept = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			using (_003Ccache_003EP.WatchFor(CoverKey(artist, title, album), delegate
			{
				kept.TrySetResult();
			}))
			{
				byte[] item = (await KeptAsync(artist, title, album, local)).Item1;
				if (item != null)
				{
					return item;
				}
				using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
				timeout.CancelAfter(most);
				try
				{
					await kept.Task.WaitAsync(timeout.Token);
				}
				catch (OperationCanceledException)
				{
					return null;
				}
			}
			return (await KeptAsync(artist, title, album, local)).Item1;
		}
		catch (Exception ex2)
		{
			Log.Warn("sharper cover for \"" + title + "\": waiting for the running Melora's: " + ex2.Message);
			return null;
		}
	}

	public Task<byte[]?> FindAsync(string artist, string title, string album, byte[] local)
	{
		string text = SongKey(artist, title);
		string text2 = text + "|" + Convert.ToHexStringLower(SHA256.HashData(local).AsSpan(0, 8));
		lock (gate)
		{
			if (Quiet(text))
			{
				return Task.FromResult<byte[]>(null);
			}
			newest[text] = text2;
			if (running.TryGetValue(text2, out Task<byte[]> value))
			{
				return value;
			}
			value = Run(text, text2, artist, title, album, local);
			running[text2] = value;
			return value;
		}
	}

	private async Task<byte[]?> Run(string song, string run, string artist, string title, string album, byte[] local)
	{
		await Task.Yield();
		try
		{
			Picture mine = await Small(artist, title, local);
			if ((object)mine == null)
			{
				return null;
			}
			if (_003Ccache_003EP?.Missing(MissKey(artist, title), now()) ?? false)
			{
				return await Enlarged(song, run, artist, title, album, local, mine);
			}
			Outcome outcome;
			using (CancellationTokenSource cancel = new CancellationTokenSource(Patience))
			{
				await turn.WaitAsync(cancel.Token);
				try
				{
					outcome = await Ask(artist, title, album, mine, cancel.Token);
				}
				finally
				{
					turn.Release();
				}
			}
			switch (outcome.Ending)
			{
			case Ending.Found:
				_003Ccache_003EP?.Save(CoverKey(artist, title, album), outcome.Bytes, now());
				return outcome.Bytes;
			case Ending.None:
			case Ending.NoneForNow:
				if (!Newest(song, run))
				{
					return null;
				}
				_003Ccache_003EP?.SaveMissing(MissKey(artist, title), now(), (outcome.Ending == Ending.None) ? ((TimeSpan?)null) : new TimeSpan?(MissingWithoutLastSource));
				return await Enlarged(song, run, artist, title, album, local, mine);
			default:
				Failed(song);
				return null;
			}
		}
		catch (Exception ex)
		{
			Log.Warn("sharper cover for \"" + title + "\": " + ex.Message);
			Failed(song);
			return null;
		}
		finally
		{
			lock (gate)
			{
				running.Remove(run);
				if (newest.TryGetValue(song, out string value) && value == run)
				{
					newest.Remove(song);
				}
			}
		}
	}

	private async Task<Outcome> Ask(string artist, string title, string album, Picture mine, CancellationToken cancel)
	{
		bool plain = CoverMatch.Plain(mine.Print);
		HashSet<string> looked = new HashSet<string>();
		Dictionary<CoverSource, int> counts = new Dictionary<CoverSource, int>();
		List<(SourceAnswer Answer, bool Required)> asked = new List<(SourceAnswer, bool)>();
		InlineArray2<Task<SourceAnswer>> buffer = default(InlineArray2<Task<SourceAnswer>>);
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray2<Task<SourceAnswer>>, Task<SourceAnswer>>(ref buffer, 0) = AskDeezer(artist, title, titleOnly: false, cancel);
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray2<Task<SourceAnswer>>, Task<SourceAnswer>>(ref buffer, 1) = AskApple(artist, title, album, cancel);
		SourceAnswer[] array = await Task.WhenAll(global::_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<InlineArray2<Task<SourceAnswer>>, Task<SourceAnswer>>(in buffer, 2));
		asked.AddRange(array.Select((SourceAnswer a) => (a: a, true)));
		Found pick = await Pick(artist, title, album, mine, plain, array, looked, counts, cancel);
		if (pick == null || Side(pick.Picture) < 1000)
		{
			Task<SourceAnswer> task = AskDeezer(artist, title, titleOnly: true, cancel);
			InlineArray2<Task<SourceAnswer>> buffer2 = default(InlineArray2<Task<SourceAnswer>>);
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray2<Task<SourceAnswer>>, Task<SourceAnswer>>(ref buffer2, 0) = task;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray2<Task<SourceAnswer>>, Task<SourceAnswer>>(ref buffer2, 1) = AskMusicBrainz(artist, title, album, cancel);
			SourceAnswer[] array2 = await Task.WhenAll(global::_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<InlineArray2<Task<SourceAnswer>>, Task<SourceAnswer>>(in buffer2, 2));
			asked.Add((array2[0], false));
			asked.Add((array2[1], true));
			Found found = await Pick(artist, title, album, mine, plain, array2, looked, counts, cancel);
			if (found != null && (pick == null || Side(found.Picture) > Side(pick.Picture)))
			{
				pick = found;
			}
		}
		int value = counts.Values.Sum();
		if ((object)pick != null)
		{
			Found found2 = pick;
			Log.Info($"sharper cover for \"{title}\": {found2.Picture.Width}×{found2.Picture.Height} from {found2.Candidate.Source} ({value} candidates)");
			return new Outcome(Ending.Found, found2.Bytes);
		}
		List<(SourceAnswer Answer, bool Required)> required = asked.Where<(SourceAnswer, bool)>(((SourceAnswer Answer, bool Required) a) => a.Required).ToList();
		Ending ending = (required.All(((SourceAnswer Answer, bool Required) a) => a.Answer.Answered) ? Ending.None : (required.Where(((SourceAnswer Answer, bool Required) a) => a.Answer.Source != CoverSource.MusicBrainz).All(((SourceAnswer Answer, bool Required) a) => a.Answer.Answered) ? Ending.NoneForNow : Ending.CouldNotAsk));
		string value2 = string.Join(", ", new CoverSource[3]
		{
			CoverSource.Deezer,
			CoverSource.Apple,
			CoverSource.MusicBrainz
		}.Select((CoverSource s) => required.Any(((SourceAnswer Answer, bool Required) a) => a.Answer.Source == s && !a.Answer.Answered) ? $"{s} couldn't ask" : $"{s} {counts.GetValueOrDefault(s)}"));
		Log.Info($"sharper cover for \"{title}\": none that looks the same ({value2})" + ((ending == Ending.NoneForNow) ? $"; asked again in {MissingWithoutLastSource.TotalHours:0} h" : ""));
		return new Outcome(ending);
	}

	private async Task<Found?> Pick(string artist, string title, string album, Picture mine, bool plain, SourceAnswer[] answers, HashSet<string> looked, Dictionary<CoverSource, int> counts, CancellationToken cancel)
	{
		List<List<CoverCandidate>> list = new List<List<CoverCandidate>>();
		foreach (IGrouping<CoverSource, SourceAnswer> item in from a in answers
			group a by a.Source)
		{
			List<CoverCandidate> list2 = (from coverCandidate in CoverMatch.Nominate(artist, title, album, item.SelectMany((SourceAnswer a) => a.Found), plain).DistinctBy((CoverCandidate coverCandidate) => coverCandidate.ArtworkUrl)
				where !looked.Contains(coverCandidate.ArtworkUrl)
				select coverCandidate).ToList();
			counts[item.Key] = counts.GetValueOrDefault(item.Key) + list2.Count;
			List<CoverCandidate> list3 = list2.Take(3).ToList();
			foreach (CoverCandidate item2 in list3)
			{
				looked.Add(item2.ArtworkUrl);
			}
			if (list3.Count > 0)
			{
				list.Add(list3);
			}
		}
		List<CoverCandidate> list4 = (await Task.WhenAll(list.Select(async delegate(List<CoverCandidate> list5)
		{
			foreach (CoverCandidate c2 in list5)
			{
				(byte[], Picture)? tuple2 = await PictureAsync(c2.ArtworkUrl, cancel);
				if (tuple2.HasValue)
				{
					(byte[], Picture) valueOrDefault = tuple2.GetValueOrDefault();
					if (CoverMatch.LooksAlike(mine.Print, valueOrDefault.Item2.Print, Limit(c2)))
					{
						return c2;
					}
				}
			}
			return (CoverCandidate)null;
		}))).OfType<CoverCandidate>().OrderBy(CoverMatch.Compilation).ThenByDescending((CoverCandidate coverCandidate) => coverCandidate.BigSide)
			.ToList();
		Found best = null;
		(byte[] Bytes, Picture Picture) big = default((byte[] Bytes, Picture Picture));
		foreach (CoverCandidate c in list4)
		{
			bool flag = c.BigUrl == null;
			if (!flag)
			{
				(byte[], Picture)? tuple = await PictureAsync(c.BigUrl, cancel);
				int num;
				if (tuple.HasValue)
				{
					big = tuple.GetValueOrDefault();
					num = ((1 == 0) ? 1 : 0);
				}
				else
				{
					num = 1;
				}
				flag = (byte)num != 0;
			}
			if (!flag && Larger(big.Picture, mine) && CoverMatch.LooksAlike(mine.Print, big.Picture.Print, Limit(c)))
			{
				if (best == null || Side(big.Picture) > Side(best.Picture))
				{
					best = new Found(c, big.Bytes, big.Picture);
				}
				if (Side(big.Picture) >= 1000)
				{
					break;
				}
				big = default((byte[], Picture));
			}
		}
		return best;
		double Limit(CoverCandidate c2)
		{
			return CoverMatch.Limit(CoverMatch.Agree(artist, title, album, c2));
		}
	}

	public async Task<(byte[] Bytes, Picture Picture)?> PictureAsync(string url, CancellationToken cancel)
	{
		bool flag = !CoverSources.Allowed(url);
		byte[] bytes = default(byte[]);
		if (!flag)
		{
			bytes = await _003Cio_003EP.Bytes(url, cancel);
			flag = bytes == null;
		}
		if (flag)
		{
			return null;
		}
		Picture picture = await _003Cio_003EP.Read(bytes);
		return ((object)picture != null) ? new(byte[], Picture)?((bytes, picture)) : (((byte[], Picture)?)null);
	}

	public async Task<SourceAnswer> NominateAsync(CoverSource source, string artist, string title, string album, CancellationToken cancel)
	{
		SourceAnswer answer = source switch
		{
			CoverSource.Deezer => await AskDeezer(artist, title, titleOnly: false, cancel), 
			CoverSource.Apple => await AskApple(artist, title, album, cancel), 
			_ => await AskMusicBrainz(artist, title, album, cancel), 
		};
		List<CoverCandidate> list = CoverMatch.Nominate(artist, title, album, answer.Found).DistinctBy((CoverCandidate c) => c.ArtworkUrl).ToList();
		if (source == CoverSource.Deezer && list.Count == 0)
		{
			SourceAnswer sourceAnswer = await AskDeezer(artist, title, titleOnly: true, cancel);
			list = CoverMatch.Nominate(artist, title, album, sourceAnswer.Found).DistinctBy((CoverCandidate c) => c.ArtworkUrl).ToList();
			answer = answer with
			{
				Answered = (answer.Answered || sourceAnswer.Answered)
			};
		}
		return answer with
		{
			Found = list
		};
	}

	public async Task<SourceAnswer> NominateByTitleAsync(string artist, string title, string album, CancellationToken cancel)
	{
		SourceAnswer sourceAnswer = await AskDeezer(artist, title, titleOnly: true, cancel);
		return sourceAnswer with
		{
			Found = CoverMatch.Nominate(artist, title, album, sourceAnswer.Found).DistinctBy((CoverCandidate c) => c.ArtworkUrl).ToList()
		};
	}

	private async Task<SourceAnswer> AskDeezer(string artist, string title, bool titleOnly, CancellationToken cancel)
	{
		string words = (titleOnly ? CoverMatch.Bare(title) : CoverMatch.Words(artist, title));
		if (words.Length == 0 || (titleOnly && words == CoverMatch.Words(artist, title)))
		{
			return new SourceAnswer(CoverSource.Deezer, Answered: true, Array.Empty<CoverCandidate>());
		}
		if (!(await Turn(deezer, TimeSpan.FromSeconds(2L), cancel)))
		{
			return new SourceAnswer(CoverSource.Deezer, Answered: false, Array.Empty<CoverCandidate>());
		}
		string text = await _003Cio_003EP.Text(CoverSources.DeezerUrl(words), cancel);
		List<CoverCandidate> list = ((text != null) ? CoverSources.ParseDeezer(text) : null);
		return new SourceAnswer(CoverSource.Deezer, list != null, list ?? new List<CoverCandidate>());
	}

	private async Task<SourceAnswer> AskApple(string artist, string title, string album, CancellationToken cancel)
	{
		string words = CoverMatch.Words(artist, title);
		string text = CoverSources.Store(Store);
		List<string> urls = new List<string> { CoverSources.AppleUrl(words, text) };
		if (text != "us")
		{
			urls.Add(CoverSources.AppleUrl(words, "us"));
		}
		string text2 = CoverMatch.Bare(album);
		if (text2 != null && text2.Length > 0)
		{
			urls.Add(CoverSources.AppleUrl((CoverMatch.MainArtist(artist) + " " + text2).Trim(), text, albums: true));
		}
		List<string> go = new List<string>();
		foreach (string url in urls)
		{
			if (await Turn(apple, TimeSpan.Zero, cancel))
			{
				go.Add(url);
				continue;
			}
			break;
		}
		List<CoverCandidate>[] source = await Task.WhenAll(go.Select(async delegate(string arg)
		{
			string text3 = await _003Cio_003EP.Text(arg, cancel);
			return (text3 != null) ? CoverSources.ParseApple(text3) : null;
		}));
		bool answered = go.Count == urls.Count && source.All((List<CoverCandidate> x) => x != null);
		return new SourceAnswer(CoverSource.Apple, answered, source.OfType<List<CoverCandidate>>().SelectMany((List<CoverCandidate> x) => x).ToList());
	}

	private async Task<SourceAnswer> AskMusicBrainz(string artist, string title, string album, CancellationToken cancel)
	{
		List<CoverCandidate> found = await MusicBrainz(CoverSources.MusicBrainzUrl(artist, title), cancel);
		if (found == null)
		{
			return new SourceAnswer(CoverSource.MusicBrainz, Answered: false, Array.Empty<CoverCandidate>());
		}
		bool flag = CoverMatch.Nominate(artist, title, album, found).Count == 0;
		List<CoverCandidate> more = default(List<CoverCandidate>);
		if (flag)
		{
			more = await MusicBrainz(CoverSources.MusicBrainzUrl("", title), cancel);
			flag = more != null;
		}
		if (flag)
		{
			found.AddRange(more);
		}
		return new SourceAnswer(CoverSource.MusicBrainz, Answered: true, found);
	}

	private async Task<List<CoverCandidate>?> MusicBrainz(string url, CancellationToken cancel)
	{
		for (int attempt = 0; attempt < (Patient ? 6 : 3); attempt++)
		{
			if (attempt > 0)
			{
				await _003Cio_003EP.Sleep(TimeSpan.FromSeconds(attempt), cancel);
			}
			if (!(await Turn(musicBrainz, TimeSpan.FromSeconds(3L), cancel)))
			{
				return null;
			}
			string text = await _003Cio_003EP.Text(url, cancel);
			if (text != null)
			{
				return CoverSources.ParseMusicBrainz(text);
			}
		}
		return null;
	}

	private async Task<bool> Turn(Pace pace, TimeSpan most, CancellationToken cancel)
	{
		while (true)
		{
			TimeSpan timeSpan = pace.Take(now());
			if (timeSpan <= TimeSpan.Zero)
			{
				return true;
			}
			if (!Patient && timeSpan > most)
			{
				break;
			}
			await _003Cio_003EP.Sleep(timeSpan, cancel);
		}
		return false;
	}

	private async Task<byte[]?> Enlarged(string song, string run, string artist, string title, string album, byte[] local, Picture mine)
	{
		if (!Newest(song, run))
		{
			return null;
		}
		string key = CoverKey(artist, title, album);
		byte[] array = await Same(_003Ccache_003EP?.LoadEnlarged(key, now()), mine);
		if (array != null)
		{
			return array;
		}
		if (!Enlargeable(mine))
		{
			return null;
		}
		try
		{
			using CancellationTokenSource cancel = new CancellationTokenSource(EnlargePatience);
			byte[] big = await Enlarge(local, cancel.Token);
			if (big != null)
			{
				Picture picture = await _003Cio_003EP.Read(big);
				if ((object)picture != null && Larger(picture, mine) && CoverMatch.LooksAlike(mine.Print, picture.Print))
				{
					Log.Info($"sharper cover for \"{title}\": none found, the player's enlarged to {picture.Width}×{picture.Height}");
					_003Ccache_003EP?.SaveEnlarged(key, big, now());
					return big;
				}
				Log.Warn("sharper cover for \"" + title + "\": the enlarged one isn't bigger, or not the same picture");
			}
		}
		catch (Exception ex)
		{
			Log.Warn("sharper cover for \"" + title + "\": enlarging: " + ex.Message);
		}
		Failed(song);
		return null;
	}

	private bool Enlargeable(Picture mine)
	{
		if (Enlarge != null)
		{
			return CoverEnlargement.Worth(mine.Width, mine.Height);
		}
		return false;
	}

	private async Task<Picture?> Small(string artist, string title, byte[] local)
	{
		if (CoverMatch.Fold(artist).Length == 0 || CoverMatch.Loose(title).Length == 0 || local.Length == 0)
		{
			return null;
		}
		Picture picture = await _003Cio_003EP.Read(local);
		return (picture != null && Side(picture) < 600) ? picture : null;
	}

	private async Task<byte[]?> Same(byte[]? bytes, Picture mine)
	{
		bool flag = bytes != null;
		Picture picture = default(Picture);
		if (flag)
		{
			picture = await _003Cio_003EP.Read(bytes);
			flag = (object)picture != null;
		}
		return (flag && CoverMatch.LooksAlike(mine.Print, picture.Print) && Larger(picture, mine)) ? bytes : null;
	}

	private static int Side(Picture p)
	{
		return Math.Max(p.Width, p.Height);
	}

	private static bool Larger(Picture big, Picture small)
	{
		return Side(big) > Side(small);
	}

	private void Failed(string song)
	{
		lock (gate)
		{
			failed[song] = now();
		}
	}

	private bool Quiet(string song)
	{
		lock (gate)
		{
			DateTimeOffset value;
			return failed.TryGetValue(song, out value) && now() - value < QuietAfterFailure;
		}
	}

	private bool Newest(string song, string run)
	{
		lock (gate)
		{
			string value;
			return newest.TryGetValue(song, out value) && value == run;
		}
	}
}
