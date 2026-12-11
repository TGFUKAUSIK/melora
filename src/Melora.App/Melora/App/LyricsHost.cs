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
	public sealed record Snapshot(IReadOnlyList<LyricLine> Lines, IReadOnlyList<LyricWord> Words, LyricsStatus Status, string Key = "", IReadOnlyDictionary<int, string>? Translations = null);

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

	private readonly Func<MeloraSettings> settingsFunc;

	private readonly LyricsCache? cacheRef;

	public Snapshot Current => current;

	public event Action? Changed;

	public LyricsHost(DispatcherQueue queue, Func<MeloraSettings> settings, bool demo)
	{
		LyricsHost lyricsHost = this;
		settingsFunc = settings;
		cacheRef = demo ? null : new LyricsCache(LyricsCache.DefaultFolder);
		feed = new LyricsFeed(demo ? new LyricsFeed.Finder(DemoFind) : ((LyricsFeed.Finder)delegate(string title, string artist, double duration, CancellationToken cancel)
		{
			MeloraSettings s = settings();
			LyricsPins.Pin? pin = LyricsPins.Get(s, title, artist);
			return LookupFor(s).FindAsync(pin?.Name ?? title, pin?.Artist ?? artist, (pin != null && pin.Duration > 0) ? pin.Duration : duration, cancel);
		}), cacheRef, After);
		feed.Changed += delegate
		{
			lyricsHost.current = new Snapshot(lyricsHost.feed.Lines, lyricsHost.feed.Words, lyricsHost.feed.Status, lyricsHost.feed.Key);
			if (lyricsHost.feed.Status != LyricsStatus.Loading)
			{
				Log.Info($"lyrics: {lyricsHost.feed.Status}, {lyricsHost.feed.Lines.Count} lines{((lyricsHost.feed.Step.Length > 0) ? (" (" + lyricsHost.feed.Step + ")") : "")}");
			}
			lyricsHost.Changed?.Invoke();
			if (lyricsHost.settingsFunc().TranslateLyrics && lyricsHost.current.Status == LyricsStatus.Synced)
			{
				lyricsHost.StartTranslations(lyricsHost.current);
			}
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

	private readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> translationCache = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();

	private int translationGen;

	public void RefreshTranslations()
	{
		if (current.Status == LyricsStatus.Synced)
		{
			StartTranslations(current);
		}
	}

	private void StartTranslations(Snapshot snap)
	{
		int gen = System.Threading.Interlocked.Increment(ref translationGen);
		string key = snap.Key;
		IReadOnlyList<LyricLine> lines = snap.Lines;
		IReadOnlyList<LyricWord> words = snap.Words;
		Dictionary<int, int> firstWordOfLine = new Dictionary<int, int>();
		for (int i = 0; i < words.Count; i++)
		{
			if (!firstWordOfLine.ContainsKey(words[i].Line))
			{
				firstWordOfLine[words[i].Line] = i;
			}
		}
		_ = Task.Run(async delegate
		{
			Dictionary<int, string> map = new Dictionary<int, string>();
			foreach (LyricLine line in lines)
			{
				if (gen != System.Threading.Volatile.Read(ref translationGen) || current.Key != key)
				{
					return;
				}
				if (!firstWordOfLine.TryGetValue(line.Id, out int firstIndex))
				{
					continue;
				}
				string? translated = await TranslateLine(line.Text);
				if (translated != null && translated.Length > 0)
				{
					map[firstIndex] = translated;
					if (gen == System.Threading.Volatile.Read(ref translationGen) && current.Key == key)
					{
						current = current with { Translations = new Dictionary<int, string>(map) };
						Changed?.Invoke();
					}
				}
				await Task.Delay(150);
			}
		});
	}

	private async Task<string?> TranslateLine(string text)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(text) || text.Trim().Length < 2)
			{
				return null;
			}
			string source = DetectLang(text);
			string target = (settingsFunc().TranslateLang ?? "en").Trim().ToLowerInvariant();
			if (target.StartsWith("zh"))
			{
				target = "zh-CN";
			}
			if (source.Length == 0 || source == target)
			{
				return null;
			}
			string cacheKey = source + "|" + target + "|" + text;
			if (translationCache.TryGetValue(cacheKey, out string? cached))
			{
				return cached;
			}
			string url = "https://api.mymemory.translated.net/get?q=" + Uri.EscapeDataString(text) + "&langpair=" + Uri.EscapeDataString(source + "|" + target);
			using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
			string json = await http.GetStringAsync(url, timeout.Token);
			using JsonDocument doc = JsonDocument.Parse(json);
			JsonElement root = doc.RootElement;
			if (!root.TryGetProperty("responseData", out var data) || !data.TryGetProperty("translatedText", out var translatedElement))
			{
				return null;
			}
			string? translated = translatedElement.GetString();
			if (string.IsNullOrWhiteSpace(translated) || string.Equals(translated.Trim(), text.Trim(), StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			translated = System.Net.WebUtility.HtmlDecode(translated).Trim();
			translationCache[cacheKey] = translated;
			return translated;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string DetectLang(string text)
	{
		int kana = 0, hangul = 0, han = 0, cyrillic = 0, arabic = 0;
		foreach (char c in text)
		{
			if ((c >= '\u3040' && c <= '\u30FF'))
			{
				kana++;
			}
			else if (c >= '\uAC00' && c <= '\uD7A3')
			{
				hangul++;
			}
			else if (c >= '\u4E00' && c <= '\u9FFF')
			{
				han++;
			}
			else if (c >= '\u0400' && c <= '\u04FF')
			{
				cyrillic++;
			}
			else if (c >= '\u0600' && c <= '\u06FF')
			{
				arabic++;
			}
		}
		if (kana > 0)
		{
			return "ja";
		}
		if (hangul > 0)
		{
			return "ko";
		}
		if (han > 0)
		{
			return "zh-CN";
		}
		if (cyrillic > 0)
		{
			return "ru";
		}
		if (arabic > 0)
		{
			return "ar";
		}
		return "";
	}

	private LyricsLookup LookupFor(MeloraSettings s)
	{
		string mirror = Text(s, "lyricsMirror") ?? "";
		string appId = Text(s, "lrclibAppID") ?? "ymE-fHEvOBfqmSIWXitUc8tcMeiYldopU_FTfmTwYfw";
		if (lookup != null && lookupFor.mirror == mirror && lookupFor.appId == appId)
		{
			return lookup;
		}
		lookup = new LyricsLookup(http, MeloraIdentity.UserAgent, mirror, appId);
		lookupFor = (mirror, appId);
		return lookup;
	}

	public async Task<IReadOnlyList<LyricsLookup.Candidate>> SearchFor(Track t)
	{
		return await LookupFor(settingsFunc()).SearchAsync(t.Title, t.Artist);
	}

	public void PinFor(Track t, LyricsLookup.Candidate candidate)
	{
		LyricsPins.Set(settingsFunc(), t.Title, t.Artist, candidate.TrackName, candidate.ArtistName, candidate.Duration);
		cacheRef?.Delete(t.Title, t.Artist);
		feed.Invalidate(LyricsFeed.KeyOf(t));
		feed.Refresh();
	}

	public void ClearPinFor(Track t)
	{
		LyricsPins.Clear(settingsFunc(), t.Title, t.Artist);
		cacheRef?.Delete(t.Title, t.Artist);
		feed.Invalidate(LyricsFeed.KeyOf(t));
		feed.Refresh();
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
		LyricsLookup.Result? result3 = flag ? new LyricsLookup(http, MeloraIdentity.UserAgent).FindAsync(text, artist, result).GetAwaiter().GetResult() : null;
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
