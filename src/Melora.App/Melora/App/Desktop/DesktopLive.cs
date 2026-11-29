using System;
using System.Numerics;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Live;
using Melora.Rendering;
using Melora.Rendering.Live;
using Windows.System;
using Windows.UI.Composition;

namespace Melora.App.Desktop;

internal sealed class DesktopLive : IDisposable
{
	private readonly Compositor c;

	private readonly SpriteVisual root;

	private readonly LiveSupport support;

	private readonly DispatcherQueue queue;

	private readonly DispatcherQueueTimer remake;

	private readonly string name;

	private LiveStage? stage;

	private CompositionSurfaceBrush? brush;

	private int pixelWidth = 1;

	private int pixelHeight = 1;

	private bool pictured;

	private bool shown;

	private bool disposed;

	private (LiveSceneKind Kind, double Reaction, double Speed) settings = (Kind: LiveSceneKind.Wall, Reaction: 1.0, Speed: 1.0);

	private LivePalette palette = LivePalette.Plain;

	private Artwork? cover;

	private static readonly TimeSpan RemakeDelay = TimeSpan.FromSeconds(3L);

	private (Vector2 Fraction, float Zoom) shift = (Fraction: Vector2.Zero, Zoom: 1f);

	public Visual Root => root;

	public bool HasStage => stage != null;

	public LiveSceneKind? Drawing
	{
		get
		{
			if (!(brush != null))
			{
				return null;
			}
			return settings.Kind;
		}
	}

	public LiveSceneKind? Pictured
	{
		get
		{
			if (!pictured)
			{
				return null;
			}
			return Drawing;
		}
	}

	public Action? StageChanged { get; set; }

	public DesktopLive(Compositor compositor, DispatcherQueue queue, LiveSupport support, string name)
	{
		c = compositor;
		this.queue = queue;
		this.support = support;
		this.name = name;
		root = c.CreateSpriteVisual();
		remake = queue.CreateTimer();
		remake.IsRepeating = false;
		remake.Interval = RemakeDelay;
		remake.Tick += delegate
		{
			remake.Stop();
			Guard.Run("live wallpaper: made again", Remake);
		};
	}

	public void Resize(double width, double height, int monitorWidth, int monitorHeight)
	{
		root.Size = new Vector2((float)Math.Max(width, 1.0), (float)Math.Max(height, 1.0));
		ApplyShift();
		int num = Math.Max(monitorWidth, 1);
		int num2 = Math.Max(monitorHeight, 1);
		pixelWidth = num;
		pixelHeight = num2;
		if (stage != null)
		{
			stage.Resize(pixelWidth, pixelHeight);
		}
		else if (!remake.IsRunning && MakeStage())
		{
			StageChanged?.Invoke();
		}
	}

	private bool MakeStage()
	{
		if (disposed || stage != null || !support.CanMake)
		{
			return false;
		}
		LiveStage liveStage = (stage = new LiveStage(support.Levels, pixelWidth, pixelHeight, delegate(LiveStage s)
		{
			queue.TryEnqueue(delegate
			{
				Guard.Run("live wallpaper: ready", delegate
				{
					Ready(s);
				});
			});
		}, delegate(LiveStage s, LiveStageEnd why)
		{
			queue.TryEnqueue(delegate
			{
				Guard.Run("live wallpaper: ended", delegate
				{
					Ended(s, why);
				});
			});
		}, delegate(LiveStage s)
		{
			queue.TryEnqueue(delegate
			{
				Guard.Run("live wallpaper: pictured", delegate
				{
					FirstFrame(s);
				});
			});
		}, name));
		liveStage.Set(settings.Kind, settings.Reaction, settings.Speed);
		liveStage.SetPalette(palette);
		liveStage.SetCover(cover);
		liveStage.LowPower = support.LowPower;
		liveStage.Visible = shown;
		return true;
	}

	private void Ready(LiveStage s)
	{
		if (!disposed && stage == s)
		{
			CompositionSurfaceBrush compositionSurfaceBrush = s.Brush(c);
			if (!(compositionSurfaceBrush == null))
			{
				CompositionSurfaceBrush? compositionSurfaceBrush2 = brush;
				brush = compositionSurfaceBrush;
				root.Brush = compositionSurfaceBrush;
				LiveStage.Drop(compositionSurfaceBrush2);
				support.Made(s.Software);
				StageChanged?.Invoke();
			}
		}
	}

	private void FirstFrame(LiveStage s)
	{
		if (!disposed && stage == s && !(brush == null) && !pictured)
		{
			pictured = true;
			StageChanged?.Invoke();
		}
	}

	private void Ended(LiveStage s, LiveStageEnd why)
	{
		if (disposed || stage != s)
		{
			return;
		}
		stage = null;
		DropBrush();
		s.Dispose();
		switch (why)
		{
		case LiveStageEnd.Unsupported:
			support.Unsupported();
			break;
		case LiveStageEnd.AdaptersChanged:
			Log.Info("live wallpaper: the graphics adapters changed; made again");
			MakeStage();
			break;
		default:
			if (support.Failed())
			{
				remake.Start();
			}
			break;
		}
		StageChanged?.Invoke();
	}

	private void Remake()
	{
		if (MakeStage())
		{
			StageChanged?.Invoke();
		}
	}

	private void DropBrush()
	{
		root.Brush = null;
		LiveStage.Drop(brush);
		brush = null;
		pictured = false;
	}

	public void Apply(LiveSceneKind kind, double reaction, double speed)
	{
		(LiveSceneKind, double, double) tuple = settings;
		if (tuple.Item1 != kind || tuple.Item2 != reaction || tuple.Item3 != speed)
		{
			if (settings.Kind != kind)
			{
				Log.Info("live wallpaper: " + LiveCatalog.Raw(kind));
			}
			settings = (Kind: kind, Reaction: reaction, Speed: speed);
			stage?.Set(kind, reaction, speed);
		}
	}

	public void SetPalette(LivePalette p)
	{
		if (!(p == palette))
		{
			palette = p;
			stage?.SetPalette(p);
		}
	}

	public void SetCover(Artwork? art, bool sameSong = false)
	{
		if (art != cover)
		{
			cover = art;
			stage?.SetCover(art, sameSong);
		}
	}

	public void Shift(Vector2 fraction, float zoom)
	{
		(Vector2, float) tuple = shift;
		if (!(tuple.Item1 == fraction) || tuple.Item2 != zoom)
		{
			shift = (Fraction: fraction, Zoom: zoom);
			if (root.ImplicitAnimations == null)
			{
				CubicBezierEasingFunction easingFunction = c.CreateCubicBezierEasingFunction(new Vector2(Parallax.Curve.X1, Parallax.Curve.Y1), new Vector2(Parallax.Curve.X2, Parallax.Curve.Y2));
				ImplicitAnimationCollection implicitAnimationCollection = c.CreateImplicitAnimationCollection();
				Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
				vector3KeyFrameAnimation.Target = "Offset";
				vector3KeyFrameAnimation.InsertExpressionKeyFrame(1f, "this.FinalValue", easingFunction);
				vector3KeyFrameAnimation.Duration = Parallax.Ease;
				implicitAnimationCollection["Offset"] = vector3KeyFrameAnimation;
				Vector3KeyFrameAnimation vector3KeyFrameAnimation2 = c.CreateVector3KeyFrameAnimation();
				vector3KeyFrameAnimation2.Target = "Scale";
				vector3KeyFrameAnimation2.InsertExpressionKeyFrame(1f, "this.FinalValue", easingFunction);
				vector3KeyFrameAnimation2.Duration = Parallax.Ease;
				implicitAnimationCollection["Scale"] = vector3KeyFrameAnimation2;
				root.ImplicitAnimations = implicitAnimationCollection;
			}
			ApplyShift();
		}
	}

	private void ApplyShift()
	{
		root.CenterPoint = new Vector3(root.Size / 2f, 0f);
		root.Scale = new Vector3(shift.Zoom, shift.Zoom, 1f);
		root.Offset = new Vector3(shift.Fraction * root.Size, 0f);
	}

	public void SetLowPower(bool low)
	{
		if (stage != null)
		{
			stage.LowPower = low;
		}
	}

	public void SetShown(bool on)
	{
		if (on != shown)
		{
			shown = on;
			if (stage != null)
			{
				stage.Visible = on;
			}
			Log.Info(on ? "live wallpaper: drawing" : $"live wallpaper: asleep ({stage?.Presented ?? 0} frames so far)");
		}
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}
		disposed = true;
		remake.Stop();
		try
		{
			DropBrush();
		}
		catch (ObjectDisposedException)
		{
		}
		stage?.Dispose();
		stage = null;
		try
		{
			root.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
	}
}
