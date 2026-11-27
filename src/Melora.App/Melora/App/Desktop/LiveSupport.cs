using System;
using System.Collections.Generic;
using Melora.Diagnostics;
using Melora.Glow;
using Melora.Live;
using Melora.Platform.Desktop;
using Melora.Rendering;
using Windows.System;

namespace Melora.App.Desktop;

internal sealed class LiveSupport : IDisposable
{
	private readonly ScreenState screen = new ScreenState();

	private readonly Func<LiveLevels> levels;

	private readonly HashSet<object> seers = new HashSet<object>();

	private readonly DispatcherQueueTimer stopLater;

	private bool wanting;

	private (Artwork? Art, LivePalette Palette) last = (Art: null, Palette: LivePalette.Plain);

	private readonly LiveFailures failures = new LiveFailures();

	private bool unsupported;

	private string? trouble;

	public bool ScreenSeen
	{
		get
		{
			if (screen.DisplayOn)
			{
				return !screen.Locked;
			}
			return false;
		}
	}

	public bool LowPower => screen.LowPower;

	public Func<LiveLevels> Levels => levels;

	public string? Trouble => trouble;

	public bool CanMake
	{
		get
		{
			if (!failures.Blown)
			{
				return !unsupported;
			}
			return false;
		}
	}

	public event Action? Changed;

	public event Action? TroubleChanged;

	public LiveSupport(DispatcherQueue queue, Func<LiveLevels> levels)
	{
		this.levels = levels;
		stopLater = queue.CreateTimer();
		stopLater.IsRepeating = false;
		stopLater.Interval = TimeSpan.FromSeconds(3L);
		stopLater.Tick += delegate
		{
			stopLater.Stop();
			Guard.Run("live wallpaper: listening", delegate
			{
				Want(seers.Count > 0);
			});
		};
		screen.Changed += delegate
		{
			this.Changed?.Invoke();
		};
	}

	public void Made(bool software)
	{
		if (CanMake)
		{
			SetTrouble(software ? "software" : null);
		}
	}

	public void Unsupported()
	{
		unsupported = true;
		SetTrouble("unsupported");
	}

	public bool Failed()
	{
		if (failures.Blown)
		{
			return false;
		}
		if (failures.Failed(Environment.TickCount64))
		{
			return true;
		}
		Log.Warn($"live wallpaper: the graphics device failed {failures.Count} times within an hour; no live wallpaper until Melora restarts");
		SetTrouble("failing");
		return false;
	}

	private void SetTrouble(string? now)
	{
		if (!(now == trouble))
		{
			trouble = now;
			Guard.Run("live wallpaper: trouble", delegate
			{
				this.TroubleChanged?.Invoke();
			});
		}
	}

	public void Seen(object who, bool seen)
	{
		if (seen ? seers.Add(who) : seers.Remove(who))
		{
			if (seers.Count > 0)
			{
				stopLater.Stop();
				Want(on: true);
			}
			else if (wanting)
			{
				stopLater.Stop();
				stopLater.Start();
			}
		}
	}

	private void Want(bool on)
	{
		if (on != wanting)
		{
			wanting = on;
			BeatSignal.Want("live wallpaper", on);
		}
	}

	public LivePalette PaletteOf(Artwork? art)
	{
		if (art == last.Art)
		{
			return last.Palette;
		}
		LivePalette livePalette = art?.LivePalette ?? LivePalette.Plain;
		last = (Art: art, Palette: livePalette);
		return livePalette;
	}

	public void Dispose()
	{
		stopLater.Stop();
		Want(on: false);
		screen.Dispose();
	}
}
