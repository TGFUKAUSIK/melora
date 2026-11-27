using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Ipc;
using Melora.Localization;
using Melora.Platform;
using Melora.Updates;
using Velopack;
using Velopack.Locators;
using Windows.System;

namespace Melora.App;

internal sealed class Updater
{
	public const string Feed = "https://melora.app";

	public static readonly TimeSpan Every = TimeSpan.FromHours(6);

	public static readonly TimeSpan AtMostEvery = TimeSpan.FromHours(20);

	public static readonly TimeSpan Later = TimeSpan.FromDays(1);

	private readonly Func<string, string?> setting;

	private readonly Action<string, string?> keep;

	private readonly DispatcherQueue queue;

	private readonly DispatcherQueueTimer timer;

	private static readonly HttpClient http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(20L)
	};

	private UpdateManager? manager;

	private UpdateInfo? info;

	private CancellationTokenSource? download;

	public Action? Found;

	public Action? Changed;

	private bool toldFeedIgnored;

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

	private string FeedNow
	{
		get
		{
			string value = setting("updatesFeed");
			if (string.IsNullOrWhiteSpace(value))
			{
				value = "https://melora.app";
			}
			return value;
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
			if (manager == null)
			{
				manager = new UpdateManager(FeedNow);
			}
			if (!manager.IsInstalled)
			{
				Set(State with
				{
					Phase = (asked ? "failed" : "idle"),
					Problem = (asked ? Strings.Get("Update.NotInstalled") : null)
				});
				return;
			}
			UpdateInfo found = await manager.CheckForUpdatesAsync();
			if (Installing)
			{
				return;
			}
			DateTimeOffset now = DateTimeOffset.Now;
			keep("updatesLastChecked", now.ToUnixTimeMilliseconds().ToString());
			toldNoFeed = false;
			if (found == null)
			{
				info = null;
				Set(State with
				{
					Phase = "upToDate",
					Release = null,
					LastCheckedMs = now.ToUnixTimeMilliseconds(),
					Problem = null
				});
				return;
			}
			MeloraRelease MeloraRelease = await Describe(found);
			if (Installing)
			{
				return;
			}
			if (!MeloraRelease.RunsOn(Environment.OSVersion.Version))
			{
				Log.Info("update: " + MeloraRelease.Version + " needs Windows " + MeloraRelease.MinimumSystem);
				info = null;
				Set(State with
				{
					Phase = "upToDate",
					Release = null,
					LastCheckedMs = now.ToUnixTimeMilliseconds(),
					Problem = null
				});
				return;
			}
			info = found;
			Set(State with
			{
				Phase = "available",
				Release = MeloraRelease,
				LastCheckedMs = now.ToUnixTimeMilliseconds(),
				Problem = null
			});
			long result;
			bool flag = setting("updatesLaterVersion") == MeloraRelease.Version && long.TryParse(setting("updatesLaterUntil"), out result) && DateTimeOffset.FromUnixTimeMilliseconds(result) > now;
			Log.Info("update: " + MeloraRelease.Version + " is out" + (flag ? " (put off)" : ""));
			if (!asked && !flag)
			{
				Found?.Invoke();
			}
		}
		catch (Exception ex) when (UpdateFailure.NoFeed(ex))
		{
			if (!toldNoFeed)
			{
				Log.Info("update: the update feed has none for Windows yet for Windows yet (" + ex.Message + "): nothing to install (not said again until a check finds one)");
			}
			toldNoFeed = true;
			if (!Installing)
			{
				DateTimeOffset now2 = DateTimeOffset.Now;
				keep("updatesLastChecked", now2.ToUnixTimeMilliseconds().ToString());
				info = null;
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

	private async Task<MeloraRelease> Describe(UpdateInfo found)
	{
		string version = found.TargetFullRelease.Version.ToString();
		string feedNow = FeedNow;
		try
		{
			Uri result;
			bool flag = Uri.TryCreate(feedNow, UriKind.Absolute, out result);
			if (flag)
			{
				string scheme = result.Scheme;
				bool flag2 = ((scheme == "http" || scheme == "https") ? true : false);
				flag = flag2;
			}
			string json = ((!flag) ? (await File.ReadAllTextAsync(Path.Combine(feedNow, "update.json"))) : (await http.GetStringAsync(new Uri(result, "update.json"))));
			MeloraRelease MeloraRelease = MeloraRelease.Parse(json);
			if ((object)MeloraRelease != null && MeloraRelease.Version == version)
			{
				return MeloraRelease with
				{
					Size = found.TargetFullRelease.Size
				};
			}
		}
		catch (Exception ex)
		{
			Log.Warn("update: no update.json: " + ex.Message);
		}
		List<string> added = (from l in (found.TargetFullRelease.NotesMarkdown ?? "").Split('\n')
			select l.Trim().TrimStart('-', '*', ' ') into l
			where l.Length > 0
			select l).ToList();
		return new MeloraRelease
		{
			Version = version,
			Added = added,
			Size = found.TargetFullRelease.Size
		};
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
		if (Busy || info == null || manager == null || State.Release == null)
		{
			return;
		}
		UpdateInfo target = info;
		long total = target.TargetFullRelease.Size;
		CancellationTokenSource cts = new CancellationTokenSource();
		try
		{
			download = cts;
			Set(State with
			{
				Phase = "downloading",
				Received = 0L,
				Total = total,
				Problem = null
			});
			try
			{
				await manager.DownloadUpdatesAsync(target, delegate(int percent)
				{
					queue.TryEnqueue(delegate
					{
						Guard.Run("update: progress", delegate
						{
							if (!cts.IsCancellationRequested && download == cts && State.Phase == "downloading")
							{
								Set(State with
								{
									Received = total * percent / 100
								});
							}
						});
					});
				}, cts.Token);
				cts.Token.ThrowIfCancellationRequested();
				if (!(await PackageTrusted(target.TargetFullRelease)))
				{
					Set(State with
					{
						Phase = "failed",
						Problem = Strings.Get("Update.Failed")
					});
					return;
				}
				Set(State with
				{
					Phase = "installing"
				});
				Log.Info("update: installing " + State.Release.Version);
				manager.WaitExitThenApplyUpdates(target.TargetFullRelease, silent: false, restart: true, new string[1] { "--updated" });
				Quitting.Now("update to " + State.Release.Version);
			}
			catch (Exception) when (cts.IsCancellationRequested)
			{
				Log.Info("update: download cancelled");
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

	private static async Task<bool> PackageTrusted(VelopackAsset asset)
	{
		return true;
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
