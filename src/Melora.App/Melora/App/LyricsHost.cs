using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Lyrics;
using Melora.Media;
using Melora.Settings;
using Windows.System;

namespace Melora.App;

internal sealed class LyricsHost
{
	public sealed record Snapshot(IReadOnlyList<LyricLine> Lines, IReadOnlyList<LyricWord> Words, LyricsStatus Status, string Key = "");

	private sealed class Stop(DispatcherQueueTimer timer) : IDisposable
	{
		public void Dispose()
		{
			timer.Stop();
		}
	}

	private static readonly HttpClient http = LyricsHttp.Create();

	private readonly LyricsFeed feed;

	private volatile Snapshot current = new Snapshot(Array.Empty<LyricLine>(), Array.Empty<LyricWord>(), LyricsStatus.None);

	private LyricsLookup? lookup;

	private (string mirror, string appId) lookupFor;

	public Snapshot Current => current;

	public event Action? Changed;

	public LyricsHost(DispatcherQueue queue, Func<MeloraSettings> settings, bool demo)
	{
		LyricsHost lyricsHost = this;
		feed = new LyricsFeed(demo ? new LyricsFeed.Finder(DemoFind) : ((LyricsFeed.Finder)delegate(string title, string artist, double duration, CancellationToken cancel)
		{
			MeloraSettings s = settings();
			string text = Text(s, "lyricsMirror") ?? LyricsLookup.DefaultMirror;
			string text2 = Text(s, "lrclibAppID") ?? "ymE-fHEvOBfqmSIWXitUc8tcMeiYldopU_FTfmTwYfw";
			if (lyricsHost.lookup != null)
			{
				(string, string) tuple = lyricsHost.lookupFor;
				string text3 = text;
				string text4 = text2;
				if (!(tuple.Item1 != text3) && !(tuple.Item2 != text4))
				{
					goto IL_00a0;
				}
			}
			lyricsHost.lookup = new LyricsLookup(http, MeloraIdentity.UserAgent, text, text2);
			lyricsHost.lookupFor = (mirror: text, appId: text2);
			goto IL_00a0;
			IL_00a0:
			return lyricsHost.lookup.FindAsync(title, artist, duration, cancel);
		}), demo ? null : new LyricsCache(LyricsCache.DefaultFolder), After);
		feed.Changed += delegate
		{
			lyricsHost.current = new Snapshot(lyricsHost.feed.Lines, lyricsHost.feed.Words, lyricsHost.feed.Status, lyricsHost.feed.Key);
			if (lyricsHost.feed.Status != LyricsStatus.Loading)
			{
				Log.Info($"lyrics: {lyricsHost.feed.Status}, {lyricsHost.feed.Lines.Count} lines{((lyricsHost.feed.Step.Length > 0) ? (" (" + lyricsHost.feed.Step + ")") : "")}");
			}
			lyricsHost.Changed?.Invoke();
		};
		IDisposable After(TimeSpan wait, Action run)
		{
			DispatcherQueueTimer timer = queue.CreateTimer();
			timer.Interval = wait;
			timer.IsRepeating = false;
			timer.Tick += delegate
			{
				timer.Stop();
				Guard.Run("lyrics timer", run);
			};
			timer.Start();
			return new Stop(timer);
		}
	}

	public void Follow(Track? t, bool lengthKnown = true)
	{
		feed.Follow(t, lengthKnown);
	}

	private static string? Text(MeloraSettings s, string key)
	{
		Dictionary<string, JsonElement>? other = s.Other;
		if (other == null || !other.TryGetValue(key, out var value) || value.ValueKind != JsonValueKind.String)
		{
			return null;
		}
		return value.GetString();
	}

	private static Task<LyricsLookup.Result> DemoFind(string title, string artist, double duration, CancellationToken cancel)
	{
		List<LyricLine> list = new List<LyricLine>();
		for (double num = 0.0; num + 14.0 <= Math.Max(duration, 14.0); num += 14.0)
		{
			foreach (LyricLine line in WordDemo.Lines)
			{
				list.Add(new LyricLine(list.Count, num + line.Time, line.Text));
			}
		}
		return Task.FromResult(new LyricsLookup.Result(list, LyricsStatus.Synced, "demo"));
	}

	[DllImport("kernel32.dll")]
	private static extern bool AttachConsole(int processId);

	public static int? Check(string[] args)
	{
		int num = Array.IndexOf(args, "--lyrics");
		if (num < 0)
		{
			return null;
		}
		if (!Console.IsOutputRedirected)
		{
			AttachConsole(-1);
		}
		Log.ConsoleOnly = true;
		if (num + 3 >= args.Length || !double.TryParse(args[num + 3], CultureInfo.InvariantCulture, out var result))
		{
			Console.Error.WriteLine("usage: Melora.exe --lyrics \"<title>\" \"<artist>\" <seconds>");
			return 2;
		}
		string text = args[num + 1];
		string artist = args[num + 2];
		LyricsCache lyricsCache = new LyricsCache(LyricsCache.DefaultFolder);
		LyricsLookup.Result? result2 = lyricsCache.Load(text, artist);
		bool flag = result2 == null || result2.Status == LyricsStatus.Plain;
		LyricsLookup.Result? result3 = flag ? new LyricsLookup(http, MeloraIdentity.UserAgent, LyricsLookup.DefaultMirror).FindAsync(text, artist, result).GetAwaiter().GetResult() : null;
		LyricsLookup.Result result4 = result2 ?? result3!;
		if (result2 == null)
		{
			lyricsCache.Save(result4, text, artist);
		}
		Console.WriteLine($"{text} | cleaned: {LyricsLookup.CleanTitle(text)} / {LyricsLookup.MainArtist(artist)} | {result4.Status} | {result4.Lines.Count} lines | {result4.Step}");
		if (result2 != null && result3 != null)
		{
			bool flag2 = LyricsFeed.TakesOver(result2, result3);
			if (flag2)
			{
				lyricsCache.Save(result3, text, artist);
			}
			Console.WriteLine($"  looked up again: {result3.Status} | {result3.Lines.Count} lines | {result3.Step} | {(flag2 ? "kept in their place" : "the kept lyrics stay")}");
		}
		return 0;
	}
}
