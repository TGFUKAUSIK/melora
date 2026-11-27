using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Animation;
using Melora.Audio;
using Melora.Diagnostics;
using Melora.Displays;
using Melora.Island;
using Melora.Media;
using Melora.Platform;
using Melora.Platform.Input;
using Melora.Rendering;
using Windows.System;

namespace Melora.App;

internal sealed class Islands : IDisposable
{
	private readonly Graphics graphics;

	private readonly Fonts fonts;

	private readonly IslandState state;

	private readonly DispatcherQueue queue;

	private readonly List<IslandWindow> windows = new List<IslandWindow>();

	private IslandWindow lead;

	private string choice = "primary";

	private readonly GlassLensSwitch lens;

	private IslandShapeChoice shape;

	private bool hideInFullScreen = true;

	private Func<double, double> positionAt = (double _) => 0.0;

	private Action? onPlayPause;

	private Action? onNext;

	private Action? onPrevious;

	private Action? onCoverChanged;

	private Action? onCaptionClicked;

	private Action? visibilityChanged;

	private Action<double>? onSeek;

	private Action<double>? onSetVolume;

	private Action<string>? onPickOutput;

	private Action<string>? seen;

	private Action<string>? onCommand;

	private Action<string, double>? onSetAppVolume;

	private Action<Native.POINT>? onCoverDropped;

	private int monitorCount;

	private PointerMonitorWatch? pointerWatch;

	private DispatcherQueueTimer? dwell;

	private string? dwellOn;

	private bool followLater;

	private bool sheetUp;

	private (bool Glass, double Tint) look;

	private Track? track;

	private Artwork? appIcon;

	private Artwork? artwork;

	private bool shown;

	public IslandShapeChoice Shape
	{
		get
		{
			return shape;
		}
		set
		{
			shape = value;
			foreach (IslandWindow window in windows)
			{
				window.Shape = value;
			}
		}
	}

	public bool HideInFullScreen
	{
		get
		{
			return hideInFullScreen;
		}
		set
		{
			hideInFullScreen = value;
			foreach (IslandWindow window in windows)
			{
				window.HideInFullScreen = value;
			}
		}
	}

	public Func<double, double> PositionAt
	{
		get
		{
			return positionAt;
		}
		set
		{
			positionAt = value;
			foreach (IslandWindow window in windows)
			{
				window.PositionAt = value;
			}
		}
	}

	public string MonitorChoice
	{
		get
		{
			return choice;
		}
		set
		{
			choice = (string.IsNullOrEmpty(value) ? "primary" : value);
		}
	}

	public Action? OnPlayPause
	{
		get
		{
			return onPlayPause;
		}
		set
		{
			onPlayPause = value;
			Rewire();
		}
	}

	public Action? OnNext
	{
		get
		{
			return onNext;
		}
		set
		{
			onNext = value;
			Rewire();
		}
	}

	public Action? OnPrevious
	{
		get
		{
			return onPrevious;
		}
		set
		{
			onPrevious = value;
			Rewire();
		}
	}

	public Action? OnCoverChanged
	{
		get
		{
			return onCoverChanged;
		}
		set
		{
			onCoverChanged = value;
			Rewire();
		}
	}

	public Action? OnCaptionClicked
	{
		get
		{
			return onCaptionClicked;
		}
		set
		{
			onCaptionClicked = value;
			Rewire();
		}
	}

	public Action? VisibilityChanged
	{
		get
		{
			return visibilityChanged;
		}
		set
		{
			visibilityChanged = value;
			Rewire();
		}
	}

	public Action<double>? OnSeek
	{
		get
		{
			return onSeek;
		}
		set
		{
			onSeek = value;
			Rewire();
		}
	}

	public Action<double>? OnSetVolume
	{
		get
		{
			return onSetVolume;
		}
		set
		{
			onSetVolume = value;
			Rewire();
		}
	}

	public Action<string>? OnPickOutput
	{
		get
		{
			return onPickOutput;
		}
		set
		{
			onPickOutput = value;
			Rewire();
		}
	}

	public Action<string>? Seen
	{
		get
		{
			return seen;
		}
		set
		{
			seen = value;
			Rewire();
		}
	}

	public Action<string>? OnCommand
	{
		get
		{
			return onCommand;
		}
		set
		{
			onCommand = value;
			Rewire();
		}
	}

	public Action<string, double>? OnSetAppVolume
	{
		get
		{
			return onSetAppVolume;
		}
		set
		{
			onSetAppVolume = value;
			Rewire();
		}
	}

	public Action<Native.POINT>? OnCoverDropped
	{
		get
		{
			return onCoverDropped;
		}
		set
		{
			onCoverDropped = value;
			Rewire();
		}
	}

	public nint Handle => lead.Handle;

	public IReadOnlyList<nint> Handles => windows.Select((IslandWindow w) => w.Handle).ToList();

	public IReadOnlyList<string> Monitors => (from w in windows
		select w.Device into d
		where d.Length > 0
		select d).ToList();

	public bool SheetUp
	{
		get
		{
			return sheetUp;
		}
		set
		{
			if (sheetUp != value)
			{
				sheetUp = value;
				if (!value)
				{
					UseMayHaveEnded();
				}
			}
		}
	}

	private FollowUse Use => new FollowUse(state.Open, state.Hovered, windows.Exists((IslandWindow w) => w.Holding), state.NotesEditing, sheetUp);

	public bool Dragging => windows.Exists((IslandWindow w) => w.Dragging);

	public bool HiddenByFullScreen => lead.HiddenByFullScreen;

	public event Action? MonitorsChanged;

	public Islands(Graphics graphics, Fonts fonts, IslandState state)
	{
		this.graphics = graphics;
		this.fonts = fonts;
		this.state = state;
		queue = DispatcherQueue.GetForCurrentThread();
		lens = new GlassLensSwitch(queue);
		lens.Changed += delegate
		{
			SetLook(look.Glass, look.Tint);
		};
		lead = Make(follower: false);
	}

	private void Rewire()
	{
		foreach (IslandWindow window in windows)
		{
			Wire(window);
		}
	}

	private void Wire(IslandWindow w)
	{
		w.Shape = shape;
		w.HideInFullScreen = hideInFullScreen;
		w.PositionAt = positionAt;
		w.OnPlayPause = onPlayPause;
		w.OnNext = onNext;
		w.OnPrevious = onPrevious;
		w.OnCoverChanged = onCoverChanged;
		w.OnCaptionClicked = onCaptionClicked;
		w.VisibilityChanged = visibilityChanged;
		w.OnSeek = onSeek;
		w.OnSetVolume = onSetVolume;
		w.OnPickOutput = onPickOutput;
		w.Seen = seen;
		w.OnCommand = onCommand;
		w.OnSetAppVolume = onSetAppVolume;
		w.OnCoverDropped = onCoverDropped;
		w.PointerCame = TakeLead;
		w.Applied = Follow;
		w.Placed = WasPlaced;
		w.DragEnded = UseMayHaveEnded;
	}

	private IslandWindow Make(bool follower)
	{
		IslandWindow islandWindow = new IslandWindow(graphics, fonts, state)
		{
			Lens = lens
		};
		if (follower)
		{
			islandWindow.Follow();
		}
		Wire(islandWindow);
		windows.Add(islandWindow);
		return islandWindow;
	}

	public nint HandleOn(string device)
	{
		return windows.FirstOrDefault((IslandWindow w) => Same(w.Device, device))?.Handle ?? 0;
	}

	public Func<IslandBody?>? BodyOn(string device)
	{
		IslandWindow w = windows.FirstOrDefault((IslandWindow islandWindow) => Same(islandWindow.Device, device));
		if (w == null)
		{
			return null;
		}
		return () => w.BodyNow;
	}

	public void Place()
	{
		List<string> first = Monitors.ToList();
		monitorCount = Melora.Platform.Monitors.All().Count;
		if (choice != "all")
		{
			foreach (IslandWindow item in windows.Where((IslandWindow w) => w != lead).ToList())
			{
				Drop(item);
			}
			lead.StepUp();
			lead.MonitorChoice = choice;
			lead.Place();
		}
		else
		{
			List<string> list = (from m in Melora.Platform.Monitors.Resolve("all")
				select m.Device).ToList();
			Dictionary<string, IslandWindow> placed = new Dictionary<string, IslandWindow>(StringComparer.OrdinalIgnoreCase);
			foreach (IslandWindow item2 in windows.OrderBy((IslandWindow w) => (w != lead) ? 1 : 0))
			{
				if (item2.Device.Length > 0 && list.Contains<string>(item2.Device, StringComparer.OrdinalIgnoreCase) && !placed.ContainsKey(item2.Device))
				{
					placed[item2.Device] = item2;
				}
			}
			List<IslandWindow> list2 = windows.Where((IslandWindow w) => !placed.ContainsValue(w)).ToList();
			foreach (string item3 in list)
			{
				if (!placed.ContainsKey(item3))
				{
					IslandWindow value;
					if (list2.Count > 0)
					{
						value = list2[0];
						list2.RemoveAt(0);
					}
					else
					{
						value = Fresh();
					}
					placed[item3] = value;
				}
			}
			foreach (KeyValuePair<string, IslandWindow> item4 in placed)
			{
				item4.Deconstruct(out var key, out var value2);
				string monitorChoice = key;
				IslandWindow islandWindow = value2;
				islandWindow.MonitorChoice = monitorChoice;
				islandWindow.Place();
				islandWindow.SetVisible(shown);
			}
			if (!placed.ContainsValue(lead) && list.Count > 0)
			{
				Lead(placed[list[0]]);
			}
			foreach (IslandWindow item5 in list2)
			{
				Drop(item5);
			}
		}
		if (!first.SequenceEqual<string>(Monitors, StringComparer.OrdinalIgnoreCase))
		{
			this.MonitorsChanged?.Invoke();
		}
	}

	private IslandWindow Fresh()
	{
		IslandWindow islandWindow = Make(follower: true);
		islandWindow.SetLook(look.Glass, look.Tint);
		islandWindow.SetTrack(track);
		islandWindow.SetAppIcon(appIcon);
		islandWindow.SetArtwork(artwork);
		return islandWindow;
	}

	private static bool Same(string a, string b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	private void Drop(IslandWindow w)
	{
		if (w != lead)
		{
			windows.Remove(w);
			Log.Info("island let go: " + ((w.Device.Length > 0) ? w.Device : "unplaced"));
			w.Dispose();
		}
	}

	private void Lead(IslandWindow w)
	{
		if (w != lead && windows.Contains(lead))
		{
			lead.StepDown();
		}
		lead = w;
		w.StepUp();
	}

	private void TakeLead(IslandWindow w)
	{
		if (w != lead && w.Follower && !state.NotesEditing)
		{
			Lead(w);
		}
	}

	private void Follow(Spring spring)
	{
		foreach (IslandWindow window in windows)
		{
			if (window.Follower)
			{
				window.Apply(spring);
			}
		}
		UseMayHaveEnded();
	}

	private void UpdateWatch()
	{
		bool flag = FollowPointer.Watch(choice, monitorCount, shown) && lead.PlacedOn != null;
		if (flag && pointerWatch == null)
		{
			pointerWatch = new PointerMonitorWatch(delegate
			{
				queue.TryEnqueue(delegate
				{
					Guard.Run("island: the pointer left the watched monitor", PointerMoved);
				});
			});
		}
		if (pointerWatch != null)
		{
			pointerWatch.On = flag;
		}
		dwell?.Stop();
		dwellOn = null;
		if (!flag)
		{
			followLater = false;
		}
		else if (followLater)
		{
			pointerWatch.Disarm();
		}
		else
		{
			pointerWatch.Arm(lead.PlacedOn.Bounds);
		}
	}

	private void WasPlaced(IslandWindow w)
	{
		if (w == lead)
		{
			UpdateWatch();
		}
	}

	private void UseMayHaveEnded()
	{
		if (followLater && !Use.InUse)
		{
			PointerMoved();
		}
	}

	private void PointerMoved()
	{
		followLater = false;
		PointerMonitorWatch pointerMonitorWatch = pointerWatch;
		if (pointerMonitorWatch == null || !pointerMonitorWatch.On)
		{
			return;
		}
		MonitorInfo placedOn = lead.PlacedOn;
		if ((object)placedOn != null)
		{
			var (text, bounds) = Melora.Platform.Monitors.PlaceUnderCursor();
			if (text.Length == 0 || Same(text, placedOn.Device))
			{
				dwell?.Stop();
				dwellOn = null;
				pointerWatch.Arm(placedOn.Bounds);
			}
			else
			{
				StartDwell(text, bounds);
			}
		}
	}

	private void StartDwell(string device, Native.RECT bounds)
	{
		if (dwell == null)
		{
			dwell = queue.CreateTimer();
			dwell.IsRepeating = false;
			dwell.Interval = FollowPointer.Dwell;
			dwell.Tick += delegate
			{
				dwell.Stop();
				Guard.Run("island: following the pointer", Dwelt);
			};
		}
		dwellOn = device;
		pointerWatch?.Arm(bounds);
		dwell.Stop();
		dwell.Start();
	}

	private void Dwelt()
	{
		(string Device, Native.RECT Bounds) tuple = Melora.Platform.Monitors.PlaceUnderCursor();
		string item = tuple.Device;
		Native.RECT item2 = tuple.Bounds;
		FollowStep followStep = FollowPointer.Decide(choice, monitorCount, shown, lead.Device, dwellOn, item, Use);
		dwellOn = null;
		switch (followStep)
		{
		case FollowStep.Again:
			StartDwell(item, item2);
			return;
		case FollowStep.Wait:
			followLater = true;
			pointerWatch?.Disarm();
			return;
		case FollowStep.Stay:
		{
			MonitorInfo placedOn = lead.PlacedOn;
			if ((object)placedOn != null)
			{
				pointerWatch?.Arm(placedOn.Bounds);
			}
			return;
		}
		}
		Log.Info("island follows the pointer to " + item);
		List<string> first = Monitors.ToList();
		lead.Move(fadeIn: true);
		if (!first.SequenceEqual<string>(Monitors, StringComparer.OrdinalIgnoreCase))
		{
			this.MonitorsChanged?.Invoke();
		}
	}

	public void SetLook(bool glass, double tint)
	{
		look = (Glass: glass, Tint: tint);
		foreach (IslandWindow window in windows)
		{
			window.SetLook(glass, tint);
		}
	}

	public void SetTrack(Track? t)
	{
		track = t;
		foreach (IslandWindow window in windows)
		{
			window.SetTrack(t);
		}
	}

	public void SetAppIcon(Artwork? icon)
	{
		appIcon = icon;
		foreach (IslandWindow window in windows)
		{
			window.SetAppIcon(icon);
		}
	}

	public void SetArtwork(Artwork? art)
	{
		artwork = art;
		foreach (IslandWindow window in windows)
		{
			window.SetArtwork(art);
		}
	}

	public void SetVisible(bool show, TimeSpan? duration = null)
	{
		if (show && !lead.Visible && FollowPointer.Watch(choice, monitorCount, shown: true))
		{
			string item = Melora.Platform.Monitors.PlaceUnderCursor().Device;
			if (item != null && item.Length > 0 && !Same(item, lead.Device))
			{
				Log.Info("island follows the pointer to " + item + " (as it shows)");
				List<string> first = Monitors.ToList();
				lead.Move(fadeIn: false);
				if (!first.SequenceEqual<string>(Monitors, StringComparer.OrdinalIgnoreCase))
				{
					this.MonitorsChanged?.Invoke();
				}
			}
		}
		bool flag = show != shown;
		shown = show;
		foreach (IslandWindow window in windows)
		{
			window.SetVisible(show, duration);
		}
		if (flag)
		{
			UpdateWatch();
		}
	}

	public void BringToFront()
	{
		foreach (IslandWindow window in windows)
		{
			window.BringToFront();
		}
	}

	public void Apply(Spring spring)
	{
		lead.Apply(spring);
	}

	public void Update(bool open = false)
	{
		lead.Update(open);
	}

	public void Redraw()
	{
		foreach (IslandWindow window in windows)
		{
			window.Redraw();
		}
	}

	public void RedrawLayer()
	{
		foreach (IslandWindow window in windows)
		{
			window.RedrawLayer();
		}
	}

	public void Rescaled()
	{
		foreach (IslandWindow window in windows)
		{
			window.Rescaled();
		}
	}

	public void Refresh()
	{
		foreach (IslandWindow window in windows)
		{
			window.Refresh();
		}
	}

	public void UpdateHud()
	{
		foreach (IslandWindow window in windows)
		{
			window.UpdateHud();
		}
	}

	public void UpdateTimerTick()
	{
		foreach (IslandWindow window in windows)
		{
			window.UpdateTimerTick();
		}
	}

	public void LeyChanged()
	{
		foreach (IslandWindow window in windows)
		{
			window.LeyChanged();
		}
	}

	public void TasksGone(IReadOnlyCollection<string> ids)
	{
		foreach (IslandWindow window in windows)
		{
			window.TasksGone(ids);
		}
	}

	public void MirrorOff(string why)
	{
		foreach (IslandWindow window in windows)
		{
			window.MirrorOff(why);
		}
	}

	public void SetAudio(IReadOnlyList<OutputDevice> outputs, string? current, double volume, IReadOnlyList<AppAudio> apps)
	{
		lead.SetAudio(outputs, current, volume, apps);
	}

	public void HoldOpen(TimeSpan seconds)
	{
		lead.HoldOpen(seconds);
	}

	public void OpenForTour()
	{
		lead.OpenForTour();
	}

	public void CloseForTour()
	{
		lead.CloseForTour();
	}

	public void HoldOpenOn(IslandPage page, TimeSpan seconds)
	{
		lead.HoldOpenOn(page, seconds);
	}

	public int[] SheetAnchor()
	{
		return lead.SheetAnchor();
	}

	public void Dispose()
	{
		dwell?.Stop();
		pointerWatch?.Dispose();
		pointerWatch = null;
		foreach (IslandWindow window in windows)
		{
			window.Dispose();
		}
		windows.Clear();
	}
}
