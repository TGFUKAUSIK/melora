using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Ipc;
using Melora.Localization;
using Melora.Platform;
using Melora.Updates;
using Windows.System;

namespace Melora.App;

internal sealed class Updater
{
	public const string Owner = "TGFUKAUSIK";

	public const string Repo = "melora";

	public const string Feed = "https://github.com/TGFUKAUSIK/melora/releases";

	public static readonly TimeSpan Every = TimeSpan.FromHours(6);

	public static readonly TimeSpan AtMostEvery = TimeSpan.FromHours(20);

	public static readonly TimeSpan Later = TimeSpan.FromDays(1);

	private static readonly Uri Latest = new Uri("https://api.github.com/repos/TGFUKAUSIK/melora/releases/latest");

	private static Uri LatestNow()
	{
		string text = Environment.GetEnvironmentVariable("MELORA_UPDATE_API");
		if (Uri.TryCreate(text, UriKind.Absolute, out Uri result) && (result.Scheme == Uri.UriSchemeHttp || result.Scheme == Uri.UriSchemeHttps))
		{
			return result;
		}
		return Latest;
	}

	private readonly Func<string, string?> setting;

	private readonly Action<string, string?> keep;

	private readonly DispatcherQueue queue;

	private readonly DispatcherQueueTimer timer;

	private static readonly HttpClient http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(60L)
	};

	private string? downloadUrl;

	private string? downloadName;

	private string? downloadSha;

	private long downloadSize;

	private CancellationTokenSource? download;

	public Action? Found;

	public Action? Changed;

	private bool toldNoFeed;

	public UpdateState State { get; private set; }

	public static string Current
	{
		get
		{
			Assembly assembly = typeof(Updater).Assembly;
			string text = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
			if (text != null && text.Length > 0)
			{
				int num = text.IndexOf('+');
				string text2 = ((num >= 0) ? text.Substring(0, num) : text);
				if (text2.Contains('-'))
				{
					return text2;
				}
			}
			Version version = assembly.GetName().Version;
			if ((object)version == null)
			{
				return "0";
			}
			return $"{version.Major}.{version.Minor}.{version.Build}";
		}
	}

	static Updater()
	{
		http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Melora", Current));
		http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
	}

	public bool AutoCheck
	{
		get
		{
			return setting("updatesAutoCheck") != "false";
		}
		set
		{
			keep("updatesAutoCheck", value ? "true" : "false");
			Set(State with
			{
				AutoCheck = value
			});
			if (value)
			{
				Schedule(TimeSpan.FromSeconds(5L));
			}
		}
	}

	private DateTimeOffset? LastChecked
	{
		get
		{
			if (!long.TryParse(setting("updatesLastChecked"), out var result))
			{
				return null;
			}
			return DateTimeOffset.FromUnixTimeMilliseconds(result);
		}
	}

	private bool Busy
	{
		get
		{
			switch (State.Phase)
			{
			case "checking":
			case "downloading":
			case "installing":
				return true;
			default:
				return false;
			}
		}
	}

	private bool Installing
	{
		get
		{
			string phase = State.Phase;
			if (phase == "downloading" || phase == "installing")
			{
				return true;
			}
			return false;
		}
	}

	public Updater(DispatcherQueue queue, Func<string, string?> setting, Action<string, string?> keep)
	{
		this.setting = setting;
		this.keep = keep;
		this.queue = queue;
		State = new UpdateState("idle", Current, null, 0L, 0L, null, LastChecked?.ToUnixTimeMilliseconds(), AutoCheck);
		timer = queue.CreateTimer();
		timer.IsRepeating = false;
		timer.Tick += delegate
		{
			Guard.RunAsync("update: timed check", async delegate
			{
				timer.Stop();
				try
				{
					await CheckIfDue();
				}
				finally
				{
					Schedule(Every);
				}
			});
		};
	}

	public void Start()
	{
		Schedule(TimeSpan.FromSeconds(60L));
	}

	private void Schedule(TimeSpan after)
	{
		timer.Stop();
		timer.Interval = after;
		timer.Start();
	}

	private async Task CheckIfDue()
	{
		if (!AutoCheck || Busy)
		{
			return;
		}
		DateTimeOffset? lastChecked = LastChecked;
		if (lastChecked.HasValue)
		{
			DateTimeOffset valueOrDefault = lastChecked.GetValueOrDefault();
			if (DateTimeOffset.Now - valueOrDefault < AtMostEvery && State.Release == null)
			{
				return;
			}
		}
		await Check(asked: false);
	}

	public async Task Check(bool asked)
	{
		if (Busy)
		{
			return;
		}
		if (asked)
		{
			Set(State with
			{
				Phase = "checking",
				Problem = null
			});
		}
		try
		{
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, LatestNow());
			using HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
			if (response.StatusCode == HttpStatusCode.NotFound || response.StatusCode == HttpStatusCode.Gone)
			{
				toldNoFeed = false;
				MarkChecked();
				return;
			}
			response.EnsureSuccessStatusCode();
			await using Stream stream = await response.Content.ReadAsStreamAsync();
			using JsonDocument document = await JsonDocument.ParseAsync(stream);
			JsonElement root = document.RootElement;
			if (root.TryGetProperty("draft", out JsonElement draft) && draft.GetBoolean())
			{
				MarkChecked();
				return;
			}
			if (root.TryGetProperty("prerelease", out JsonElement prerelease) && prerelease.GetBoolean())
			{
				MarkChecked();
				return;
			}
			string tag = root.TryGetProperty("tag_name", out JsonElement tagElement) ? (tagElement.GetString() ?? "") : "";
			string version = tag.TrimStart('v', 'V');
			if (version.Length == 0 || MeloraRelease.Compare(version, Current) <= 0)
			{
				MarkChecked();
				return;
			}
			string? setupUrl = null;
			string? setupName = null;
			string? digest = null;
			long size = 0L;
			if (root.TryGetProperty("assets", out JsonElement assets) && assets.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement asset in assets.EnumerateArray())
				{
					string name = asset.TryGetProperty("name", out JsonElement nameElement) ? (nameElement.GetString() ?? "") : "";
					if (!name.StartsWith("Melora-", StringComparison.OrdinalIgnoreCase) || !name.EndsWith("-Setup.exe", StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					setupUrl = asset.TryGetProperty("browser_download_url", out JsonElement urlElement) ? urlElement.GetString() : null;
					setupName = name;
					digest = asset.TryGetProperty("digest", out JsonElement digestElement) ? digestElement.GetString() : null;
					size = asset.TryGetProperty("size", out JsonElement sizeElement) ? sizeElement.GetInt64() : 0L;
					break;
				}
			}
			if (string.IsNullOrWhiteSpace(setupUrl))
			{
				Log.Warn("update: " + version + " has no setup for Windows");
				MarkChecked();
				return;
			}
			string? sha = null;
			if (!string.IsNullOrWhiteSpace(digest) && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
			{
				sha = digest.Substring("sha256:".Length).Trim();
			}
			MeloraRelease found = new MeloraRelease
			{
				Version = version,
				Date = root.TryGetProperty("published_at", out JsonElement published) ? published.GetString() : null,
				Url = root.TryGetProperty("html_url", out JsonElement html) ? html.GetString() : Feed,
				Size = size,
				Added = Notes(root.TryGetProperty("body", out JsonElement body) ? body.GetString() : null)
			};
			if (Installing)
			{
				return;
			}
			if (!found.RunsOn(Environment.OSVersion.Version))
			{
				Log.Info("update: " + found.Version + " needs Windows " + found.MinimumSystem);
				MarkChecked();
				return;
			}
			DateTimeOffset now = DateTimeOffset.Now;
			keep("updatesLastChecked", now.ToUnixTimeMilliseconds().ToString());
			toldNoFeed = false;
			downloadUrl = setupUrl;
			downloadName = setupName;
			downloadSha = sha;
			downloadSize = size;
			Set(State with
			{
				Phase = "available",
				Release = found,
				LastCheckedMs = now.ToUnixTimeMilliseconds(),
				Problem = null
			});
			long result;
			bool flag = setting("updatesLaterVersion") == found.Version && long.TryParse(setting("updatesLaterUntil"), out result) && DateTimeOffset.FromUnixTimeMilliseconds(result) > now;
			Log.Info("update: " + found.Version + " is out" + (flag ? " (put off)" : ""));
			if (!asked && !flag)
			{
				Found?.Invoke();
			}
		}
		catch (Exception ex) when (UpdateFailure.NoFeed(ex))
		{
			if (!toldNoFeed)
			{
				Log.Info("update: the releases page has none for Windows yet (" + ex.Message + "): nothing to install (not said again until a check finds one)");
			}
			toldNoFeed = true;
			if (!Installing)
			{
				DateTimeOffset now2 = DateTimeOffset.Now;
				keep("updatesLastChecked", now2.ToUnixTimeMilliseconds().ToString());
				Set(State with
				{
					Phase = "upToDate",
					Release = null,
					LastCheckedMs = now2.ToUnixTimeMilliseconds(),
					Problem = Strings.Get("Update.NoFeed")
				});
			}
		}
		catch (Exception ex2)
		{
			Log.Warn("update: check failed: " + ex2.Message);
			if (!Installing)
			{
				Set(State with
				{
					Phase = (asked ? "failed" : "idle"),
					Problem = (asked ? Strings.Get("Update.Unreachable") : null)
				});
			}
		}
	}

	private void MarkChecked()
	{
		DateTimeOffset now = DateTimeOffset.Now;
		keep("updatesLastChecked", now.ToUnixTimeMilliseconds().ToString());
		downloadUrl = null;
		downloadName = null;
		downloadSha = null;
		downloadSize = 0L;
		Set(State with
		{
			Phase = "upToDate",
			Release = null,
			LastCheckedMs = now.ToUnixTimeMilliseconds(),
			Problem = null
		});
	}

	private static List<string> Notes(string? markdown)
	{
		List<string> list = new List<string>();
		if (string.IsNullOrWhiteSpace(markdown))
		{
			return list;
		}
		bool wanted = true;
		foreach (string raw in markdown.Split('\n'))
		{
			string line = raw.Trim();
			if (line.StartsWith("#", StringComparison.Ordinal))
			{
				string heading = line.TrimStart('#').Trim().ToLowerInvariant();
				wanted = !(heading.StartsWith("requirements", StringComparison.Ordinal) || heading.StartsWith("install", StringComparison.Ordinal) || heading.StartsWith("download", StringComparison.Ordinal) || heading.StartsWith("notes", StringComparison.Ordinal));
				continue;
			}
			if (!wanted || !(line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal)))
			{
				continue;
			}
			string text = Clean(line.Substring(2));
			if (text.Length > 0)
			{
				list.Add(text);
			}
		}
		if (list.Count == 0)
		{
			list.Add(Strings.Get("Update.SeeNotes"));
		}
		return list;
	}

	private static string Clean(string text)
	{
		string value = Regex.Replace(text, "\\[([^\\]]+)\\]\\([^)]*\\)", "$1");
		value = value.Replace("**", "").Replace("`", "");
		return value.Trim().TrimEnd('.');
	}

	public void PutOff()
	{
		MeloraRelease release = State.Release;
		if ((object)release != null)
		{
			keep("updatesLaterVersion", release.Version);
			keep("updatesLaterUntil", (DateTimeOffset.Now + Later).ToUnixTimeMilliseconds().ToString());
		}
	}

	public async Task Install()
	{
		if (Busy || State.Release == null || string.IsNullOrWhiteSpace(downloadUrl))
		{
			return;
		}
		MeloraRelease release = State.Release;
		string path = Path.Combine(Path.GetTempPath(), string.IsNullOrWhiteSpace(downloadName) ? "Melora-" + release.Version + "-Setup.exe" : downloadName);
		CancellationTokenSource cts = new CancellationTokenSource();
		try
		{
			download = cts;
			Set(State with
			{
				Phase = "downloading",
				Received = 0L,
				Total = downloadSize,
				Problem = null
			});
			try
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
				using HttpResponseMessage response = await http.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, cts.Token);
				response.EnsureSuccessStatusCode();
				long total = response.Content.Headers.ContentLength ?? downloadSize;
				using (Stream input = await response.Content.ReadAsStreamAsync(cts.Token))
				{
					using FileStream output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
					byte[] buffer = new byte[81920];
					long received = 0L;
					long reported = 0L;
					int read;
					while ((read = await input.ReadAsync(buffer, cts.Token)) > 0)
					{
						await output.WriteAsync(buffer.AsMemory(0, read), cts.Token);
						received += read;
						long now = Environment.TickCount64;
						if (now - reported >= 100)
						{
							reported = now;
							long soFar = received;
							queue.TryEnqueue(delegate
							{
								Guard.Run("update: progress", delegate
								{
									if (!cts.IsCancellationRequested && download == cts && State.Phase == "downloading")
									{
										Set(State with
										{
											Received = soFar,
											Total = total
										});
									}
								});
							});
						}
					}
				}
				cts.Token.ThrowIfCancellationRequested();
				if (!(await Trusted(path, downloadSha, downloadSize, cts.Token)))
				{
					Log.Warn("update: the download does not match the release");
					TryDelete(path);
					Set(State with
					{
						Phase = "failed",
						Problem = Strings.Get("Update.Failed")
					});
					return;
				}
				Set(State with
				{
					Phase = "installing",
					Received = downloadSize,
					Total = downloadSize
				});
				Log.Info("update: installing " + release.Version);
				Launch(path);
				Quitting.Now("update to " + release.Version);
			}
			catch (Exception) when (cts.IsCancellationRequested)
			{
				Log.Info("update: download cancelled");
				TryDelete(path);
				Set(State with
				{
					Phase = "available",
					Received = 0L,
					Problem = null
				});
			}
			catch (Exception e)
			{
				Log.Error("update: install", e);
				TryDelete(path);
				Set(State with
				{
					Phase = "failed",
					Problem = Strings.Get("Update.Failed")
				});
			}
			finally
			{
				if (download == cts)
				{
					download = null;
				}
			}
		}
		finally
		{
			if (cts != null)
			{
				((IDisposable)cts).Dispose();
			}
		}
	}

	private static async Task<bool> Trusted(string path, string? sha, long size, CancellationToken token)
	{
		FileInfo file = new FileInfo(path);
		if (!file.Exists || (size > 0 && file.Length != size))
		{
			return false;
		}
		if (string.IsNullOrWhiteSpace(sha))
		{
			return true;
		}
		using FileStream stream = File.OpenRead(path);
		byte[] hash = await SHA256.HashDataAsync(stream, token);
		return string.Equals(Convert.ToHexString(hash), sha, StringComparison.OrdinalIgnoreCase);
	}

	private static void Launch(string setup)
	{
		string script = "Wait-Process -Id " + Environment.ProcessId + " -Timeout 180 -ErrorAction SilentlyContinue; Start-Process -FilePath '" + setup.Replace("'", "''") + "'";
		string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
		try
		{
			Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + encoded)
			{
				UseShellExecute = false,
				CreateNoWindow = true
			});
		}
		catch (Exception ex)
		{
			Log.Warn("update: could not start the setup: " + ex.Message);
		}
	}

	private static void TryDelete(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch (Exception ex)
		{
			Log.Warn("update: could not remove the download: " + ex.Message);
		}
	}

	public void Cancel()
	{
		if (!(State.Phase != "downloading"))
		{
			download?.Cancel();
		}
	}

	private void Set(UpdateState s)
	{
		State = s;
		Changed?.Invoke();
	}
}
