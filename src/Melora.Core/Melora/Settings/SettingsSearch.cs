using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Melora.Localization;

namespace Melora.Settings;

public static class SettingsSearch
{
	public sealed record Place(string Id, string TitleKey, string[] Prefixes, Term[] Terms);

	public sealed record Term(string Words, string? Row = null);

	public sealed record Hit(string Place, string? Row);

	public static readonly Place[] Places = new Place[12]
	{
		new Place("Home", "Mini.Page.Home", Array.Empty<string>(), new Term[1]
		{
			new Term("music song track player playing play pause next previous skip cover artwork progress")
		}),
		new Place("Island", "Mini.Page.Island", new string[6] { "Mini.Island.", "Mini.Shape.", "Mini.Glass.", "Mini.Look.", "Mini.Big", "Mini.Compact" }, new Term[16]
		{
			new Term("notch dynamic capsule pill top", "Mini.Island.Switch"),
			new Term("size small large calendar files", "Mini.Island.Size"),
			new Term("hardware monitor cpu gpu ram memory disk network usage temperature stats", "Mini.Island.Size"),
			new Term("mirror camera webcam selfie", "Mini.Island.Size"),
			new Term("tasks todo to-do reminders checklist", "Mini.Island.Size"),
			new Term("weather forecast temperature rain sun city location", "Mini.Island.Weather"),
			new Term("timer countdown stopwatch alarm", "Mini.Island.Timer"),
			new Term("notes note memo", "Mini.Island.Notes"),
			new Term("videos youtube browser chrome edge firefox netflix twitch", "Mini.Island.BrowserVideos"),
			new Term("volume brightness levels osd", "Mini.Island.Levels"),
			new Term("battery charging power plug", "Mini.Island.Charging"),
			new Term("fullscreen games gaming", "Mini.Island.FullScreen"),
			new Term("monitor screen display mouse pointer cursor", "Mini.Island.Monitor"),
			new Term("scale zoom bigger smaller", "Mini.Island.Scale"),
			new Term("look glass black transparent tint see-through", "Mini.Island.Look"),
			new Term("headphones earbuds airpods bluetooth moments")
		}),
		new Place("LockScreen", "Mini.Page.LockScreen", new string[2] { "Mini.LockScreen.", "Mini.Lock." }, new Term[15]
		{
			new Term("lockscreen locked"),
			new Term("Melora lock shortcut hotkey win+l", "Mini.Lock.MeloraLock"),
			new Term("gestures gesture click tap swipe double tips lyrics", "Mini.Lock.Tips"),
			new Term("vinyl record turntable", "Mini.Lock.Record"),
			new Term("card player", "Mini.Lock.Player"),
			new Term("bigger smaller larger see-through transparent opacity size", "Mini.Lock.Player"),
			new Term("glass liquid frosted blur", "Mini.Lock.Glass"),
			new Term("sounds click", "Mini.Lock.Sounds"),
			new Term("idle away inactive", "Mini.Lock.Idle"),
			new Term("spotlight windows picture", "Mini.Lock.WindowsPicture"),
			new Term("background wallpaper photo image source cover desktop", "Mini.Lock.Background"),
			new Term("blur blurred sharp soft", "Mini.Lock.Blur"),
			new Term("live scene animated moving aurora", "Mini.Lock.Source.live"),
			new Term("gallery choose", "Mini.Lock.Picture"),
			new Term("clock time date font fonts weekday day aa", "Mini.Lock.Clock")
		}),
		new Place("Desktop", "Mini.Page.Desktop", new string[6] { "Mini.Desktop.", "Mini.DesktopStyle.", "Mini.Clock.", "Mini.ClockStyle.", "Mini.DesktopPlayer.", "Taskbar." }, new Term[12]
		{
			new Term("scene turntable vinyl record aura sleeve wallpaper", "Mini.Desktop.Switch"),
			new Term("clock time date seconds widget", "Mini.Clock.Switch"),
			new Term("position place move where center centre middle top bottom drag arrange anywhere", "Mini.Clock.Position"),
			new Term("match wallpaper colour color adapt auto automatic contrast", "Mini.Clock.Color"),
			new Term("player music song controls playback play pause next previous buttons", "Mini.DesktopPlayer.Switch"),
			new Term("desktop player", "Mini.DesktopPlayer.Switch"),
			new Term("under below beneath clock", "Mini.DesktopPlayer.UnderClock"),
			new Term("taskbar task bar transparent translucent translucenttb blur acrylic", "Taskbar.Switch"),
			new Term("maximized maximised window start search", "Taskbar.When"),
			new Term("live wallpaper always keep scene nothing playing desktop", "Mini.Desktop.LiveAlways"),
			new Term("no lyrics missing fallback unavailable words", "Mini.Desktop.LyricsFallback"),
			new Term("fallback style turntable sleeve", "Mini.Desktop.FallbackStyle")
		}),
		new Place("WallpaperEffects", "Mini.Page.WallpaperEffects", new string[1] { "Mini.WallpaperFx." }, new Term[4]
		{
			new Term("parallax mouse pointer move moving motion depth 3d tilt wallpaper engine live", "Mini.WallpaperFx.Parallax"),
			new Term("weather rain raining snow snowing sleet storm thunder drops falling", "Mini.WallpaperFx.Weather"),
			new Term("span stretch across dual two monitors displays screens one picture panorama", "Mini.WallpaperFx.Span"),
			new Term("show on which second left right main only", "Mini.WallpaperFx.ShowOn")
		}),
		new Place("Lyrics", "Mini.Page.Lyrics", new string[1] { "Mini.Lyrics." }, new Term[6]
		{
			new Term("karaoke words song text"),
			new Term("styles lines big words stars lens terminal", "Mini.Lyrics.Style"),
			new Term("colour color ink", "Mini.Lyrics.TextColor"),
			new Term("background backdrop cover aura", "Mini.Lyrics.Background"),
			new Term("lock locked", "Mini.Lyrics.OpenOnLock"),
			new Term("awake sleep screen", "Mini.Lyrics.KeepScreenOn")
		}),
		new Place("Sound", "Mini.Page.Sound", new string[1] { "Mixer." }, new Term[3]
		{
			new Term("mixer volume audio loud quiet per-app eartrumpet"),
			new Term("speakers headphones output device", "Mixer.Output"),
			new Term("apps applications programs", "Mixer.Apps")
		}),
		new Place("BeatGlow", "Mini.Page.BeatGlow", new string[3] { "Mini.BeatGlow.", "Mini.GlowStyle.", "Mini.GlowMotion." }, new Term[3]
		{
			new Term("glow edges edge light rim border pulse ambient ambilight"),
			new Term("colours colors", "Mini.BeatGlow.Colors"),
			new Term("lock", "Mini.BeatGlow.OnLock")
		}),
		new Place("Keys", "Mini.Page.Keys", new string[1] { "Mini.Keys." }, new Term[2]
		{
			new Term("keyboard typing keys clicky mechanical sounds", "Mini.Keys.Sounds"),
			new Term("michael buddy cat companion speed wpm record", "Mini.Keys.Michael")
		}),
		new Place("Displays", "Mini.Page.Displays", new string[1] { "Mini.Displays." }, new Term[1]
		{
			new Term("monitors monitor screens screen multiple second external")
		}),
		new Place("General", "Mini.Page.General", new string[5] { "Mini.General.", "Mini.Theme.", "Mini.Performance.", "Mini.About.", "Mini.Updates." }, new Term[9]
		{
			new Term("updates update upgrade version download new", "Mini.Updates.Title"),
			new Term("theme look appearance dark light mode", "Mini.General.Look"),
			new Term("login startup boot autostart", "Mini.General.Login"),
			new Term("screensaver screen saver idle", "Mini.General.ScreenSaver"),
			new Term("performance speed fast slow low-end lowend lag animations effects", "Mini.General.Performance"),
			new Term("mixer hotkey shortcut", "Mini.General.MixerHotkey"),
			new Term("windows volume flyout osd", "Mini.General.HideSystemVolume"),
			new Term("help tour guide tutorial michael", "Mini.General.HowToUse"),
			new Term("quit exit", "Mini.General.Quit")
		}),
		new Place("Wallpapers", "Mini.Wallpapers", Array.Empty<string>(), new Term[1]
		{
			new Term("wallpaper wallpapers background pictures paintings gallery art images photos")
		})
	};

	private static SettingsIndex? index;

	public static SettingsIndex Index => index ?? (index = new SettingsIndex((string k) => Strings.Get(k), Strings.Keys()));

	public static IReadOnlyList<Hit> Find(string query)
	{
		return Index.Find(query);
	}

	public static string Normalize(string s)
	{
		StringBuilder stringBuilder = new StringBuilder(s.Length);
		string text = s.Normalize(NormalizationForm.FormD);
		foreach (char c in text)
		{
			UnicodeCategory unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
			bool flag = (uint)(unicodeCategory - 5) <= 2u;
			if (flag || ((c == '\'' || c == '‘' || c == '’') ? true : false))
			{
				continue;
			}
			if (char.IsLetterOrDigit(c))
			{
				stringBuilder.Append(char.ToLowerInvariant(c));
			}
			else if (stringBuilder.Length > 0)
			{
				if (stringBuilder[stringBuilder.Length - 1] != ' ')
				{
					stringBuilder.Append(' ');
				}
			}
		}
		return stringBuilder.ToString().TrimEnd();
	}

	public static bool IsLabel(string key, string text)
	{
		string text2 = key.Substring(key.LastIndexOf('.') + 1);
		if (text2.EndsWith("Detail", StringComparison.Ordinal) || text2.EndsWith("Caption", StringComparison.Ordinal) || text2.EndsWith("About", StringComparison.Ordinal) || key.Contains("About.", StringComparison.Ordinal))
		{
			return false;
		}
		string text3 = text.Trim();
		int length = text3.Length;
		if (length > 0 && length <= 40 && !text3.Contains('{') && !text3.EndsWith('.') && !text3.EndsWith('…'))
		{
			return !text3.EndsWith("...", StringComparison.Ordinal);
		}
		return false;
	}
}
