using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Melora.Lyrics;

public sealed class LyricsLookup
{
	public sealed record Result(IReadOnlyList<LyricLine> Lines, LyricsStatus Status, string Step = "none");

	private enum Answer
	{
		Found,
		Missing,
		Failed
	}

	public const string Lrclib = "https://lrclib.net";

	public const string DefaultAppId = "ymE-fHEvOBfqmSIWXitUc8tcMeiYldopU_FTfmTwYfw";

	private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(6L);

	private static readonly TimeSpan DownFor = TimeSpan.FromSeconds(15L);

	private readonly HttpClient http;

	private readonly string userAgent;

	private readonly string appId;

	private readonly string mirror;

	private readonly Func<double> random;

	private readonly Func<TimeSpan, CancellationToken, Task> sleep;

	private readonly Func<DateTimeOffset> now;

	private readonly SemaphoreSlim turn = new SemaphoreSlim(1, 1);

	private readonly Dictionary<string, DateTimeOffset> quietUntil = new Dictionary<string, DateTimeOffset>();

	private bool appIdRefused;

	private const string Tags = "remaster|version|edit|live|mono|stereo|mix|edition|acoustic|single|bonus|demo|deluxe|anniversary|from ";

	public IReadOnlyList<string> Hosts
	{
		get
		{
			if (mirror.Length != 0)
			{
				string[] obj = new string[2] { "https://lrclib.net", null };
				string text;
				if (!mirror.EndsWith('/'))
				{
					text = mirror;
				}
				else
				{
					string text2 = mirror;
					text = text2.Substring(0, text2.Length - 1);
				}
				obj[1] = text;
				return new global::_003C_003Ez__ReadOnlyArray<string>(obj);
			}
			return new _003C_003Ez__ReadOnlySingleElementList<string>("https://lrclib.net");
		}
	}

	public LyricsLookup(HttpClient http, string userAgent, string mirror = "", string? appId = null, Func<double>? random = null, Func<TimeSpan, CancellationToken, Task>? sleep = null, Func<DateTimeOffset>? now = null)
	{
		this.http = http;
		this.userAgent = userAgent;
		this.mirror = mirror;
		this.appId = appId ?? "ymE-fHEvOBfqmSIWXitUc8tcMeiYldopU_FTfmTwYfw";
		this.random = random ?? new Func<double>(Random.Shared.NextDouble);
		this.sleep = sleep ?? new Func<TimeSpan, CancellationToken, Task>(Task.Delay);
		this.now = now ?? ((Func<DateTimeOffset>)(() => DateTimeOffset.UtcNow));
	}

	public async Task<Result> FindAsync(string title, string artist, double duration, CancellationToken cancel = default(CancellationToken))
	{
		Result result = new Result(Array.Empty<LyricLine>(), LyricsStatus.Unavailable, "unreachable");
		IReadOnlyList<string> hosts = Hosts;
		for (int i = 0; i < hosts.Count; i++)
		{
			result = await FindOn(hosts[i], title, artist, duration, cancel);
			if (i > 0)
			{
				result = result with
				{
					Step = result.Step + " (mirror)"
				};
			}
			if (result.Status != LyricsStatus.Unavailable)
			{
				break;
			}
		}
		return result;
	}

	private async Task<Result> FindOn(string host, string title, string artist, double duration, CancellationToken cancel)
	{
		string cleanedTitle = CleanTitle(title);
		string leadArtist = MainArtist(artist);
		bool failed = false;
		Result result = Lyrics(await Get(host, title, artist, duration, cancel));
		if ((object)result != null)
		{
			return result with
			{
				Step = "exact"
			};
		}
		bool flag = cleanedTitle != title || leadArtist != artist;
		Result cleaned = default(Result);
		if (flag)
		{
			cleaned = Lyrics(await Get(host, cleanedTitle, leadArtist, duration, cancel));
			flag = (object)cleaned != null;
		}
		if (flag)
		{
			return cleaned with
			{
				Step = "cleaned title"
			};
		}
		List<JsonElement> candidates = new List<JsonElement>();
		Dictionary<string, string>[] array = new Dictionary<string, string>[2]
		{
			new Dictionary<string, string>
			{
				["track_name"] = cleanedTitle,
				["artist_name"] = leadArtist
			},
			new Dictionary<string, string> { ["q"] = cleanedTitle + " " + leadArtist }
		};
		Dictionary<string, string>[] array2 = array;
		foreach (Dictionary<string, string> query in array2)
		{
			if (candidates.Count > 0)
			{
				break;
			}
			var (answer, jsonElement) = await Ask(Request(host, "search", query), JsonValueKind.Array, cancel);
			switch (answer)
			{
			case Answer.Found:
				candidates = (from e in jsonElement.EnumerateArray()
					where e.ValueKind == JsonValueKind.Object
					select e).ToList();
				break;
			case Answer.Failed:
				failed = true;
				break;
			}
		}
		JsonElement? jsonElement2 = PickBest(candidates, cleanedTitle, duration);
		if (jsonElement2.HasValue)
		{
			JsonElement valueOrDefault = jsonElement2.GetValueOrDefault();
			Result result2 = Parse(valueOrDefault);
			if ((object)result2 != null)
			{
				return result2 with
				{
					Step = "search"
				};
			}
		}
		return new Result(Array.Empty<LyricLine>(), failed ? LyricsStatus.Unavailable : LyricsStatus.NotFound, failed ? "unreachable" : "none");
		static Result? Lyrics((Answer answer, JsonElement json) a)
		{
			if (a.answer == Answer.Found)
			{
				Result result3 = Parse(a.json);
				if ((object)result3 != null && result3.Status != LyricsStatus.NotFound)
				{
					return result3;
				}
			}
			return null;
		}
	}
 static readonly Regex __r_DashTail = new Regex("\\s+-\\s+.*$");
 static Regex DashTail() => __r_DashTail;
 static readonly Regex __r_TagWords = new Regex("remaster|version|edit|live|mono|stereo|mix|edition|acoustic|single|bonus|demo|deluxe|anniversary|from ", RegexOptions.IgnoreCase);
 static Regex TagWords() => __r_TagWords;

 static readonly Regex __r_TagBrackets = new Regex("\\s*[\\(\\[][^\\)\\]]*(feat\\.?|ft\\.|with |remaster|version|edit|live|mono|stereo|mix|edition|acoustic|single|bonus|demo|deluxe|anniversary|from )[^\\)\\]]*[\\)\\]]", RegexOptions.IgnoreCase);
 static Regex TagBrackets() => __r_TagBrackets;
 static readonly Regex __r_Featuring = new Regex("\\s+(&|feat\\.?|ft\\.|featuring)\\s+.*$", RegexOptions.IgnoreCase);
 static Regex Featuring() => __r_Featuring;

	public static string CleanTitle(string title)
	{
		string text = title;
		Match match = DashTail().Match(text);
		if (match != null && match.Success && TagWords().IsMatch(match.Value))
		{
			text = text.Remove(match.Index, match.Length);
		}
		text = TagBrackets().Replace(text, "");
		return text.Trim(' ', '\t');
	}

	public static string MainArtist(string artist)
	{
		string text = artist.Split(", ")[0];
		Match match = Featuring().Match(text);
		return (match.Success ? text.Substring(0, match.Index) : text).Trim(' ', '\t');
	}

	private HttpRequestMessage Request(string host, string path, IReadOnlyDictionary<string, string> query)
	{
		string value = string.Join('&', query.Select<KeyValuePair<string, string>, string>((KeyValuePair<string, string> kv) => Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value)));
		HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, $"{host}/api/{path}?{value}");
		httpRequestMessage.Headers.TryAddWithoutValidation("User-Agent", userAgent);
		return httpRequestMessage;
	}

	private Task<(Answer, JsonElement)> Get(string host, string title, string artist, double duration, CancellationToken cancel)
	{
		return Ask(Request(host, "get", new Dictionary<string, string>
		{
			["track_name"] = title,
			["artist_name"] = artist,
			["duration"] = ((long)Math.Round(duration, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture)
		}), JsonValueKind.Object, cancel);
	}

	private async Task<(Answer, JsonElement)> Ask(HttpRequestMessage request, JsonValueKind kind, CancellationToken cancel)
	{
		await turn.WaitAsync(cancel);
		try
		{
			return await Send(request, kind, cancel);
		}
		finally
		{
			turn.Release();
		}
	}

	private TimeSpan QuietLeft(string host)
	{
		if (!quietUntil.TryGetValue(host, out var value))
		{
			return TimeSpan.Zero;
		}
		return value - now();
	}

	private void Quiet(string host, TimeSpan time)
	{
		DateTimeOffset dateTimeOffset = now() + time;
		if (!quietUntil.TryGetValue(host, out var value) || dateTimeOffset > value)
		{
			quietUntil[host] = dateTimeOffset;
		}
	}

	private double Jitter()
	{
		return 1.0 + random() * 0.3;
	}

	private async Task<(Answer, JsonElement)> Send(HttpRequestMessage original, JsonValueKind kind, CancellationToken cancel)
	{
		Uri uri = original.RequestUri;
		string host = uri.Scheme + "://" + uri.Host + (uri.IsDefaultPort ? "" : (":" + uri.Port));
		bool withId = host == "https://lrclib.net" && appId.Length > 0 && !appIdRefused;
		bool told = false;
		for (int attempt = 0; attempt < 2; attempt++)
		{
			TimeSpan timeSpan = QuietLeft(host);
			if (timeSpan > LongestWait || cancel.IsCancellationRequested)
			{
				return (Answer.Failed, default(JsonElement));
			}
			if (timeSpan > TimeSpan.Zero)
			{
				await sleep(timeSpan, cancel);
			}
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, uri);
			foreach (KeyValuePair<string, IEnumerable<string>> header in original.Headers)
			{
				request.Headers.TryAddWithoutValidation(header.Key, header.Value);
			}
			if (withId)
			{
				request.Headers.TryAddWithoutValidation("Lrclib-App-Id", appId);
			}
			HttpResponseMessage httpResponseMessage;
			try
			{
				using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
				timeout.CancelAfter(TimeSpan.FromSeconds(8L));
				httpResponseMessage = await http.SendAsync(request, timeout.Token);
			}
			catch (Exception ex) when (((ex is HttpRequestException || ex is TaskCanceledException || ex is OperationCanceledException) ? 1 : 0) != 0)
			{
				if (cancel.IsCancellationRequested)
				{
					return (Answer.Failed, default(JsonElement));
				}
				told = false;
				Quiet(host, TimeSpan.FromSeconds(1.5 * Jitter()));
				goto end_IL_01a7;
			}
			using (httpResponseMessage)
			{
				switch (httpResponseMessage.StatusCode)
				{
				case HttpStatusCode.OK:
					try
					{
						using JsonDocument jsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync(cancel));
						return (jsonDocument.RootElement.ValueKind == kind) ? (Answer.Found, jsonDocument.RootElement.Clone()) : (Answer.Failed, default(JsonElement));
					}
					catch (JsonException)
					{
						return (Answer.Failed, default(JsonElement));
					}
				case HttpStatusCode.NotFound:
					return (Answer.Missing, default(JsonElement));
				case HttpStatusCode.Unauthorized:
					if (!withId)
					{
						break;
					}
					appIdRefused = true;
					withId = false;
					goto end_IL_0381;
				case HttpStatusCode.TooManyRequests:
				case HttpStatusCode.ServiceUnavailable:
				{
					told = true;
					IEnumerable<string> values;
					double result;
					double val = ((httpResponseMessage.Headers.TryGetValues("Retry-After", out values) && double.TryParse(values.FirstOrDefault(), NumberStyles.Float, CultureInfo.InvariantCulture, out result)) ? result : 1.0);
					Quiet(host, TimeSpan.FromSeconds(Math.Max(val, 1.0) * Jitter()));
					goto end_IL_0381;
				}
				}
				told = false;
				Quiet(host, TimeSpan.FromSeconds(1.5 * Jitter()));
				end_IL_0381:;
			}
			end_IL_01a7:;
		}
		if (!told)
		{
			Quiet(host, DownFor);
		}
		return (Answer.Failed, default(JsonElement));
	}

	internal static JsonElement? PickBest(IReadOnlyList<JsonElement> candidates, string title, double duration)
	{
		JsonElement? result = null;
		int num = -1;
		foreach (JsonElement candidate in candidates)
		{
			int num2 = Score(candidate);
			if (num2 >= 0 && num2 > num)
			{
				result = candidate;
				num = num2;
			}
		}
		if (result.HasValue)
		{
			return result;
		}
		foreach (JsonElement candidate2 in candidates)
		{
			if (Bool(candidate2, "instrumental") == true && Math.Abs(Number(candidate2, "duration").GetValueOrDefault() - duration) <= 10.0)
			{
				return candidate2;
			}
		}
		return null;
		int Score(JsonElement c)
		{
			int num3 = 0;
			string text = Text(c, "syncedLyrics");
			if (text != null && text.Length > 0)
			{
				num3 += 4;
			}
			else
			{
				text = Text(c, "plainLyrics");
				if (text == null || text.Length <= 0)
				{
					return -1;
				}
				num3 += 2;
			}
			double num4 = Math.Abs(Number(c, "duration").GetValueOrDefault() - duration);
			if (num4 <= 3.0)
			{
				num3 += 3;
			}
			else if (num4 <= 10.0)
			{
				num3++;
			}
			if (Text(c, "trackName")?.ToLowerInvariant() == title.ToLowerInvariant())
			{
				num3 += 2;
			}
			return num3;
		}
	}

	internal static Result? Parse(JsonElement json)
	{
		if (json.ValueKind != JsonValueKind.Object)
		{
			return null;
		}
		if (Bool(json, "instrumental") == true)
		{
			return new Result(Array.Empty<LyricLine>(), LyricsStatus.Instrumental);
		}
		string text = Text(json, "syncedLyrics");
		if (text != null && text.Length > 0)
		{
			List<LyricLine> list = Lrc.Parse(text);
			return new Result(list, (list.Count == 0) ? LyricsStatus.NotFound : LyricsStatus.Synced);
		}
		string text2 = Text(json, "plainLyrics");
		if (text2 != null && text2.Length > 0)
		{
			return new Result((from l in Lrc.SplitLines(text2).Select(Lrc.WithoutWordTags)
				where l.Length > 0
				select l).Select((string l, int i) => new LyricLine(i, -1.0, l)).ToList(), LyricsStatus.Plain);
		}
		return new Result(Array.Empty<LyricLine>(), LyricsStatus.NotFound);
	}

	private static string? Text(JsonElement e, string name)
	{
		if (!e.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
		{
			return null;
		}
		return value.GetString();
	}

	private static double? Number(JsonElement e, string name)
	{
		if (!e.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number)
		{
			return null;
		}
		return value.GetDouble();
	}

	private static bool? Bool(JsonElement e, string name)
	{
		JsonElement value;
		bool flag = e.TryGetProperty(name, out value);
		if (flag)
		{
			JsonValueKind valueKind = value.ValueKind;
			bool flag2 = valueKind - 5 <= JsonValueKind.Object;
			flag = flag2;
		}
		if (!flag)
		{
			return null;
		}
		return value.GetBoolean();
	}
}
