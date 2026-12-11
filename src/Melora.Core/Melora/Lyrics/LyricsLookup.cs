using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;

namespace Melora.Lyrics;

public sealed class LyricsLookup
{
	public sealed record Result(IReadOnlyList<LyricLine> Lines, LyricsStatus Status, string Step = "none", bool LengthMatched = false);

	private enum Answer
	{
		Found,
		Missing,
		Failed
	}

	private sealed record Failure(string Short, string Detail);

	private readonly record struct Reply(Answer Answer, JsonElement Json = default(JsonElement), Failure? Why = null);

	public const string Lrclib = "https://lrclib.net";

	public const string DefaultAppId = "ymE-fHEvOBfqmSIWXitUc8tcMeiYldopU_FTfmTwYfw";

	private static readonly TimeSpan HedgeWait = TimeSpan.FromSeconds(2L);

	private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(6L);

	private static readonly TimeSpan DownFor = TimeSpan.FromSeconds(15L);

	private static readonly TimeSpan LogEvery = TimeSpan.FromMinutes(5L);

	private readonly HttpClient http;

	private readonly string userAgent;

	private readonly string appId;

	private readonly string mirror;

	private readonly Func<double> random;

	private readonly Func<TimeSpan, CancellationToken, Task> sleep;

	private readonly Func<DateTimeOffset> now;

	private readonly Action<string> log;

	private readonly Dictionary<string, SemaphoreSlim> turns = new Dictionary<string, SemaphoreSlim>();

	private readonly Dictionary<string, DateTimeOffset> quietUntil = new Dictionary<string, DateTimeOffset>();

	private readonly Dictionary<string, Failure> lastFailure = new Dictionary<string, Failure>();

	private readonly Dictionary<string, DateTimeOffset> loggedAt = new Dictionary<string, DateTimeOffset>();

	private bool appIdRefused;

	private const string Tags = "remaster|version|edit|live|mono|stereo|mix|edition|acoustic|single|bonus|demo|deluxe|anniversary|from ";

	private const string Ands = "и|і|та|y|et|und|e|i|ve|och|og";

	public const double SameRecording = 2.0;

	public const double SameStart = 1.5;

	private const double WordsFound = 0.6;

	private const double WordsTheirs = 0.5;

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

	public LyricsLookup(HttpClient http, string userAgent, string mirror = "", string? appId = null, Func<double>? random = null, Func<TimeSpan, CancellationToken, Task>? sleep = null, Func<DateTimeOffset>? now = null, Action<string>? log = null)
	{
		this.http = http;
		this.userAgent = userAgent;
		this.mirror = mirror;
		this.appId = appId ?? "ymE-fHEvOBfqmSIWXitUc8tcMeiYldopU_FTfmTwYfw";
		this.random = random ?? new Func<double>(Random.Shared.NextDouble);
		this.sleep = sleep ?? new Func<TimeSpan, CancellationToken, Task>(Task.Delay);
		this.now = now ?? ((Func<DateTimeOffset>)(() => DateTimeOffset.UtcNow));
		this.log = log ?? new Action<string>(Log.Info);
	}

	public async Task<Result> FindAsync(string title, string artist, double duration, CancellationToken cancel = default(CancellationToken))
	{
		IReadOnlyList<string> hosts = Hosts;
		if (hosts.Count < 2)
		{
			return await FindOn(hosts[0], title, artist, duration, cancel);
		}
		using CancellationTokenSource race = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		Task<Result> first = FindOn(hosts[0], title, artist, duration, race.Token);
		Task<Result> second = Hedge(first, hosts[1], title, artist, duration, race.Token);
		Task<Result> done = await Task.WhenAny(first, second);
		if (done == second)
		{
			Result result = await second;
			if (Usable(result))
			{
				race.Cancel();
				await Quietly(first);
				return Mirror(result);
			}
			Result result2 = await first;
			race.Cancel();
			return Preferred(result2, result);
		}
		else
		{
			Result result3 = await first;
			if (Usable(result3))
			{
				race.Cancel();
				await Quietly(second);
				return result3;
			}
			Result result4 = await second;
			race.Cancel();
			return Preferred(result3, result4);
		}
	}

	public sealed record Candidate(string TrackName, string ArtistName, string AlbumName, double Duration, bool Synced);

	/// <summary>
	/// Search candidates for the wrong-lyrics picker: the same search queries the
	/// fallback path uses, returned as metadata (no lyrics downloaded yet).
	/// </summary>
	public async Task<IReadOnlyList<Candidate>> SearchAsync(string title, string artist, CancellationToken cancel = default(CancellationToken))
	{
		string host = Hosts[0];
		string cleanedTitle = CleanTitle(title);
		string leadArtist = MainArtist(artist);
		Dictionary<string, string>[] queries = new Dictionary<string, string>[2]
		{
			new Dictionary<string, string> { ["track_name"] = cleanedTitle, ["artist_name"] = leadArtist },
			new Dictionary<string, string> { ["q"] = cleanedTitle + " " + leadArtist }
		};
		foreach (Dictionary<string, string> query in queries)
		{
			Reply reply = await Ask(Request(host, "search", query), JsonValueKind.Array, cancel);
			if (reply.Answer != Answer.Found)
			{
				continue;
			}
			List<Candidate> candidates = new List<Candidate>();
			foreach (JsonElement item in reply.Json.EnumerateArray())
			{
				if (item.ValueKind != JsonValueKind.Object)
				{
					continue;
				}
				double duration = 0.0;
				if (item.TryGetProperty("duration", out var durationElement) && durationElement.ValueKind == JsonValueKind.Number)
				{
					durationElement.TryGetDouble(out duration);
				}
				candidates.Add(new Candidate(
					Text(item, "trackName") ?? "",
					Text(item, "artistName") ?? "",
					Text(item, "albumName") ?? "",
					duration,
					!string.IsNullOrEmpty(Text(item, "syncedLyrics"))));
				if (candidates.Count >= 8)
				{
					break;
				}
			}
			if (candidates.Count > 0)
			{
				return candidates;
			}
		}
		return Array.Empty<Candidate>();
	}

	private async Task<Result> Hedge(Task<Result> first, string host, string title, string artist, double duration, CancellationToken cancel)
	{
		Task wait = sleep(HedgeWait, cancel);
		Task done = await Task.WhenAny(first, wait);
		if (done == first)
		{
			Result result = await first;
			if (result.Status != LyricsStatus.Unavailable || cancel.IsCancellationRequested)
			{
				return result;
			}
			await wait;
		}
		return await FindOn(host, title, artist, duration, cancel);
	}

	private static bool Usable(Result result)
	{
		if (result.Status != LyricsStatus.NotFound)
		{
			return result.Status != LyricsStatus.Unavailable;
		}
		return false;
	}

	private static Result Mirror(Result result)
	{
		return result with
		{
			Step = result.Step + " (mirror)"
		};
	}

	private static Result Preferred(Result lrclib, Result mirror)
	{
		if (Usable(mirror))
		{
			return Mirror(mirror);
		}
		if (Usable(lrclib))
		{
			return lrclib;
		}
		if (lrclib.Status != LyricsStatus.Unavailable)
		{
			return lrclib;
		}
		if (mirror.Status != LyricsStatus.Unavailable)
		{
			return Mirror(mirror);
		}
		return lrclib;
	}

	private static async Task<Result?> Quietly(Task<Result> task)
	{
		try
		{
			return await task;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private async Task<Result> FindOn(string host, string title, string artist, double duration, CancellationToken cancel)
	{
		string cleanedTitle = CleanTitle(title);
		string leadArtist = MainArtist(artist);
		bool failed = false;
		Failure why = null;
		bool byLength = SentLength(duration).HasValue;
		Result untimed = null;
		Result result = Lyrics(await Get(host, title, artist, duration, cancel));
		if ((object)result != null)
		{
			result = result with
			{
				Step = "exact",
				LengthMatched = byLength
			};
			if (result.Status != LyricsStatus.Plain)
			{
				return result;
			}
			untimed = result;
		}
		else
		{
			bool flag = cleanedTitle != title || leadArtist != artist;
			Result result2 = default(Result);
			if (flag)
			{
				result2 = Lyrics(await Get(host, cleanedTitle, leadArtist, duration, cancel));
				flag = (object)result2 != null;
			}
			if (flag)
			{
				result2 = result2 with
				{
					Step = "cleaned title",
					LengthMatched = byLength
				};
				if (result2.Status != LyricsStatus.Plain)
				{
					return result2;
				}
				untimed = result2;
			}
		}
		if (untimed != null && !byLength)
		{
			return untimed;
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
			Reply reply = await Ask(Request(host, "search", query), JsonValueKind.Array, cancel);
			switch (reply.Answer)
			{
			case Answer.Found:
				candidates = (from e in reply.Json.EnumerateArray()
					where e.ValueKind == JsonValueKind.Object
					select e).ToList();
				break;
			case Answer.Failed:
				failed = true;
				why = reply.Why ?? why;
				break;
			}
		}
		if (untimed != null)
		{
			Result result3 = SameRecordingTimed(candidates, untimed.Lines, cleanedTitle, leadArtist, duration);
			return ((object)result3 != null) ? result3 with
			{
				Step = "search, same recording",
				LengthMatched = true
			} : untimed;
		}
		JsonElement? jsonElement = PickBest(candidates, cleanedTitle, duration);
		if (jsonElement.HasValue)
		{
			JsonElement valueOrDefault = jsonElement.GetValueOrDefault();
			Result result4 = Parse(valueOrDefault);
			if ((object)result4 != null)
			{
				return result4 with
				{
					Step = "search"
				};
			}
		}
		if (!failed)
		{
			return new Result(Array.Empty<LyricLine>(), LyricsStatus.NotFound);
		}
		LyricLine[] lines = Array.Empty<LyricLine>();
		object step;
		if ((object)why != null)
		{
			Failure failure = why;
			step = "unreachable: " + failure.Short;
		}
		else
		{
			step = "unreachable";
		}
		return new Result(lines, LyricsStatus.Unavailable, (string)step);
		Result? Lyrics(Reply a)
		{
			if (a.Answer == Answer.Failed && a.Why != null)
			{
				why = a.Why;
			}
			if (a.Answer == Answer.Found)
			{
				Result result5 = Parse(a.Json);
				if ((object)result5 != null && result5.Status != LyricsStatus.NotFound)
				{
					return result5;
				}
			}
			return null;
		}
	}

	private static readonly Regex dashTail = new Regex("\\s+-\\s+.*$");

	private static Regex DashTail()
	{
		return dashTail;
	}

	private static readonly Regex tagWords = new Regex("remaster|version|edit|live|mono|stereo|mix|edition|acoustic|single|bonus|demo|deluxe|anniversary|from ", RegexOptions.IgnoreCase);

	private static Regex TagWords()
	{
		return tagWords;
	}

	private static readonly Regex tagBrackets = new Regex("\\s*[\\(\\[][^\\)\\]]*(feat\\.?|ft\\.|with |remaster|version|edit|live|mono|stereo|mix|edition|acoustic|single|bonus|demo|deluxe|anniversary|from )[^\\)\\]]*[\\)\\]]", RegexOptions.IgnoreCase);

	private static Regex TagBrackets()
	{
		return tagBrackets;
	}

	private static readonly Regex featuring = new Regex("\\s+(&|feat\\.?|ft\\.?|featuring|и|і|та|y|et|und|e|i|ve|och|og)\\s+.*$", RegexOptions.IgnoreCase);

	private static Regex Featuring()
	{
		return featuring;
	}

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

	private Task<Reply> Get(string host, string title, string artist, double duration, CancellationToken cancel)
	{
		if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(artist))
		{
			return Task.FromResult(new Reply(Answer.Missing));
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>
		{
			["track_name"] = title,
			["artist_name"] = artist
		};
		long? num = SentLength(duration);
		if (num.HasValue)
		{
			dictionary["duration"] = num.GetValueOrDefault().ToString(CultureInfo.InvariantCulture);
		}
		return Ask(Request(host, "get", dictionary), JsonValueKind.Object, cancel);
	}

	private static long? SentLength(double duration)
	{
		double num = Math.Round(duration, MidpointRounding.AwayFromZero);
		if (!(num >= 1.0) || !(num <= 3600.0))
		{
			return null;
		}
		return (long)num;
	}

	private SemaphoreSlim TurnFor(string host)
	{
		lock (turns)
		{
			if (!turns.TryGetValue(host, out SemaphoreSlim? value))
			{
				value = new SemaphoreSlim(1, 1);
				turns[host] = value;
			}
			return value;
		}
	}

	private async Task<Reply> Ask(HttpRequestMessage request, JsonValueKind kind, CancellationToken cancel)
	{
		Uri uri = request.RequestUri;
		string host = uri.Scheme + "://" + uri.Host + (uri.IsDefaultPort ? "" : (":" + uri.Port));
		SemaphoreSlim turn = TurnFor(host);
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

	private async Task<Reply> Send(HttpRequestMessage original, JsonValueKind kind, CancellationToken cancel)
	{
		Uri uri = original.RequestUri;
		string host = uri.Scheme + "://" + uri.Host + (uri.IsDefaultPort ? "" : (":" + uri.Port));
		bool withId = host == "https://lrclib.net" && appId.Length > 0 && !appIdRefused;
		bool fromMirror = host != "https://lrclib.net";
		bool told = false;
		Failure failure = null;
		Failure why;
		for (int attempt = 0; attempt < 2; attempt++)
		{
			TimeSpan timeSpan = QuietLeft(host);
			if (cancel.IsCancellationRequested)
			{
				why = failure;
				return new Reply(Answer.Failed, default(JsonElement), why);
			}
			if (timeSpan > LongestWait)
			{
				why = ((failure != null) ? Failed(host, uri.Host, failure) : lastFailure.GetValueOrDefault(host));
				return new Reply(Answer.Failed, default(JsonElement), why);
			}
			if (timeSpan > TimeSpan.Zero)
			{
				await sleep(timeSpan, cancel);
			}
			HttpResponseMessage response;
			using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, uri))
			{
				foreach (KeyValuePair<string, IEnumerable<string>> header in original.Headers)
				{
					request.Headers.TryAddWithoutValidation(header.Key, header.Value);
				}
				if (withId)
				{
					request.Headers.TryAddWithoutValidation("Lrclib-App-Id", appId);
				}
				try
				{
					using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
					timeout.CancelAfter(TimeSpan.FromSeconds(8L));
					response = await http.SendAsync(request, timeout.Token);
				}
				catch (Exception ex) when (((ex is HttpRequestException || ex is TaskCanceledException || ex is OperationCanceledException) ? 1 : 0) != 0)
				{
					if (cancel.IsCancellationRequested)
					{
						return new Reply(Answer.Failed);
					}
					failure = Describe(ex);
					told = false;
					Quiet(host, TimeSpan.FromSeconds(1.5 * Jitter()));
					goto end_IL_0215;
				}
				using (response)
				{
					bool json = IsJson(response);
					string text = ((!(response.StatusCode == HttpStatusCode.BadRequest && json)) ? null : (await Refusal(response, cancel)));
					string text2 = text;
					switch (response.StatusCode)
					{
					case HttpStatusCode.OK:
						if (fromMirror && !json)
						{
							why = Failed(host, uri.Host, Describe(response));
							return new Reply(Answer.Failed, default(JsonElement), why);
						}
						try
						{
							using JsonDocument jsonDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancel));
							if (jsonDocument.RootElement.ValueKind == kind)
							{
								return new Reply(Answer.Found, jsonDocument.RootElement.Clone());
							}
							why = Failed(host, uri.Host, Describe(response, "unexpected JSON"));
							return new Reply(Answer.Failed, default(JsonElement), why);
						}
						catch (JsonException)
						{
							why = Failed(host, uri.Host, Describe(response, "not JSON"));
							return new Reply(Answer.Failed, default(JsonElement), why);
						}
					case HttpStatusCode.NotFound:
						if (!fromMirror || json)
						{
							return new Reply(Answer.Missing);
						}
						break;
					case HttpStatusCode.BadRequest:
						if (text2 != null)
						{
							Refused(uri.Host, text2);
							return new Reply(Answer.Missing);
						}
						break;
					case HttpStatusCode.Unauthorized:
						if (!withId)
						{
							break;
						}
						failure = Describe(response, "app ID refused");
						appIdRefused = true;
						withId = false;
						goto end_IL_040b;
					case HttpStatusCode.TooManyRequests:
					case HttpStatusCode.ServiceUnavailable:
					{
						failure = Describe(response);
						told = true;
						IEnumerable<string> values;
						double result;
						double val = ((response.Headers.TryGetValues("Retry-After", out values) && double.TryParse(values.FirstOrDefault(), NumberStyles.Float, CultureInfo.InvariantCulture, out result)) ? result : 1.0);
						Quiet(host, TimeSpan.FromSeconds(Math.Max(val, 1.0) * Jitter()));
						goto end_IL_040b;
					}
					}
					failure = Describe(response);
					told = false;
					Quiet(host, TimeSpan.FromSeconds(1.5 * Jitter()));
					end_IL_040b:;
				}
				goto IL_0822;
				end_IL_0215:;
			}
			continue;
			IL_0822:
			response = null;
		}
		if (!told)
		{
			Quiet(host, DownFor);
		}
		why = ((failure != null) ? Failed(host, uri.Host, failure) : null);
		return new Reply(Answer.Failed, default(JsonElement), why);
	}

	private Failure Failed(string host, string name, Failure why)
	{
		lastFailure[host] = why;
		DateTimeOffset dateTimeOffset = now();
		if (!loggedAt.TryGetValue(host, out var value) || dateTimeOffset - value >= LogEvery)
		{
			loggedAt[host] = dateTimeOffset;
			string text = LyricsHttp.FamilyOf(name);
			string value2 = ((text != null) ? (" (last reached over " + text + ")") : "");
			log($"lyrics: {name} gave no answer: {why.Detail}{value2}");
		}
		return why;
	}

	private static async Task<string?> Refusal(HttpResponseMessage response, CancellationToken cancel)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancel));
			JsonElement rootElement = jsonDocument.RootElement;
			return (rootElement.ValueKind == JsonValueKind.Object && Text(rootElement, "name") == "ValidationError") ? (Text(rootElement, "message") ?? "") : null;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private void Refused(string name, string message)
	{
		string key = name + " refused";
		DateTimeOffset dateTimeOffset = now();
		if (!loggedAt.TryGetValue(key, out var value) || !(dateTimeOffset - value < LogEvery))
		{
			loggedAt[key] = dateTimeOffset;
			log("lyrics: " + name + " turned a question down: " + Clip(message.ReplaceLineEndings(" "), 100));
		}
	}

	private static bool IsJson(HttpResponseMessage response)
	{
		string text = response.Content.Headers.ContentType?.MediaType;
		if (text != null)
		{
			if (!text.Equals("application/json", StringComparison.OrdinalIgnoreCase))
			{
				return text.EndsWith("+json", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
		return false;
	}

	private static Failure Describe(HttpResponseMessage response, string? note = null)
	{
		IEnumerable<string> values;
		string text = (response.Headers.TryGetValues("Retry-After", out values) ? values.FirstOrDefault() : null);
		string text2 = response.Content.Headers.ContentType?.MediaType;
		bool flag = text2?.Contains("html", StringComparison.OrdinalIgnoreCase) ?? false;
		IEnumerable<string> values2;
		string text3 = (response.Headers.TryGetValues("Server", out values2) ? string.Join(' ', values2) : null);
		string text4 = $"{response.StatusCode}{((text != null) ? (" Retry-After " + Clip(text, 40)) : "")}{(flag ? " HTML" : ((note != null) ? (" " + note) : ""))}";
		string detail = text4 + ", type " + (text2 ?? "none") + ((text3 != null && text3.Length > 0) ? (", server " + Clip(text3, 40)) : "") + (response.Headers.Contains("CF-RAY") ? ", cf-ray" : "");
		return new Failure(text4, detail);
	}

	private static Failure Describe(Exception e)
	{
		HttpRequestException ex = (e as HttpRequestException) ?? Inner<HttpRequestException>(e);
		SocketException ex2 = Inner<SocketException>(e);
		AuthenticationException ex3 = Inner<AuthenticationException>(e);
		Win32Exception ex4 = Chain(e).OfType<Win32Exception>().FirstOrDefault((Win32Exception w) => !(w is SocketException));
		IOException ex5 = Inner<IOException>(e);
		Exception ex6 = Chain(e).Last();
		bool flag = ex != null && ex.HttpRequestError == HttpRequestError.SecureConnectionError;
		string text;
		if (e is OperationCanceledException)
		{
			text = "timed out";
		}
		else if (ex2 != null)
		{
			SocketError socketErrorCode = ex2.SocketErrorCode;
			string text2;
			switch (socketErrorCode)
			{
			case SocketError.ConnectionReset:
				text2 = "connection reset";
				break;
			case SocketError.ConnectionRefused:
				text2 = "connection refused";
				break;
			case SocketError.ConnectionAborted:
				text2 = "connection aborted";
				break;
			case SocketError.TimedOut:
				text2 = "connect timed out";
				break;
			case SocketError.HostNotFound:
			case SocketError.TryAgain:
			case SocketError.NoData:
				text2 = "name not resolved";
				break;
			case SocketError.NetworkDown:
			case SocketError.NetworkUnreachable:
				text2 = "network unreachable";
				break;
			case SocketError.HostUnreachable:
				text2 = "host unreachable";
				break;
			default:
				text2 = $"socket {socketErrorCode}";
				break;
			}
			text = text2;
			if (flag)
			{
				text += " during TLS";
			}
		}
		else if (ex4 != null && (ex3 != null || flag))
		{
			text = $"TLS failed 0x{ex4.NativeErrorCode:X8}";
		}
		else if (ex3 != null)
		{
			text = "TLS failed";
		}
		else if (ex5 != null && flag)
		{
			text = ((ex5.Message.Contains("EOF", StringComparison.Ordinal) || ex5.Message.Contains("0 bytes", StringComparison.Ordinal) || ex5.Message.Contains("closed", StringComparison.OrdinalIgnoreCase)) ? "connection closed during TLS" : "bad TLS answer");
		}
		else
		{
			HttpRequestError? httpRequestError = ex?.HttpRequestError;
			string text2;
			if (httpRequestError.HasValue)
			{
				HttpRequestError valueOrDefault = httpRequestError.GetValueOrDefault();
				switch (valueOrDefault)
				{
				case HttpRequestError.NameResolutionError:
					text2 = "name not resolved";
					break;
				case HttpRequestError.SecureConnectionError:
					text2 = "TLS failed";
					break;
				case HttpRequestError.ConnectionError:
					text2 = "connection failed";
					break;
				case HttpRequestError.ResponseEnded:
					text2 = "connection closed";
					break;
				case HttpRequestError.ProxyTunnelError:
					text2 = "proxy failed";
					break;
				case HttpRequestError.HttpProtocolError:
				case HttpRequestError.InvalidResponse:
					text2 = "bad HTTP answer";
					break;
				default:
					text2 = valueOrDefault.ToString();
					break;
				}
			}
			else
			{
				text2 = e.GetType().Name;
			}
			text = text2;
		}
		string detail = text + " (" + e.GetType().Name + ((ex != null) ? $" {ex.HttpRequestError}" : "") + ((ex2 != null) ? $", SocketException {ex2.SocketErrorCode}" : "") + ((ex3 != null) ? (", " + ex3.GetType().Name + ": " + Clip(ex3.Message.ReplaceLineEndings(" "), 160)) : "") + ((ex6 != e && ex6 != ex3 && !(ex6 is SocketException)) ? $", {ex6.GetType().Name}{((ex6 is Win32Exception ex7) ? $" 0x{ex7.NativeErrorCode:X8}" : "")}: {Clip(ex6.Message.ReplaceLineEndings(" "), 160)}" : "") + ")";
		return new Failure(text, detail);
	}

	private static T? Inner<T>(Exception e) where T : Exception
	{
		for (Exception innerException = e.InnerException; innerException != null; innerException = innerException.InnerException)
		{
			if (innerException is T result)
			{
				return result;
			}
		}
		return null;
	}

	private static IEnumerable<Exception> Chain(Exception e)
	{
		for (Exception x = e; x != null; x = x.InnerException)
		{
			yield return x;
		}
	}

	private static string Clip(string s, int most)
	{
		if (s.Length > most)
		{
			return s.Substring(0, most) + "…";
		}
		return s;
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

	internal static Result? SameRecordingTimed(IReadOnlyList<JsonElement> candidates, IReadOnlyList<LyricLine> untimed, string title, string artist, double duration)
	{
		string text = Words(CleanTitle(title));
		string text2 = Words(MainArtist(artist));
		long? num = SentLength(duration);
		if (num.HasValue)
		{
			long valueOrDefault = num.GetValueOrDefault();
			if (text.Length != 0 && text2.Length != 0)
			{
				List<JsonElement> list = new List<JsonElement>();
				List<double> list2 = new List<double>();
				foreach (JsonElement candidate in candidates)
				{
					double? num2 = Number(candidate, "duration");
					if (!num2.HasValue)
					{
						continue;
					}
					double valueOrDefault2 = num2.GetValueOrDefault();
					if (Math.Abs(valueOrDefault2 - (double)valueOrDefault) > 2.0 || Words(MainArtist(Text(candidate, "artistName") ?? "")) != text2 || Words(CleanTitle(Text(candidate, "trackName") ?? "")) != text)
					{
						continue;
					}
					Result result = Parse(candidate);
					if ((object)result != null && result.Status == LyricsStatus.Synced && SameWords(untimed, result.Lines))
					{
						num2 = FirstSung(result.Lines);
						if (num2.HasValue)
						{
							double valueOrDefault3 = num2.GetValueOrDefault();
							list.Add(candidate);
							list2.Add(valueOrDefault3);
						}
					}
				}
				if (list.Count == 0 || list2.Max() - list2.Min() > 1.5)
				{
					return null;
				}
				JsonElement? jsonElement = PickBest(list, title, duration);
				if (jsonElement.HasValue)
				{
					JsonElement valueOrDefault4 = jsonElement.GetValueOrDefault();
					return Parse(valueOrDefault4);
				}
				return null;
			}
		}
		return null;
	}

	internal static bool SameWords(IReadOnlyList<LyricLine> untimed, IReadOnlyList<LyricLine> timed)
	{
		HashSet<string> hashSet = WordSet(untimed);
		HashSet<string> hashSet2 = WordSet(timed);
		if (hashSet.Count == 0 || hashSet2.Count == 0)
		{
			return false;
		}
		int num = hashSet.Count(hashSet2.Contains);
		if ((double)num >= 0.6 * (double)hashSet.Count)
		{
			return (double)num >= 0.5 * (double)hashSet2.Count;
		}
		return false;
	}

	private static HashSet<string> WordSet(IReadOnlyList<LyricLine> lines)
	{
		return lines.Where((LyricLine l) => l.Text != "♪").SelectMany((LyricLine l) => Tokens(l.Text)).ToHashSet<string>(StringComparer.Ordinal);
	}

	private static double? FirstSung(IReadOnlyList<LyricLine> lines)
	{
		return lines.FirstOrDefault((LyricLine l) => l.Text != "♪" && Tokens(l.Text).Any())?.Time;
	}

	private static string Words(string s)
	{
		return string.Join(' ', Tokens(s));
	}

	private static IEnumerable<string> Tokens(string s)
	{
		StringBuilder word = new StringBuilder();
		foreach (char c in s)
		{
			if (char.IsLetterOrDigit(c))
			{
				word.Append(char.ToLowerInvariant(c));
			}
			else if (word.Length > 0)
			{
				yield return word.ToString();
				word.Clear();
			}
		}
		if (word.Length > 0)
		{
			yield return word.ToString();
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
