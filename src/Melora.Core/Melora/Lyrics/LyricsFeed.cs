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
			key = "";
			Set(Array.Empty<LyricLine>(), LyricsStatus.None, "");
			return;
		}
		if (k == key)
		{
			if (!(waiting == null))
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
						Fetch(track, 0);
					}
				}
			});
		}
		else
		{
			Fetch(t, 0);
		}
	}

	private void Cancel()
	{
		retry?.Dispose();
		retry = null;
		asking?.Cancel();
		asking = null;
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

	private void Fetch(Track t, int attempt)
	{
		Cancel();
		string k = key;
		LyricsLookup.Result result = Kept(k, t);
		if ((object)result != null)
		{
			Set(result.Lines, result.Status, result.Step);
			return;
		}
		if (attempt == 0)
		{
			Set(Array.Empty<LyricLine>(), LyricsStatus.Loading, "");
		}
		Ask(t, attempt, k, (asking = new CancellationTokenSource()).Token);
	}

	private async Task Ask(Track t, int attempt, string k, CancellationToken cancel)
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
				Fetch(t, attempt + 1);
			}
		});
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
