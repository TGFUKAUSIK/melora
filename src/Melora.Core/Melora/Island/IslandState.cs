using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Audio;
using Melora.Hardware;
using Melora.Headphones;
using Melora.Mirror;
using Melora.Settings;
using Melora.Weather;
using Melora.Licence;

namespace Melora.Island;

public sealed class IslandState
{
	private bool open;

	private double scale = 1.0;

	public bool Hovered { get; set; }

	public bool Open
	{
		get
		{
			return open;
		}
		set
		{
			open = value;
			if (!value)
			{
				AlarmOpen = false;
			}
		}
	}

	public TimeSpan? TimerNotice { get; set; }

	public TrialNoticeKind TrialNotice { get; set; }

	public bool ShowDevices { get; set; }

	public IReadOnlyList<OutputDevice> Outputs { get; set; } = Array.Empty<OutputDevice>();

	public string? CurrentOutput { get; set; }

	public double OutputVolume { get; set; } = 0.5;

	public IReadOnlyList<AppAudio> PickerApps { get; set; } = Array.Empty<AppAudio>();

	public bool Portable { get; set; } = true;

	public int PickerRows
	{
		get
		{
			if (!ShowDevices)
			{
				return 0;
			}
			return Math.Max(1, Outputs.Count + PickerApps.Count);
		}
	}

	public bool HasVolume
	{
		get
		{
			if (Outputs.Count > 0)
			{
				return CurrentOutput != null;
			}
			return false;
		}
	}

	public string CurrentSymbol
	{
		get
		{
			OutputDevice outputDevice = Outputs.FirstOrDefault((OutputDevice o) => o.Id == CurrentOutput);
			if ((object)outputDevice == null)
			{
				return "laptopcomputer";
			}
			return OutputSymbol(outputDevice);
		}
	}

	public bool CurrentIsAirPods
	{
		get
		{
			OutputDevice outputDevice = Outputs.FirstOrDefault((OutputDevice o) => o.Id == CurrentOutput);
			if ((object)outputDevice != null && outputDevice.Kind == OutputKind.Bluetooth)
			{
				return AppleProximity.ShowsAirPods(outputDevice.Name);
			}
			return false;
		}
	}

	public LockIndicator Lock { get; set; }

	public bool LockSwung { get; set; }

	public Forecast? Weather { get; set; }

	public WeatherStatus? WeatherState { get; set; }

	public IslandPage Page { get; set; }

	public bool PageSlide { get; set; }

	public bool PageOnward { get; set; } = true;

	public HeadphonesInfo? Headphones { get; set; }

	public HeadphonesInfo? IdleHeadphones { get; set; }

	public bool PinnedHeadphones { get; set; }

	public bool HasMusic { get; set; }

	public LevelHud? Hud { get; set; }

	public bool BigStyle { get; set; }

	public bool ScreenLocked { get; set; }

	public BigTab BigTab { get; set; }

	public bool FileDrag { get; set; }

	public bool LeyPeek { get; set; }

	public bool CoverLifted { get; set; }

	public bool ForceHeadphones { get; set; }

	public bool BigVinyl { get; set; } = true;

	public double Scale
	{
		get
		{
			return scale;
		}
		set
		{
			scale = Island.ClampScale(value);
		}
	}

	public bool CompactPreview { get; set; }

	public bool BigShown
	{
		get
		{
			if (BigStyle)
			{
				return !CompactPreview;
			}
			return false;
		}
	}

	public bool IdleWeather { get; set; }

	public bool TimerPageOn { get; set; } = true;

	public bool NotesPageOn { get; set; } = true;

	public bool HeadphonesFirst
	{
		get
		{
			if (IdleHeadphones != null)
			{
				if (!PinnedHeadphones)
				{
					return ForceHeadphones;
				}
				return true;
			}
			return false;
		}
	}

	public bool WeatherFirst
	{
		get
		{
			if (IdleWeather && Weather != null && !HasMusic && !HeadphonesFirst)
			{
				return !BigStyle;
			}
			return false;
		}
	}

	public IReadOnlyList<IslandPage> Pages
	{
		get
		{
			List<IslandPage> list = new List<IslandPage> { IslandPage.Home };
			if (Weather != null && !WeatherFirst)
			{
				list.Add(IslandPage.Weather);
			}
			if (TimerPageOn)
			{
				list.Add(IslandPage.Timer);
			}
			if (NotesPageOn && !ScreenLocked)
			{
				list.Add(IslandPage.Notes);
			}
			return list;
		}
	}

	public bool Bare
	{
		get
		{
			if (!HasMusic && !HeadphonesFirst && Headphones == null && Lock == LockIndicator.None && !TimerNotice.HasValue && TrialNotice == TrialNoticeKind.None)
			{
				return !WeatherFirst;
			}
			return false;
		}
	}

	public IslandMode Mode => ModeFor(Open, Hovered, FileDrag);

	public IslandMode ClosedMode => ModeFor(open: false, hovered: false, fileDrag: false);

	public IslandMode UnderPanel => Underneath(Open, Hovered, FileDrag);

	public CircleFace Face { get; set; }

	public HardwareReadout Readout { get; set; }

	public HardwareSnapshot? Hardware { get; set; }

	public MirrorLook Mirror { get; set; }

	public MirrorTrouble? MirrorTrouble { get; set; }

	public BigWidget Widget { get; set; }

	public bool Paged
	{
		get
		{
			IslandMode mode = Mode;
			if (mode == IslandMode.Player || mode == IslandMode.HeadphonesOpen || (uint)(mode - 11) <= 2u)
			{
				return true;
			}
			return false;
		}
	}

	public int PageIndex => Math.Max(0, Pages.ToList().IndexOf(Page));

	public IslandTimer? Timer { get; set; }

	public bool AlarmOpen { get; set; }

	public string AlarmSound { get; set; } = "Alarm01";

	public double AlarmVolume { get; set; } = 0.8;

	public IReadOnlyList<string> AlarmSoundsHere { get; set; } = Array.Empty<string>();

	public string Notes { get; set; } = "";

	public bool NotesEditing { get; set; }

	public IReadOnlyList<IslandTaskItem> Tasks { get; set; } = Array.Empty<IslandTaskItem>();

	public IReadOnlySet<string> TickedTasks => TaskTicks.Ticked(Tasks);

	public DateTime CalendarDay { get; set; } = DateTime.Today;

	public DateTime? FixedToday { get; set; }

	public IReadOnlyList<CalendarEvent> CalendarEvents { get; set; } = Array.Empty<CalendarEvent>();

	public CalendarAccess CalendarAccess { get; set; }

	public LeyShelf? Shelf { get; set; }

	public IReadOnlyList<string> LeyFiles => Shelf?.Files ?? Array.Empty<string>();

	public LeyZone? DropTarget { get; set; }

	public bool HeadphonesPlaying { get; set; }

	public string OutputSymbol(OutputDevice d)
	{
		switch (d.Kind)
		{
		case OutputKind.Speakers:
			return Portable ? "laptopcomputer" : "hifispeaker";
		case OutputKind.Headphones:
			return "headphones";
		case OutputKind.Bluetooth:
			return d.Name.Contains("speaker", StringComparison.OrdinalIgnoreCase) ? "hifispeaker" : "headphones";
		case OutputKind.Hdmi:
		case OutputKind.DisplayPort:
			return "display";
		default:
			return "hifispeaker";
		}
	}

	private IslandMode ModeFor(bool open, bool hovered, bool fileDrag)
	{
		IslandMode islandMode = Underneath(open, hovered, fileDrag);
		LevelHud hud = Hud;
		if ((object)hud == null || !LevelPanel.Covers(islandMode, hud, ShowDevices, fileDrag))
		{
			return islandMode;
		}
		return IslandMode.Level;
	}

	public bool LevelWanted(LevelKind kind, bool dragging = false)
	{
		IslandMode underPanel = UnderPanel;
		if (kind == LevelKind.Volume && ShowDevices && underPanel == IslandMode.Player)
		{
			return false;
		}
		if (!dragging && !NotesEditing)
		{
			if (underPanel == IslandMode.Big)
			{
				return BigTab != BigTab.Need;
			}
			return true;
		}
		return false;
	}

	private IslandMode Underneath(bool open, bool hovered, bool fileDrag)
	{
		if (TrialNotice != TrialNoticeKind.None && !TimerNotice.HasValue && Lock == LockIndicator.None && !ScreenLocked)
		{
			return IslandMode.Notice;
		}
		if (Lock == LockIndicator.None && !ScreenLocked && (fileDrag || (LeyPeek && open) || (BigStyle && open && !ForceHeadphones && !CompactPreview)))
		{
			return IslandMode.Big;
		}
		if (open && Lock == LockIndicator.None)
		{
			switch (Page)
			{
			case IslandPage.Weather:
				if (Weather != null)
				{
					return IslandMode.WeatherOpen;
				}
				break;
			case IslandPage.Timer:
				return IslandMode.TimerOpen;
			case IslandPage.Notes:
				if (!ScreenLocked)
				{
					return IslandMode.NotesOpen;
				}
				break;
			}
			if (HeadphonesFirst)
			{
				return IslandMode.HeadphonesOpen;
			}
			if (HasMusic)
			{
				return IslandMode.Player;
			}
			if (WeatherFirst)
			{
				return IslandMode.WeatherOpen;
			}
		}
		if (Hud != null && !LevelPanel.Shows(Hud.Kind))
		{
			return IslandMode.Hud;
		}
		if (Headphones != null)
		{
			return IslandMode.Device;
		}
		if (Lock != LockIndicator.None)
		{
			return IslandMode.Lock;
		}
		if (HeadphonesFirst)
		{
			if (!hovered)
			{
				return IslandMode.Headphones;
			}
			return IslandMode.HeadphonesPeek;
		}
		if (TimerNotice.HasValue)
		{
			return IslandMode.Caption;
		}
		if (WeatherFirst)
		{
			if (!hovered)
			{
				return IslandMode.Weather;
			}
			return IslandMode.WeatherPeek;
		}
		if (!hovered)
		{
			return IslandMode.Closed;
		}
		return IslandMode.Peek;
	}

	public IslandPage? PageAfter(int steps)
	{
		IReadOnlyList<IslandPage> pages = Pages;
		int num = pages.ToList().IndexOf(Page);
		if (num < 0)
		{
			num = 0;
		}
		int num2 = num + Math.Sign(steps);
		if (num2 < 0 || num2 >= pages.Count || steps == 0)
		{
			return null;
		}
		return pages[num2];
	}
}
