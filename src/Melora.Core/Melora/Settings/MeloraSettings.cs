using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Melora.Desktop;
using Melora.Lyrics;
using Melora.Taskbar;

namespace Melora.Settings;

public sealed class MeloraSettings
{
	public const string WeatherOnKey = "weatherOnByDefault";

	public const double IslandScaleMin = 0.85;

	public const double IslandScaleMax = 1.2;

	public const string DefaultMixerHotkey = "Win+Alt+M";

	public const string OldMixerHotkey = "Ctrl+Alt+M";

	public const string SpareMixerHotkey = "Win+Ctrl+Alt+M";

	public static readonly string[] MixerHotkeyDefaults = new string[3] { "Win+Alt+M", "Win+Ctrl+Alt+M", "Ctrl+Alt+M" };

	public const string TrialNoticeDismissedKey = "trialNoticeDismissed";

	[JsonPropertyName("desktopClock")]
	public bool DesktopClock { get; set; }

	[JsonPropertyName("desktopClockDate")]
	public bool DesktopClockDate { get; set; } = true;

	[JsonPropertyName("desktopClockTime")]
	public bool DesktopClockTime { get; set; } = true;

	[JsonPropertyName("desktopClockColor")]
	public string DesktopClockColor { get; set; } = "white";

	[JsonPropertyName("desktopClockCustomColor")]
	public string DesktopClockCustomColor { get; set; } = "#FF8FB0";

	[JsonPropertyName("desktopClockSize")]
	public double DesktopClockSize { get; set; } = 1.0;

	[JsonPropertyName("desktopClockGlow")]
	public bool DesktopClockGlow { get; set; } = true;

	[JsonPropertyName("desktopClockTransparent")]
	public bool DesktopClockTransparent { get; set; }

	[JsonPropertyName("desktopClockPosition")]
	public string DesktopClockPosition { get; set; } = "center";

	[JsonPropertyName("desktopClockMonitor")]
	public string? DesktopClockMonitor { get; set; }

	[JsonPropertyName("lockScreen")]
	public bool LockScreen { get; set; } = true;

	[JsonPropertyName("islandEnabled")]
	public bool Island { get; set; } = true;

	[JsonIgnore]
	public bool HeadphonesMoment => true;

	[JsonPropertyName("levelsInIsland")]
	public bool Levels { get; set; } = true;

	[JsonPropertyName("focusInIsland")]
	public bool Focus { get; set; } = true;

	[JsonPropertyName("chargingInIsland")]
	public bool Charging { get; set; } = true;

	[JsonPropertyName("islandLook")]
	public string IslandLook { get; set; } = "black";

	[JsonPropertyName("islandShape")]
	public string IslandShape { get; set; } = "classic";

	[JsonPropertyName("islandTimerPage")]
	public bool TimerPage { get; set; } = true;

	[JsonPropertyName("islandNotesPage")]
	public bool NotesPage { get; set; } = true;

	[JsonPropertyName("beatGlow")]
	public bool BeatGlow { get; set; }

	[JsonPropertyName("islandWeather")]
	public bool Weather { get; set; } = true;

	[JsonPropertyName("idleWeather")]
	public bool IdleWeather { get; set; } = true;

	[JsonPropertyName("glassTint")]
	public double GlassTint { get; set; } = 0.3;

	[JsonPropertyName("lockGlass")]
	public string LockGlass { get; set; } = "liquid";

	[JsonPropertyName("turningHeadphones")]
	public bool TurningHeadphones { get; set; } = true;

	[JsonPropertyName("lockRecord")]
	public bool LockRecord { get; set; } = true;

	[JsonPropertyName("lockSounds")]
	public bool LockSounds { get; set; } = true;

	[JsonPropertyName("unlockSound")]
	public bool UnlockSound { get; set; } = true;

	[JsonPropertyName("miniTheme")]
	public string MiniTheme { get; set; } = "album";

	[JsonPropertyName("browserVideos")]
	public bool BrowserVideos { get; set; } = true;

	[JsonPropertyName("beatGlowStyle")]
	public string BeatGlowStyle { get; set; } = "rim";

	[JsonPropertyName("glowThickness")]
	public double GlowThickness { get; set; } = 0.35;

	[JsonPropertyName("glowBrightness")]
	public double GlowBrightness { get; set; } = 0.6;

	[JsonPropertyName("glowMotion")]
	public string GlowMotion { get; set; } = "music";

	[JsonPropertyName("glowOwnColors")]
	public bool GlowOwnColors { get; set; }

	[JsonPropertyName("glowOnLock")]
	public bool GlowOnLock { get; set; } = true;

	[JsonPropertyName("glowFirst")]
	public int GlowFirst { get; set; } = 6;

	[JsonPropertyName("glowSecond")]
	public int GlowSecond { get; set; } = 3;

	[JsonPropertyName("desktopTurntable")]
	public bool DesktopTurntable { get; set; }

	[JsonPropertyName("desktopStyle")]
	public string DesktopStyle { get; set; } = "turntable";

	[JsonIgnore]
	public bool DesktopLyricsFallback
	{
		get
		{
			Dictionary<string, JsonElement>? other = Other;
			if (other == null || !other.TryGetValue("desktopLyricsFallback", out var value))
			{
				return true;
			}
			if (value.ValueKind == JsonValueKind.False)
			{
				return false;
			}
			return true;
		}
		set
		{
			if (Other == null)
			{
				Other = new Dictionary<string, JsonElement>();
			}
			Other["desktopLyricsFallback"] = JsonSerializer.SerializeToElement(value);
		}
	}

	[JsonIgnore]
	public string DesktopFallbackStyle
	{
		get
		{
			Dictionary<string, JsonElement>? other = Other;
			if (other == null || !other.TryGetValue("desktopFallbackStyle", out var value) || value.ValueKind != JsonValueKind.String)
			{
				return "turntable";
			}
			return value.GetString() ?? "turntable";
		}
		set
		{
			if (Other == null)
			{
				Other = new Dictionary<string, JsonElement>();
			}
			Other["desktopFallbackStyle"] = JsonSerializer.SerializeToElement(value);
		}
	}

	[JsonPropertyName("islandBig")]
	public bool IslandBig { get; set; }

	[JsonPropertyName("islandBigVinyl")]
	public bool IslandBigVinyl { get; set; } = true;

	[JsonPropertyName("islandScale")]
	public double IslandScale { get; set; } = 1.0;

	[JsonIgnore]
	public double IslandScaleClamped
	{
		get
		{
			if (!double.IsFinite(IslandScale))
			{
				return 1.0;
			}
			return Math.Clamp(IslandScale, 0.85, 1.2);
		}
	}

	[JsonPropertyName("islandWidget")]
	public string IslandWidget { get; set; } = "calendar";

	[JsonPropertyName("lyricsStyle")]
	public string LyricsStyle { get; set; } = "bigWords";

	[JsonPropertyName("lyricsBackdrop")]
	public string LyricsBackdrop { get; set; } = "black";

	[JsonPropertyName("lyricsInk")]
	public int LyricsInk { get; set; } = -1;

	[JsonPropertyName("lyricsPictures")]
	public bool LyricsPictures { get; set; } = true;

	[JsonPropertyName("lyricsOpenOnLock")]
	public bool LyricsOpenOnLock { get; set; }

	[JsonPropertyName("lyricsKeepScreenOn")]
	public bool LyricsKeepScreenOn { get; set; } = true;

	[JsonPropertyName("lyricsScatter")]
	public double LyricsScatter { get; set; } = 0.35;

	[JsonPropertyName("lyricsTilt")]
	public double LyricsTilt { get; set; } = 0.15;

	[JsonPropertyName("lyricsBulge")]
	public double LyricsBulge { get; set; } = 0.55;

	[JsonPropertyName("lyricsSync")]
	public double LyricsSync { get; set; } = LyricsLook.Lead;

	[JsonIgnore]
	public double LyricsSyncSeconds => Math.Clamp(LyricsSync, LyricsSyncMin, LyricsSyncMax);

	public const double LyricsSyncMin = -0.5;

	public const double LyricsSyncMax = 0.8;

	// Feature toggles that live in extension data (host-merged in App's settings
	// handler), so they need no schema migration: reduce-motion, translation,
	// and the per-app desktop-words exclusion list.
	[JsonIgnore]
	public bool ReduceMotion => OtherFlag("reduceMotion");

	[JsonIgnore]
	public bool TranslateLyrics => OtherFlag("translateLyrics");

	[JsonIgnore]
	public string TranslateLang => OtherTextValue("translateLang", "en");

	[JsonIgnore]
	public string[] ExcludedApps
	{
		get
		{
			string text = OtherTextValue("excludedApps", "");
			if (text.Length == 0)
			{
				return Array.Empty<string>();
			}
			HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			List<string> apps = new List<string>();
			foreach (string part in text.Split(new char[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
			{
				string name = part.Trim();
				if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
				{
					name = name.Substring(0, name.Length - 4);
				}
				if (name.Length > 0 && seen.Add(name))
				{
					apps.Add(name);
				}
			}
			return apps.ToArray();
		}
	}

	private bool OtherFlag(string key)
	{
		return Other != null && Other.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.True;
	}

	private string OtherTextValue(string key, string fallback)
	{
		if (Other != null && Other.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.String)
		{
			return value.GetString() ?? fallback;
		}
		return fallback;
	}

	[JsonPropertyName("lyricsCoverInWords")]
	public bool LyricsCoverInWords { get; set; }

	[JsonPropertyName("islandMonitor")]
	public string IslandMonitor { get; set; } = "primary";

	[JsonPropertyName("hideInFullScreen")]
	public bool HideInFullScreen { get; set; } = true;

	[JsonPropertyName("hideSystemVolume")]
	public bool HideSystemVolume { get; set; }

	[JsonPropertyName("mixerHotkey")]
	public string MixerHotkey { get; set; } = "Win+Alt+M";

	[JsonPropertyName("taskbar")]
	public TaskbarSettings Taskbar { get; set; } = new TaskbarSettings();

	[JsonPropertyName("lockClockFont")]
	public string LockClockFont { get; set; } = "rounded";

	[JsonPropertyName("lockClockGlass")]
	public bool LockClockGlass { get; set; }

	[JsonPropertyName("lockCoverHintSeen")]
	public bool LockCoverHintSeen { get; set; }

	[JsonPropertyName("lockLyricsHintSeen")]
	public bool LockLyricsHintSeen { get; set; }

	[JsonPropertyName("meloraLockHotkey")]
	public string meloraLockHotkey { get; set; } = "Ctrl+Alt+L";

	[JsonPropertyName("meloraLockIdle")]
	public int meloraLockIdle { get; set; }

	[JsonPropertyName("lockScreenCover")]
	public bool LockScreenCover { get; set; }

	[JsonExtensionData]
	public Dictionary<string, JsonElement>? Other { get; set; }

	[JsonPropertyName("desktopClockX")]
	public double? DesktopClockX { get; set; }

	[JsonPropertyName("desktopClockY")]
	public double? DesktopClockY { get; set; }

	[JsonPropertyName("desktopPlayerX")]
	public double? DesktopPlayerX { get; set; }

	[JsonPropertyName("desktopPlayerY")]
	public double? DesktopPlayerY { get; set; }

	[JsonPropertyName("desktopPlayerUnderClock")]
	public bool DesktopPlayerUnderClock { get; set; } = true;

	[JsonPropertyName("desktopMonitor")]
	public string DesktopMonitor { get; set; } = "primary";

	[JsonPropertyName("glowMonitor")]
	public string GlowMonitor { get; set; } = "island";

	[JsonPropertyName("islandCircle")]
	public string IslandCircle { get; set; } = "mirror";

	[JsonPropertyName("islandReadout")]
	public string IslandReadout { get; set; } = "cpu";

	[JsonPropertyName("liveScene")]
	public string LiveScene { get; set; } = "wall";

	[JsonPropertyName("liveReaction")]
	public double LiveReaction { get; set; } = 1.0;

	[JsonPropertyName("liveSpeed")]
	public double LiveSpeed { get; set; } = 1.0;

	[JsonPropertyName("liveAlways")]
	public bool LiveAlways { get; set; }

	[JsonPropertyName("lockClockSize")]
	public double LockClockSize { get; set; } = 1.0;

	[JsonPropertyName("lockBackground")]
	public string LockBackground { get; set; } = "cover";

	[JsonPropertyName("lockBlur")]
	public double LockBlur { get; set; } = 1.0;

	[JsonPropertyName("lockWallpaper")]
	public string? LockWallpaper { get; set; }

	[JsonPropertyName("lockLiveScene")]
	public string LockLiveScene { get; set; } = "wall";

	[JsonPropertyName("lockPlayerOpacity")]
	public double LockPlayerOpacity { get; set; } = 1.0;

	[JsonPropertyName("lockPlayerSize")]
	public double LockPlayerSize { get; set; } = 1.0;

	[JsonPropertyName("desktopPlayer")]
	public bool DesktopPlayer { get; set; }

	[JsonPropertyName("desktopPlayerOpacity")]
	public double DesktopPlayerOpacity { get; set; }

	[JsonPropertyName("desktopPlayerSize")]
	public double DesktopPlayerSize { get; set; } = 1.0;

	[JsonPropertyName("desktopPlayerPosition")]
	public string DesktopPlayerPosition { get; set; } = "underClock";

	[JsonPropertyName("desktopPlayerMonitor")]
	public string? DesktopPlayerMonitor { get; set; }

	[JsonPropertyName("wallpaperParallax")]
	public bool WallpaperParallax { get; set; }

	[JsonPropertyName("wallpaperParallaxAmount")]
	public double WallpaperParallaxAmount { get; set; } = 0.5;

	[JsonPropertyName("wallpaperWeather")]
	public bool WallpaperWeather { get; set; }

	[JsonPropertyName("wallpaperSpan")]
	public bool WallpaperSpan { get; set; }

	[JsonPropertyName("wallpaperFxMonitor")]
	public string? WallpaperFxMonitor { get; set; }

	[JsonPropertyName("keySounds")]
	public bool KeySounds { get; set; }

	[JsonPropertyName("keyProfile")]
	public string KeyProfile { get; set; } = "thocky";

	[JsonPropertyName("keyVolume")]
	public double KeyVolume { get; set; } = 0.6;

	[JsonPropertyName("keyRelease")]
	public bool KeyRelease { get; set; } = true;

	[JsonPropertyName("speedShown")]
	public bool SpeedShown { get; set; }

	[JsonPropertyName("speedColor")]
	public string SpeedColor { get; set; } = "graphite";

	[JsonPropertyName("speedBest")]
	public int SpeedBest { get; set; }

	[JsonPropertyName("buddyOrigin")]
	public double[]? BuddyOrigin { get; set; }

	[JsonPropertyName("weatherCity")]
	public string WeatherCity { get; set; } = "";

	[JsonPropertyName("islandTimer")]
	public double IslandTimer { get; set; } = 300.0;

	[JsonPropertyName("islandNotes")]
	public string IslandNotes { get; set; } = "";

	[JsonPropertyName("islandTasks")]
	public List<IslandTaskItem> IslandTasks { get; set; } = new List<IslandTaskItem>();

	[JsonPropertyName("timerSound")]
	public string TimerSound { get; set; } = "Alarm01";

	[JsonPropertyName("timerVolume")]
	public double TimerVolume { get; set; } = 0.8;

	[JsonPropertyName("performance")]
	public string Performance { get; set; } = "best";

	[JsonPropertyName("screenSaver")]
	public bool ScreenSaver { get; set; }

	[JsonPropertyName("screenSaverMinutes")]
	public int ScreenSaverMinutes { get; set; }

	[JsonPropertyName("screenSaverPassword")]
	public bool ScreenSaverPassword { get; set; } = true;

	[JsonIgnore]
	public long? TrialNoticeDismissed
	{
		get
		{
			Dictionary<string, JsonElement>? other = Other;
			if (other == null || !other.TryGetValue("trialNoticeDismissed", out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var value2))
			{
				return null;
			}
			return value2;
		}
		set
		{
			if (value.HasValue)
			{
				long valueOrDefault = value.GetValueOrDefault();
				if (Other == null)
				{
					Dictionary<string, JsonElement> dictionary = (Other = new Dictionary<string, JsonElement>());
				}
				using JsonDocument jsonDocument = JsonDocument.Parse(valueOrDefault.ToString(CultureInfo.InvariantCulture));
				Other["trialNoticeDismissed"] = jsonDocument.RootElement.Clone();
				return;
			}
			Other?.Remove("trialNoticeDismissed");
		}
	}

	private void UpgradeClockMonitor()
	{
		string desktopClockMonitor = DesktopClockMonitor;
		if (desktopClockMonitor == null || desktopClockMonitor.Length <= 0)
		{
			string desktopMonitor = DesktopMonitor;
			DesktopClockMonitor = ((desktopMonitor != null && desktopMonitor.Length > 0) ? desktopMonitor : "primary");
		}
	}

	private bool UpgradeClockKeys()
	{
		if (Other == null)
		{
			return false;
		}
		bool flag = false;
		if (Other.Remove("desktopClockStyle", out var value))
		{
			if (value.ValueKind == JsonValueKind.String && value.GetString() == "playing")
			{
				DesktopClockColor = "cover";
			}
			flag = true;
		}
		flag |= Other.Remove("desktopClockSeconds");
		flag |= Other.Remove("desktopClockBeat");
		return flag | UpgradeClockPlace();
	}

	private bool UpgradeClockPlace()
	{
		JsonElement value;
		bool flag = Other.Remove("desktopClockPlace", out value);
		JsonElement value2;
		bool flag2 = Other.Remove("desktopClockPlaces", out value2);
		double? num = Height(value);
		if (!num.HasValue && value2.ValueKind == JsonValueKind.Object)
		{
			foreach (JsonProperty item in value2.EnumerateObject())
			{
				double? num2 = Height(item.Value);
				if (num2.HasValue)
				{
					double valueOrDefault = num2.GetValueOrDefault();
					num = valueOrDefault;
					break;
				}
			}
		}
		if (num.HasValue)
		{
			double valueOrDefault2 = num.GetValueOrDefault();
			DesktopClockPosition = ClockPositions.Key(ClockPositions.Nearest(valueOrDefault2));
		}
		return flag || flag2;
		static double? Height(JsonElement xy)
		{
			if (xy.ValueKind != JsonValueKind.Array || xy.GetArrayLength() != 2 || xy[1].ValueKind != JsonValueKind.Number || !xy[1].TryGetDouble(out var value3) || !double.IsFinite(value3))
			{
				return null;
			}
			return value3;
		}
	}

	public bool UpgradeOldKeys()
	{
		UpgradeClockMonitor();
		bool flag = false;
		if (Other == null)
		{
			Dictionary<string, JsonElement> dictionary = (Other = new Dictionary<string, JsonElement>());
		}
		if (!Other.ContainsKey("weatherOnByDefault"))
		{
			Other["weatherOnByDefault"] = JsonDocument.Parse("true").RootElement.Clone();
			if (!Weather || !IdleWeather)
			{
				Weather = true;
				IdleWeather = true;
				flag = true;
			}
		}
		if (Other.Remove("sideVolume", out var value))
		{
			if (value.ValueKind == JsonValueKind.True)
			{
				Levels = true;
			}
			flag = true;
		}
		flag |= Other.Remove("sideVolumeMonitor");
		flag |= UpgradeClockKeys();
		UpgradeDesktopPlaces();
		return flag;
	}

	private void UpgradeDesktopPlaces()
	{
		if (!DesktopClockX.HasValue || !DesktopClockY.HasValue)
		{
			ClockPlace clockPlace = DesktopPlaces.Clock(this);
			double? desktopClockX = clockPlace.X;
			double? desktopClockY = clockPlace.Y;
			DesktopClockX = desktopClockX;
			DesktopClockY = desktopClockY;
		}
		if (!DesktopPlaces.HasOwnPlace(this))
		{
			DesktopPlayerUnderClock = DesktopPlaces.PlayerUnderClock(this);
			ClockPlace clockPlace2 = DesktopPlaces.Player(this);
			if (DesktopPlayerUnderClock)
			{
				DesktopPlayerX = null;
				DesktopPlayerY = null;
				return;
			}
			double? desktopClockY = clockPlace2.X;
			double? desktopClockX = clockPlace2.Y;
			DesktopPlayerX = desktopClockY;
			DesktopPlayerY = desktopClockX;
		}
	}
}
