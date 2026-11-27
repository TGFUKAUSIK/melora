using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Melora.Animation;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Platform;
using Melora.Platform.Desktop;
using Melora.Rendering;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using Windows.System;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.App.Desktop;

internal sealed class DesktopClockController : IDisposable
{
	private sealed class Live
	{
		public required SpriteVisual Visual;

		public required string Key;

		public Vector2 At;
	}

	private readonly Graphics g;

	private readonly Compositor c;

	private readonly DispatcherQueue queue;

	private readonly HackFuse fuse;

	private readonly LockPainter paint;

	private readonly ClockState state = new ClockState();

	private readonly DispatcherQueueTimer next;

	private readonly DispatcherQueueTimer hideDone;

	private readonly DispatcherQueueTimer reattach;

	private SceneWindow? window;

	private DesktopWindowTarget? target;

	private ContainerVisual? root;

	private DesktopLayer layer;

	private MonitorInfo? monitor;

	private bool shown;

	private bool underLock;

	private bool ownOnLayer;

	private DesktopSceneController? wantScene;

	private DesktopSceneController? inScene;

	private bool fresh;

	private ClockPlace place = ClockPlace.Default;

	private ClockFrame? frame;

	private readonly Dictionary<string, Live> visuals = new Dictionary<string, Live>();

	private int explorerTries;

	private const int ExplorerTries = 3;

	private readonly ContainerVisual? host;

	private readonly MonitorInfo? hostMonitor;

	private readonly Func<DateTime> now = () => DateTime.Now;

	private int wallpaperAsk;

	public string MonitorChoice { get; set; } = "primary";

	public Func<nint>? SceneWindow { get; set; }

	public double SceneTop
	{
		get
		{
			if (!shown || !(monitor != null) || !(frame != null))
			{
				return 0.0;
			}
			return frame.SceneTop(state.Width, state.Height);
		}
	}

	public double SceneBottom
	{
		get
		{
			if (!shown || !(monitor != null) || !(frame != null))
			{
				return 0.0;
			}
			return frame.SceneBottom(state.Width, state.Height);
		}
	}

	public ClockBlock? Block
	{
		get
		{
			if (shown && monitor != null)
			{
				ClockFrame clockFrame = frame;
				if ((object)clockFrame != null)
				{
					List<ClockPiece> pieces = clockFrame.Pieces;
					if (pieces != null && pieces.Count > 0)
					{
						return new ClockBlock(clockFrame.Left, clockFrame.Top, clockFrame.Right, clockFrame.Bottom, clockFrame.Cap);
					}
				}
			}
			return null;
		}
	}

	public Action? BlockChanged { get; set; }

	public WallpaperSample? Wallpaper => state.Wallpaper;

	public bool HasWindow => window != null;

	public DesktopClockController(Graphics graphics, Fonts fonts, DispatcherQueue queue, HackFuse fuse)
	{
		g = graphics;
		c = graphics.Compositor;
		this.queue = queue;
		this.fuse = fuse;
		paint = new LockPainter(graphics, fonts);
		next = Timer(TimeSpan.FromMinutes(1L), delegate
		{
			OnItsOwn(delegate
			{
				Refresh(null);
			});
			Arm();
		});
		hideDone = Timer(DesktopLayout.FadeOut, Park);
		reattach = Timer(TimeSpan.FromSeconds(2L), delegate
		{
			if (shown)
			{
				OnItsOwn(delegate
				{
					Detach();
					shown = false;
					SetShown(show: true);
				});
			}
		});
	}

	public void DrawIn(DesktopSceneController? scene)
	{
		Safely("draw in", delegate
		{
			if (!(host != null))
			{
				wantScene = scene;
				if (shown && root != null)
				{
					Place();
				}
			}
		});
	}

	private void Place()
	{
		DesktopSceneController desktopSceneController = wantScene;
		if (desktopSceneController != null)
		{
			if (inScene != desktopSceneController || (object)desktopSceneController.Guest != root)
			{
				LeaveOwn();
				LeaveScene();
				desktopSceneController.Guest = root;
				inScene = desktopSceneController;
				Log.Info("desktop clock: drawn over the live wallpaper, in the scene's window");
			}
		}
		else
		{
			if (inScene != null)
			{
				Log.Info("desktop clock: back in a window of its own");
			}
			LeaveScene();
			EnterOwn();
		}
	}

	private void EnterOwn()
	{
		MonitorInfo monitorInfo = monitor;
		if (window == null)
		{
			SceneWindow made = new SceneWindow();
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
			window = made;
			target = CompositionHost.Attach(c, window.Handle, root);
		}
		else if ((object)target.Root != root)
		{
			target.Root = root;
		}
		if (!ownOnLayer)
		{
			layer = DesktopLayerHost.Attach(window.Handle, monitorInfo.Bounds, fuse);
			window.Bottom = layer == DesktopLayer.Bottom;
			ownOnLayer = true;
			AfterExplorer();
		}
		RaiseAbove(SceneWindow?.Invoke() ?? 0);
	}

	public bool ExplorerRestarted()
	{
		bool moves = false;
		Safely("explorer restarted", delegate
		{
			if (!(host != null) && window != null && ownOnLayer)
			{
				if (DesktopLayerHost.Orphaned(window.Handle, layer))
				{
					Log.Info($"desktop clock: explorer restarted and the window stayed on its old desktop ({layer}) — back on the new one in a moment");
					moves = true;
					SceneWindow? sceneWindow = window;
					WindowLost();
					explorerTries = 3;
					sceneWindow.Abandon();
				}
				else if (layer == DesktopLayer.Bottom && !fuse.Blown && !reattach.IsRunning)
				{
					Log.Info("desktop clock: explorer is back — the desktop layer tried again in a moment");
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
				Log.Info("desktop clock: explorer's new desktop isn't ready yet — at the bottom for now, tried again in a moment");
				reattach.Start();
			}
			else
			{
				explorerTries = 0;
			}
		}
	}

	private void LeaveOwn()
	{
		if (window != null && ownOnLayer)
		{
			DesktopLayerHost.Detach(window.Handle, layer);
		}
		ownOnLayer = false;
		if (target != null && target.Root != null)
		{
			target.Root = null;
		}
	}

	private void LeaveScene()
	{
		if (inScene != null)
		{
			if ((object)inScene.Guest == root)
			{
				inScene.Guest = null;
			}
			inScene = null;
		}
	}

	public DesktopClockController(Graphics graphics, Fonts fonts, DispatcherQueue queue, ContainerVisual host, MonitorInfo monitor, Func<DateTime> now)
		: this(graphics, fonts, queue, new HackFuse(1, () => 0, delegate
		{
		}))
	{
		this.host = host;
		hostMonitor = monitor;
		this.now = now;
	}

	private void OnItsOwn(Action change)
	{
		ClockBlock? block = Block;
		change();
		if (Block != block)
		{
			BlockChanged?.Invoke();
		}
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
		Guard.Run("desktop clock: " + what, action);
	}

	public void Update(ClockLook look, Artwork? art, bool allowed, ClockPlace at)
	{
		Safely("update", delegate
		{
			bool num = look.Ink != state.Look.Ink;
			bool flag = shown;
			state.Look = look;
			state.Art = art;
			place = at;
			SetShown(look.On && allowed);
			if (shown && !fresh)
			{
				Refresh(new Spring(0.32, 1.0));
			}
			if (num && flag)
			{
				WantWallpaper();
			}
			Arm();
		});
	}

	private void WantWallpaper()
	{
		if (state.Look.Ink != ClockInk.Wallpaper || !shown || monitor == null || host != null)
		{
			return;
		}
		int mine = ++wallpaperAsk;
		WallpaperSamples.For(monitor.Bounds, DesktopWallpaper.OwnSet).ContinueWith((Task<WallpaperSample?> t) => queue.TryEnqueue(delegate
		{
			Safely("wallpaper colour", delegate
			{
				if (mine == wallpaperAsk)
				{
					WallpaperSample wallpaperSample = (t.IsCompletedSuccessfully ? t.Result : null);
					if ((object)wallpaperSample != state.Wallpaper)
					{
						state.Wallpaper = wallpaperSample;
						if (shown && state.Look.Ink == ClockInk.Wallpaper)
						{
							OnItsOwn(delegate
							{
								Refresh(null);
							});
						}
					}
				}
			});
		}), TaskScheduler.Default);
	}

	public void SetArtwork(Artwork? art)
	{
		Safely("artwork", delegate
		{
			if (art != state.Art)
			{
				state.Art = art;
				if (shown && state.Look.Ink == ClockInk.Cover)
				{
					Refresh(null);
				}
			}
		});
	}

	public void TimeChanged()
	{
		Safely("time changed", delegate
		{
			if (shown)
			{
				OnItsOwn(delegate
				{
					Refresh(null);
				});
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
				if (!up && shown)
				{
					OnItsOwn(delegate
					{
						Refresh(null);
					});
				}
				Arm();
			}
		});
	}

	public void DisplayChanged()
	{
		Safely("display change", delegate
		{
			if (shown && !(root == null))
			{
				Detach();
				shown = false;
				SetShown(show: true);
			}
		});
	}

	public Native.RECT? WallpaperChanged()
	{
		Native.RECT? stepped = null;
		Safely("wallpaper change", delegate
		{
			WantWallpaper();
			if (window != null && ownOnLayer)
			{
				Native.RECT? rECT = monitor?.Bounds;
				next.Stop();
				DesktopLayerHost.Detach(window.Handle, layer);
				ownOnLayer = false;
				SceneWindow sceneWindow = window;
				WindowLost();
				try
				{
					sceneWindow.Dispose();
				}
				catch (Exception ex)
				{
					Log.Warn("desktop clock: letting go of the window (" + ex.Message + ")");
				}
				if (shown && rECT.HasValue)
				{
					Native.RECT valueOrDefault = rECT.GetValueOrDefault();
					stepped = valueOrDefault;
				}
			}
		});
		return stepped;
	}

	public void RaiseAbove(nint scene)
	{
		Safely("z-order", delegate
		{
			if (window != null && scene != 0 && GetParent(window.Handle) == GetParent(scene))
			{
				nint num = GetWindow(scene, 3u);
				if (num != window.Handle)
				{
					Native.SetWindowPos(window.Handle, num, 0, 0, 0, 0, 19u);
				}
			}
		});
	}

	private void SetShown(bool show)
	{
		if (show == shown)
		{
			return;
		}
		shown = show;
		if (show)
		{
			hideDone.Stop();
			try
			{
				Appear();
				return;
			}
			catch (Exception e)
			{
				Log.Error("desktop clock: showing", e);
				shown = false;
				return;
			}
		}
		if (root != null)
		{
			next.Stop();
			Fade(root, 0.0, DesktopLayout.FadeOut);
			hideDone.Start();
		}
	}

	private void Appear()
	{
		MonitorInfo? obj = hostMonitor ?? Monitors.Pick(MonitorChoice);
		MonitorInfo monitorInfo = obj;
		monitor = obj;
		MonitorInfo monitorInfo2 = monitorInfo;
		state.Width = (double)monitorInfo2.Bounds.Width / monitorInfo2.Scale;
		state.Height = (double)monitorInfo2.Bounds.Height / monitorInfo2.Scale;
		state.Work = new SceneRect((double)(monitorInfo2.Work.Left - monitorInfo2.Bounds.Left) / monitorInfo2.Scale, (double)(monitorInfo2.Work.Top - monitorInfo2.Bounds.Top) / monitorInfo2.Scale, (double)monitorInfo2.Work.Width / monitorInfo2.Scale, (double)monitorInfo2.Work.Height / monitorInfo2.Scale);
		if (host != null)
		{
			if (root == null)
			{
				host.Children.InsertAtTop(root = c.CreateContainerVisual());
			}
			root.Size = new Vector2(monitorInfo2.Bounds.Width, monitorInfo2.Bounds.Height);
			Clear();
			fresh = true;
			Refresh(null);
			fresh = false;
			return;
		}
		if ((object)root == null)
		{
			root = c.CreateContainerVisual();
		}
		root.Size = new Vector2(monitorInfo2.Bounds.Width, monitorInfo2.Bounds.Height);
		root.Opacity = 0f;
		Clear();
		fresh = true;
		Refresh(null);
		fresh = false;
		Fade(root, 1.0, DesktopLayout.FadeIn);
		Place();
		WantWallpaper();
		Arm();
	}

	private void Park()
	{
		if (!shown)
		{
			Detach();
			LeaveScene();
			Clear();
			explorerTries = 0;
		}
	}

	private void Detach()
	{
		next.Stop();
		LeaveOwn();
	}

	private void WindowLost()
	{
		bool flag = target != null && root != null && (object)target.Root == root;
		window = null;
		ownOnLayer = false;
		if (flag)
		{
			next.Stop();
			Clear();
		}
		try
		{
			target?.Dispose();
		}
		catch (Exception)
		{
		}
		target = null;
		if (flag)
		{
			root = null;
			reattach.Start();
		}
	}

	private void Clear()
	{
		foreach (Live value in visuals.Values)
		{
			try
			{
				root?.Children.Remove(value.Visual);
			}
			catch (ObjectDisposedException)
			{
			}
			Release(value.Visual);
		}
		visuals.Clear();
	}

	private void Arm()
	{
		next.Stop();
		if (shown && !underLock && !(root == null) && !(host != null))
		{
			next.Interval = ClockTiming.Wait(DateTime.UtcNow, DateTime.Now, state.Look.Time);
			next.Start();
		}
	}

	private float Px(double points)
	{
		return (float)(points * (monitor?.Scale ?? 1.0));
	}

	private void Refresh(Spring? move)
	{
		if (root == null || monitor == null)
		{
			return;
		}
		state.Now = now();
		state.Region = CultureInfo.CurrentCulture;
		state.Place = place;
		frame = ClockPieces.For(state, paint);
		HashSet<string> seen = new HashSet<string>();
		foreach (ClockPiece piece in frame.Pieces)
		{
			seen.Add(piece.Name);
			Vector2 vector = new Vector2(Px(piece.X), Px(piece.Y));
			if (!visuals.TryGetValue(piece.Name, out Live value))
			{
				value = Make(piece);
				root.Children.InsertAtTop(value.Visual);
				visuals[piece.Name] = value;
				value.Visual.Opacity = (fresh ? 1 : 0);
				if (!fresh)
				{
					Fade(value.Visual, 1.0, TimeSpan.FromSeconds(0.35));
				}
			}
			else if (value.Key != piece.Key)
			{
				value = Swap(value, piece);
			}
			if (value.At != vector)
			{
				Move(value.Visual, vector, move);
				value.At = vector;
			}
		}
		foreach (string item in visuals.Keys.Where((string k) => !seen.Contains(k)).ToList())
		{
			Live live = visuals[item];
			visuals.Remove(item);
			Retire(live.Visual, TimeSpan.FromSeconds(0.35));
		}
	}

	private Live Make(ClockPiece piece)
	{
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.Size = new Vector2(Px(piece.Width), Px(piece.Height));
		Vector2 vector = new Vector2(Px(piece.X), Px(piece.Y));
		spriteVisual.Offset = new Vector3(vector, 0f);
		CompositionSurfaceBrush compositionSurfaceBrush = c.CreateSurfaceBrush(Draw(piece.Width, piece.Height, piece.Paint));
		compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
		spriteVisual.Brush = compositionSurfaceBrush;
		return new Live
		{
			Visual = spriteVisual,
			Key = piece.Key,
			At = vector
		};
	}

	private CompositionDrawingSurface Draw(double w, double h, Action<ID2D1DeviceContext> draw)
	{
		double scale = monitor.Scale;
		Vector2 pixels = new Vector2((float)Math.Max(1.0, Math.Ceiling(w * scale)), (float)Math.Max(1.0, Math.Ceiling(h * scale)));
		return g.Surface(pixels, delegate(ID2D1DeviceContext ctx)
		{
			Vector2 position = ctx.Transform.Translation / (float)scale;
			ctx.Dpi = new Size((float)(96.0 * scale), (float)(96.0 * scale));
			ctx.Transform = Matrix3x2.CreateTranslation(position);
			ctx.TextAntialiasMode = TextAntialiasMode.Grayscale;
			try
			{
				draw(ctx);
			}
			finally
			{
				ctx.Dpi = new Size(96f, 96f);
			}
		}, "DesktopClockController");
	}

	private Live Swap(Live old, ClockPiece piece)
	{
		Live live = Make(piece);
		live.At = old.At;
		live.Visual.Offset = new Vector3(old.At, 0f);
		root.Children.InsertAbove(live.Visual, old.Visual);
		visuals[piece.Name] = live;
		TimeSpan timeSpan = TimeSpan.FromSeconds(0.3);
		live.Visual.Opacity = 0f;
		Fade(live.Visual, 1.0, timeSpan);
		Retire(old.Visual, timeSpan);
		return live;
	}

	private void Move(Visual v, Vector2 to, Spring? spring)
	{
		if (spring.HasValue)
		{
			Spring valueOrDefault = spring.GetValueOrDefault();
			Vector2 value = new Vector2(v.Offset.X, v.Offset.Y);
			double num = Math.Min(valueOrDefault.SettleTime(1.0, 0.0), 1.5);
			Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
			LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
			for (int i = 0; i <= 40; i++)
			{
				float amount = (float)(1.0 + valueOrDefault.At(num * (double)i / 40.0, -1.0, 0.0).Offset);
				vector3KeyFrameAnimation.InsertKeyFrame((float)i / 40f, new Vector3(Vector2.Lerp(value, to, amount), 0f), easingFunction);
			}
			vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(num);
			v.StartAnimation("Offset", vector3KeyFrameAnimation);
			v.Offset = new Vector3(to, 0f);
		}
		else
		{
			v.StopAnimation("Offset");
			v.Offset = new Vector3(to, 0f);
		}
	}

	private void Fade(Visual v, double to, TimeSpan duration)
	{
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, (float)to, c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f)));
		scalarKeyFrameAnimation.Duration = duration;
		v.StartAnimation("Opacity", scalarKeyFrameAnimation);
		v.Opacity = (float)to;
	}

	private void Retire(SpriteVisual v, TimeSpan fade)
	{
		if (fade > TimeSpan.Zero)
		{
			Fade(v, 0.0, fade);
		}
		Timer(fade + TimeSpan.FromSeconds(0.05), delegate
		{
			try
			{
				root?.Children.Remove(v);
			}
			catch (ObjectDisposedException)
			{
			}
			Release(v);
		}).Start();
	}

	private static void Release(CompositionObject? o)
	{
		try
		{
			if (!(o is CompositionSurfaceBrush compositionSurfaceBrush))
			{
				if (o is SpriteVisual spriteVisual)
				{
					Release(spriteVisual.Brush);
					spriteVisual.Dispose();
				}
			}
			else
			{
				(compositionSurfaceBrush.Surface as IDisposable)?.Dispose();
				compositionSurfaceBrush.Dispose();
			}
		}
		catch (ObjectDisposedException)
		{
		}
		catch (Exception ex2)
		{
			Log.Warn("desktop clock: letting a picture go: " + ex2.Message);
		}
	}

	public void Dispose()
	{
		DispatcherQueueTimer[] array = new DispatcherQueueTimer[3] { next, hideDone, reattach };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Stop();
		}
		Detach();
		LeaveScene();
		Clear();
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

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint GetParent(nint h);

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint GetWindow(nint h, uint cmd);
}
