using System;
using System.Numerics;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Lock;
using Melora.Media;
using Melora.Platform;
using Melora.Platform.Desktop;
using Melora.Rendering;
using Melora.Settings;
using Windows.System;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.App.Desktop;

internal sealed class DesktopPlayerController : IDisposable
{
	private readonly Graphics g;

	private readonly DispatcherQueue queue;

	private readonly HackFuse fuse;

	private readonly LockPainter paint;

	private PlayerView view;

	private readonly DesktopCovered covered;

	private readonly DispatcherQueueTimer tick;

	private readonly DispatcherQueueTimer hideDone;

	private readonly DispatcherQueueTimer reattach;

	private PlayerWindow? window;

	private DesktopWindowTarget? target;

	private DesktopLayer layer;

	private bool onLayer;

	private bool shown;

	private bool underLock;

	private bool seen = true;

	private Artwork? art;

	private MonitorInfo? monitor;

	private Native.RECT placed;

	private (MeloraSettings Settings, Track? Track, Func<DateTimeOffset, double> PositionAt, bool Music, bool Allowed, ClockBlock? Clock, bool SceneShows)? last;

	private int explorerTries;

	private const int ExplorerTries = 3;

	public string MonitorChoice { get; set; } = "primary";

	public PlayerCommands? Commands { get; set; }

	public string Device => Monitors.Pick(MonitorChoice).Device;

	public DesktopPlayerController(Graphics graphics, Fonts fonts, DispatcherQueue queue, HackFuse fuse)
	{
		g = graphics;
		this.queue = queue;
		this.fuse = fuse;
		paint = new LockPainter(graphics, fonts);
		view = MakeView();
		covered = new DesktopCovered(queue)
		{
			Changed = delegate
			{
				Safely("covered", Refresh);
			}
		};
		tick = Timer(TimeSpan.FromSeconds(1L), delegate
		{
			view.Tick();
			Arm();
		});
		hideDone = Timer(DesktopLayout.FadeOut, Park);
		reattach = Timer(TimeSpan.FromSeconds(2L), delegate
		{
			Leave();
			if (shown)
			{
				shown = false;
				Refresh();
			}
		});
	}

	private PlayerView MakeView()
	{
		return new PlayerView(paint)
		{
			Position = () => last?.PositionAt(DateTimeOffset.Now) ?? 0.0
		};
	}

	private DispatcherQueueTimer Timer(TimeSpan interval, Action action)
	{
		DispatcherQueueTimer t = queue.CreateTimer();
		t.Interval = interval;
		t.IsRepeating = false;
		t.Tick += delegate
		{
			t.Stop();
			Safely("timer", action);
		};
		return t;
	}

	private static void Safely(string what, Action action)
	{
		Guard.Run("desktop player: " + what, action);
	}

	public void Update(MeloraSettings s, Track? track, Func<DateTimeOffset, double> positionAt, bool music, bool allowed, ClockBlock? clock, bool sceneShows)
	{
		Safely("update", delegate
		{
			last = (s, track, positionAt, music, allowed, clock, sceneShows);
			Refresh();
		});
	}

	public void SetArtwork(Artwork? cover)
	{
		Safely("artwork", delegate
		{
			art = cover;
			if (shown)
			{
				view.SetArtwork(cover);
			}
		});
	}

	public void ScreenSeen(bool now)
	{
		Safely("the screen", delegate
		{
			if (now != seen)
			{
				seen = now;
				if (seen && shown)
				{
					view.Tick();
				}
				Arm();
			}
		});
	}

	public void UnderLock(bool up)
	{
		Safely("under Melora lock", delegate
		{
			if (up != underLock)
			{
				underLock = up;
				Refresh();
			}
		});
	}

	public void DisplayChanged()
	{
		Safely("display change", delegate
		{
			placed = default(Native.RECT);
			Refresh();
		});
	}

	public bool ExplorerRestarted()
	{
		bool moves = false;
		Safely("explorer restarted", delegate
		{
			if (window != null && onLayer)
			{
				if (DesktopLayerHost.Orphaned(window.Handle, layer))
				{
					Log.Info($"desktop player: explorer restarted and the window stayed on its old desktop ({layer}) — back on the new one in a moment");
					moves = true;
					PlayerWindow? playerWindow = window;
					WindowLost();
					explorerTries = 3;
					playerWindow.Abandon();
				}
				else if (layer == DesktopLayer.Bottom && !fuse.Blown && !reattach.IsRunning)
				{
					Log.Info("desktop player: explorer is back — the desktop layer tried again in a moment");
					moves = true;
					explorerTries = 1;
					reattach.Start();
				}
			}
		});
		return moves;
	}

	private void AfterExplorer()
	{
		if (explorerTries > 0)
		{
			if (layer == DesktopLayer.Bottom && !fuse.Blown)
			{
				explorerTries--;
				Log.Info("desktop player: explorer's new desktop isn't ready yet — at the bottom for now, tried again in a moment");
				reattach.Start();
			}
			else
			{
				explorerTries = 0;
			}
		}
	}

	private void Refresh()
	{
		(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, ClockBlock?, bool)? tuple = last;
		if (tuple.HasValue)
		{
			(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, ClockBlock?, bool) valueOrDefault = tuple.GetValueOrDefault();
			bool flag = DesktopPlayerRules.Shows(valueOrDefault.Item1.DesktopPlayer, valueOrDefault.Item5, valueOrDefault.Item4, valueOrDefault.Item2 != null, underLock, covered: false, valueOrDefault.Item7);
			bool wantsCard = flag && Looks.DesktopPlayerOpacity(valueOrDefault.Item1) > 0.001;
			MonitorInfo monitorInfo = (wantsCard ? Monitors.Pick(MonitorChoice) : null);
			covered.Watch(monitorInfo?.Handle ?? 0);
			if (wantsCard && !covered.Covered)
			{
				view.SetTrack(valueOrDefault.Item2);
				view.SetArtwork(art);
				Show(monitorInfo, valueOrDefault);
			}
			else
			{
				Hide(!wantsCard);
			}
			Arm();
		}
	}

	private void Show(MonitorInfo m, (MeloraSettings Settings, Track? Track, Func<DateTimeOffset, double> PositionAt, bool Music, bool Allowed, ClockBlock? Clock, bool SceneShows) l)
	{
		monitor = m;
		double width = (double)m.Bounds.Width / m.Scale;
		double height = (double)m.Bounds.Height / m.Scale;
		SceneRect work = new SceneRect((double)(m.Work.Left - m.Bounds.Left) / m.Scale, (double)(m.Work.Top - m.Bounds.Top) / m.Scale, (double)m.Work.Width / m.Scale, (double)m.Work.Height / m.Scale);
		var (num, num2, unit) = DesktopPlayerLayout.Place(width, height, work, DesktopPlaces.PlayerUnderClock(l.Settings), DesktopPlaces.Player(l.Settings), l.Clock, Looks.DesktopPlayerSize(l.Settings));
		view.Layout(unit, (float)m.Scale, Looks.DesktopPlayerOpacity(l.Settings));
		Vector2 size = view.Size;
		float inset = view.Inset;
		Native.RECT rECT = new Native.RECT
		{
			Left = m.Bounds.Left + (int)Math.Round((num - (double)inset) * m.Scale),
			Top = m.Bounds.Top + (int)Math.Round((num2 - (double)inset) * m.Scale)
		};
		rECT.Right = rECT.Left + (int)Math.Ceiling((double)size.X * m.Scale);
		rECT.Bottom = rECT.Top + (int)Math.Ceiling((double)size.Y * m.Scale);
		hideDone.Stop();
		if (window == null)
		{
			PlayerWindow made = new PlayerWindow();
			try
			{
				target = CompositionHost.Attach(g.Compositor, made.Handle, view.Root);
			}
			catch
			{
				made.Dispose();
				throw;
			}
			made.Lost = delegate
			{
				queue.TryEnqueue(delegate
				{
					Safely("window lost", delegate
					{
						if (window == made)
						{
							WindowLost();
						}
					});
				});
			};
			made.Down = (int x, int y) => Down(x, y);
			made.Moved = delegate(int x, int y)
			{
				Safely("move", delegate
				{
					Moved(x);
				});
			};
			made.Up = delegate(int? x, int? y)
			{
				Safely("up", delegate
				{
					Up(x);
				});
			};
			window = made;
		}
		if (!onLayer)
		{
			view.Root.Opacity = 0f;
			layer = DesktopLayerHost.Attach(window.Handle, rECT, fuse, above: true);
			onLayer = true;
			placed = rECT;
			Log.Info($"desktop player: shown on {m.Device} ({layer})");
			AfterExplorer();
		}
		else if (!placed.Equals(rECT))
		{
			DesktopLayerHost.Move(window.Handle, layer, rECT, above: true);
			placed = rECT;
		}
		if (!shown)
		{
			shown = true;
			DesktopLayerHost.KeepAbove(window.Handle, layer);
			Fade(1.0, DesktopLayout.FadeIn);
		}
	}

	private void Hide(bool park)
	{
		if (shown)
		{
			shown = false;
			view.Unpress();
			Fade(0.0, DesktopLayout.FadeOut);
		}
		if (!park)
		{
			hideDone.Stop();
		}
		else if (onLayer && !hideDone.IsRunning)
		{
			hideDone.Start();
		}
	}

	private void Park()
	{
		if (!shown && window != null && onLayer)
		{
			Leave();
			explorerTries = 0;
		}
	}

	private void Leave()
	{
		if (window != null && onLayer)
		{
			DesktopLayerHost.Detach(window.Handle, layer);
		}
		onLayer = false;
		placed = default(Native.RECT);
	}

	private void Fade(double to, TimeSpan duration)
	{
		Compositor compositor = g.Compositor;
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = compositor.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, (float)to, compositor.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f)));
		scalarKeyFrameAnimation.Duration = duration;
		view.Root.StartAnimation("Opacity", scalarKeyFrameAnimation);
		view.Root.Opacity = (float)to;
	}

	private void Arm()
	{
		tick.Stop();
		(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, ClockBlock?, bool)? tuple = last;
		if (tuple.HasValue)
		{
			(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, ClockBlock?, bool) valueOrDefault = tuple.GetValueOrDefault();
			if (DesktopPlayerRules.Ticks(shown, valueOrDefault.Item2?.Playing ?? false, seen))
			{
				tick.Interval = DesktopPlayerRules.UntilNextSecond(valueOrDefault.Item3(DateTimeOffset.Now));
				tick.Start();
			}
		}
	}

	private void WindowLost()
	{
		tick.Stop();
		PlayerView playerView = view;
		view = MakeView();
		try
		{
			playerView.Dispose();
		}
		catch (Exception ex)
		{
			Log.Warn("desktop player: letting the pictures go (" + ex.Message + ")");
		}
		try
		{
			target?.Dispose();
		}
		catch (Exception)
		{
		}
		target = null;
		window = null;
		onLayer = false;
		placed = default(Native.RECT);
		if (shown)
		{
			reattach.Start();
		}
	}

	private double Dip(int px)
	{
		return (double)px / (monitor?.Scale ?? 1.0);
	}

	private bool Down(int x, int y)
	{
		bool hold = false;
		Safely("press", delegate
		{
			if (shown)
			{
				PlayerCommands commands = Commands;
				if ((object)commands != null)
				{
					var (cardHit, num) = view.HitTest(Dip(x), Dip(y));
					view.Press(cardHit);
					bool flag = (((uint)(cardHit - 1) <= 2u || cardHit == CardHit.Scrub) ? true : false);
					hold = flag;
					switch (cardHit)
					{
					case CardHit.PlayPause:
						commands.PlayPause();
						break;
					case CardHit.Next:
						commands.Next();
						break;
					case CardHit.Previous:
						commands.Previous();
						break;
					case CardHit.Shuffle:
						commands.Shuffle();
						break;
					case CardHit.Scrub:
						view.HoldScrub((double)num / 1000.0);
						break;
					case CardHit.Output:
						break;
					}
				}
			}
		});
		return hold;
	}

	private void Moved(int x)
	{
		if (view.ScrubHeld)
		{
			view.HoldScrub(view.ScrubFractionAt(Dip(x)));
		}
	}

	private void Up(int? x)
	{
		view.Unpress();
		if (x.HasValue)
		{
			int valueOrDefault = x.GetValueOrDefault();
			if (view.ScrubHeld)
			{
				view.HoldScrub(view.ScrubFractionAt(Dip(valueOrDefault)));
			}
		}
		double? num = view.ReleaseScrub();
		if (!num.HasValue)
		{
			return;
		}
		double valueOrDefault2 = num.GetValueOrDefault();
		if (x.HasValue)
		{
			Track track = last?.Track;
			if ((object)track != null)
			{
				Commands?.Seek(valueOrDefault2 * Math.Max(track.Duration, 1.0));
			}
		}
	}

	public void Dispose()
	{
		DispatcherQueueTimer[] array = new DispatcherQueueTimer[3] { tick, hideDone, reattach };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Stop();
		}
		covered.Watch(0);
		covered.Dispose();
		Leave();
		view.Dispose();
		try
		{
			target?.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
		window?.Dispose();
		paint.Dispose();
	}
}
