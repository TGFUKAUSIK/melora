using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Media;

namespace Melora.Lyrics;

public sealed class LyricsFeed
{
	public delegate Task<LyricsLookup.Result> Finder(string title, string artist, double duration, CancellationToken cancel);

	public static readonly TimeSpan[] Retries = new TimeSpan[4]
	{
		TimeSpan.FromSeconds(20L),
		TimeSpan.FromMinutes(1L),
		TimeSpan.FromMinutes(3L),
		TimeSpan.FromMinutes(10L)
	};

	public static readonly TimeSpan LengthWait = TimeSpan.FromSeconds(1.5);

	private readonly Finder find;

	private readonly LyricsCache? cache;

	private readonly Func<TimeSpan, Action, IDisposable> after;

	private readonly Dictionary<string, LyricsLookup.Result> found = new Dictionary<string, LyricsLookup.Result>();

	private string key = "";

	private IDisposable? retry;

	private CancellationTokenSource? asking;

	private Track? waiting;

	private Track? latest;

	private bool latestKnown;

	private readonly HashSet<string> rechecked = new HashSet<string>();

	private LyricsLookup.Result? recheckWaits;

	private string? checking;

	private string toldFor = "";

	public string Key => key;

	public IReadOnlyList<LyricLine> Lines { get; private set; } = Array.Empty<LyricLine>();

	public IReadOnlyList<LyricWord> Words { get; private set; } = Array.Empty<LyricWord>();

	public LyricsStatus Status { get; private set; }

	public string Step { get; private set; } = "";

	public event Action? Changed;

	public static string KeyOf(Track? t)
	{
		if (!(t == null) && !t.Video && !t.NotMusic && !string.IsNullOrWhiteSpace(t.Title))
		{
			return t.Title + "|" + t.Artist;
		}
		return "";
	}

	public LyricsFeed(Finder find, LyricsCache? cache, Func<TimeSpan, Action, IDisposable> after)
	{
		this.find = find;
		this.cache = cache;
		this.after = after;
	}

	public void Follow(Track? t, bool lengthKnown = true)
	{
		string k = KeyOf(t);
		if (t == null || k.Length == 0)
		{
			Cancel();
			waiting = null;
			recheckWaits = null;
			latest = null;
			key = "";
			Set(Array.Empty<LyricLine>(), LyricsStatus.None, "");
			return;
		}
		latest = t;
		lengthKnown = lengthKnown && t.Duration > 0.0;
		latestKnown = lengthKnown;
		if (k == key)
		{
			LyricsLookup.Result result = recheckWaits;
			if ((object)result != null && lengthKnown)
			{
				recheckWaits = null;
				Recheck(t, k, result);
			}
			else if (!(waiting == null))
			{
				if (lengthKnown)
				{
					waiting = null;
					Fetch(t, 0);
				}
				else
				{
					waiting = t;
				}
			}
			return;
		}
		key = k;
		waiting = null;
		recheckWaits = null;
		if (!lengthKnown && Kept(k, t) == null)
		{
			Cancel();
			waiting = t;
			Set(Array.Empty<LyricLine>(), LyricsStatus.Loading, "");
			retry = after(LengthWait, delegate
			{
				if (!(key != k))
				{
					Track track = waiting;
					if ((object)track != null)
					{
						waiting = null;
						Fetch(track, 0, lengthKnown: false);
					}
				}
			});
		}
		else
		{
			Fetch(t, 0, lengthKnown);
		}
	}

	/// <summary>Drops the in-memory entry for a song (the disk cache is the
	/// caller's to delete); pair with Refresh to refetch under a new pin.</summary>
	public void Invalidate(string k)
	{
		found.Remove(k);
	}

	public void Refresh()
	{
		if (latest != null)
		{
			key = "";
			Follow(latest, latestKnown);
		}
	}

	private void Cancel()
	{
		retry?.Dispose();
		retry = null;
		asking?.Cancel();
		asking = null;
		if (checking != null)
		{
			rechecked.Remove(checking);
		}
		checking = null;
	}

	private LyricsLookup.Result? Kept(string k, Track t)
	{
		LyricsLookup.Result value;
		LyricsLookup.Result result = (found.TryGetValue(k, out value) ? value : cache?.Load(t.Title, t.Artist));
		if (result != null)
		{
			found[k] = result;
		}
		return result;
	}

	private void Fetch(Track t, int attempt, bool lengthKnown = true)
	{
		Cancel();
		string k = key;
		LyricsLookup.Result result = Kept(k, t);
		if ((object)result != null)
		{
			Set(result.Lines, result.Status, result.Step);
			if (RecheckDue(k, result))
			{
				if (lengthKnown)
				{
					Recheck(t, k, result);
				}
				else
				{
					recheckWaits = result;
				}
			}
		}
		else
		{
			if (attempt == 0)
			{
				Set(Array.Empty<LyricLine>(), LyricsStatus.Loading, "");
			}
			CancellationTokenSource cancellationTokenSource = (asking = new CancellationTokenSource());
			Ask(t, attempt, k, lengthKnown ? t.Duration : 0.0, cancellationTokenSource.Token);
		}
	}

	private async Task Ask(Track t, int attempt, string k, double duration, CancellationToken cancel)
	{
		LyricsLookup.Result answer;
		try
		{
			answer = await find(t.Title, t.Artist, duration, cancel);
		}
		catch (OperationCanceledException)
		{
			return;
		}
		catch (Exception ex2)
		{
			Log.Warn("lyrics lookup failed: " + ex2.Message);
			answer = new LyricsLookup.Result(Array.Empty<LyricLine>(), LyricsStatus.Unavailable, "unreachable");
		}
		if (key != k || cancel.IsCancellationRequested)
		{
			return;
		}
		Set(answer.Lines, answer.Status, answer.Step);
		if (answer.Status != LyricsStatus.Unavailable)
		{
			if (found.Count > 300)
			{
				found.Clear();
			}
			found[k] = answer;
			if (cache != null)
			{
				Task.Run(delegate
				{
					cache.Save(answer, t.Title, t.Artist);
				});
			}
			return;
		}
		retry = after(Retries[Math.Min(attempt, Retries.Length - 1)], delegate
		{
			if (key == k)
			{
				Fetch(latest ?? t, attempt + 1, latestKnown);
			}
		});
	}

	private bool RecheckDue(string k, LyricsLookup.Result r)
	{
		if (cache != null && r.Status == LyricsStatus.Plain && r.Step == "kept on this PC")
		{
			return !rechecked.Contains(k);
		}
		return false;
	}

	public static bool TakesOver(LyricsLookup.Result kept, LyricsLookup.Result fresh)
	{
		if (kept.Status == LyricsStatus.Plain && fresh.Status == LyricsStatus.Synced && fresh.LengthMatched)
		{
			return LyricsLookup.SameWords(kept.Lines, fresh.Lines);
		}
		return false;
	}

	private void Recheck(Track t, string k, LyricsLookup.Result kept)
	{
		Cancel();
		rechecked.Add(k);
		checking = k;
		Upgrade(t, k, kept, (asking = new CancellationTokenSource()).Token);
	}

	private async Task Upgrade(Track t, string k, LyricsLookup.Result kept, CancellationToken cancel)
	{
		LyricsLookup.Result answer;
		try
		{
			answer = await find(t.Title, t.Artist, t.Duration, cancel);
		}
		catch (OperationCanceledException)
		{
			return;
		}
		catch (Exception ex2)
		{
			Log.Warn("lyrics lookup failed: " + ex2.Message);
			answer = new LyricsLookup.Result(Array.Empty<LyricLine>(), LyricsStatus.Unavailable, "unreachable");
		}
		if (key != k || cancel.IsCancellationRequested)
		{
			return;
		}
		checking = null;
		if (answer.Status == LyricsStatus.Unavailable)
		{
			rechecked.Remove(k);
		}
		else
		{
			if (!TakesOver(kept, answer))
			{
				return;
			}
			answer = answer with
			{
				Step = answer.Step + ", re-checked"
			};
			if (found.Count > 300)
			{
				found.Clear();
			}
			found[k] = answer;
			Set(answer.Lines, answer.Status, answer.Step);
			if (cache != null)
			{
				Task.Run(delegate
				{
					cache.Save(answer, t.Title, t.Artist);
				});
			}
		}
	}

	private void Set(IReadOnlyList<LyricLine> lines, LyricsStatus status, string step)
	{
		bool num = status == Status && lines == Lines && key == toldFor;
		toldFor = key;
		Lines = lines;
		Words = WordTiming.Words(lines);
		Status = status;
		Step = step;
		if (!num)
		{
			this.Changed?.Invoke();
		}
	}
}
