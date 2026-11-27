using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using Melora.Island;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Windows.System;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.App;

internal sealed class CoverDrag : IDisposable
{
	public const double Box = 120.0;

	private readonly Graphics g;

	private readonly Compositor c;

	private readonly DispatcherQueueTimer frames;

	private readonly Stopwatch clock = Stopwatch.StartNew();

	private CoverFloatWindow? window;

	private DesktopWindowTarget? target;

	private ContainerVisual? root;

	private SpriteVisual? copy;

	private (string? Key, double Scale)? drawn;

	private Rect source;

	private double scale = 1.0;

	private double x;

	private double y;

	private double side;

	private double toX;

	private double toY;

	private double stepped;

	private int generation;

	public Action<bool>? OnLift { get; set; }

	public bool Following { get; private set; }

	private double Now => clock.Elapsed.TotalSeconds;

	public CoverDrag(Graphics graphics, DispatcherQueue queue)
	{
		g = graphics;
		c = graphics.Compositor;
		frames = queue.CreateTimer();
		frames.Interval = TimeSpan.FromMilliseconds(15L);
		frames.IsRepeating = true;
		frames.Tick += delegate
		{
			Guard.Run("cover drag: a frame", Step);
		};
	}

	public void Lift(Artwork? art, Rect cover, double monitorScale, double pointerX, double pointerY)
	{
		generation++;
		scale = monitorScale;
		Build(art);
		copy.StopAnimation("Opacity");
		copy.StopAnimation("Offset");
		copy.StopAnimation("Scale");
		copy.Opacity = 1f;
		copy.Offset = Vector3.Zero;
		source = cover;
		double num = cover.X + cover.Width / 2.0;
		double num2 = cover.Y + cover.Height / 2.0;
		double num3 = cover.Width / scale;
		x = num;
		y = num2;
		side = num3;
		num3 = pointerX;
		num2 = pointerY;
		toX = num3;
		toY = num2;
		Following = true;
		Place();
		OnLift?.Invoke(obj: true);
		stepped = Now;
		frames.Start();
	}

	public void PointerAt(double px, double py)
	{
		if (Following)
		{
			toX = px;
			toY = py;
			if (!frames.IsRunning)
			{
				stepped = Now - 1.0 / 60.0;
				frames.Start();
			}
		}
	}

	private void Step()
	{
		if (!Following)
		{
			frames.Stop();
			return;
		}
		double now = Now;
		(double, double, double) tuple = CoverLift.Glide(x, y, side, toX, toY, 80.0, now - stepped);
		x = tuple.Item1;
		y = tuple.Item2;
		side = tuple.Item3;
		stepped = now;
		if (CoverLift.Arrived(x, y, side, toX, toY, 80.0))
		{
			double num = toX;
			double num2 = toY;
			double num3 = 80.0;
			x = num;
			y = num2;
			side = num3;
			frames.Stop();
		}
		Place();
	}

	private void Place()
	{
		int num = (int)Math.Ceiling(120.0 * scale);
		window.Put((int)Math.Round(x - (double)num / 2.0), (int)Math.Round(y - (double)num / 2.0), num, num);
		float num2 = (float)(side / 80.0);
		copy.Scale = new Vector3(num2, num2, 1f);
	}

	public bool Drop(double px, double py, Rect island, IEnumerable<Rect> workAreas)
	{
		if (!Following)
		{
			return false;
		}
		Following = false;
		frames.Stop();
		int lift = generation;
		if (CoverLift.IsDropSpot(px, py, workAreas, island, 8.0 * scale))
		{
			Animate(lift, "Opacity", 0f, CoverLift.FadeOut, new Vector2(0.25f, 0.1f), new Vector2(0.25f, 1f));
			return true;
		}
		GoBack(lift);
		return false;
	}

	private void GoBack(int lift)
	{
		double b = 120.0 * scale;
		double num = source.X + source.Width / 2.0;
		double num2 = source.Y + source.Height / 2.0;
		int left = (int)Math.Floor(Math.Min(x, num) - b / 2.0);
		int top = (int)Math.Floor(Math.Min(y, num2) - b / 2.0);
		int num3 = (int)Math.Ceiling(Math.Max(x, num) + b / 2.0);
		int num4 = (int)Math.Ceiling(Math.Max(y, num2) + b / 2.0);
		window.Put(left, top, num3 - left, num4 - top);
		copy.Offset = At(x, y);
		(float X1, float Y1, float X2, float Y2) backCurve = CoverLift.BackCurve;
		float item = backCurve.X1;
		float item2 = backCurve.Y1;
		float item3 = backCurve.X2;
		float item4 = backCurve.Y2;
		CubicBezierEasingFunction easingFunction = c.CreateCubicBezierEasingFunction(new Vector2(item, item2), new Vector2(item3, item4));
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
		vector3KeyFrameAnimation.InsertKeyFrame(1f, At(num, num2), easingFunction);
		vector3KeyFrameAnimation.Duration = CoverLift.Back;
		float num5 = (float)(source.Width / scale / 80.0);
		Vector3KeyFrameAnimation vector3KeyFrameAnimation2 = c.CreateVector3KeyFrameAnimation();
		vector3KeyFrameAnimation2.InsertKeyFrame(1f, new Vector3(num5, num5, 1f), easingFunction);
		vector3KeyFrameAnimation2.Duration = CoverLift.Back;
		copy.StartAnimation("Offset", vector3KeyFrameAnimation);
		copy.StartAnimation("Scale", vector3KeyFrameAnimation2);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("cover drag: back", delegate
			{
				Ended(lift);
			});
		};
		Vector3 At(double cx, double cy)
		{
			return new Vector3((float)((cx - b / 2.0 - (double)left) / scale), (float)((cy - b / 2.0 - (double)top) / scale), 0f);
		}
	}

	private void Animate(int lift, string property, float to, TimeSpan duration, Vector2 p1, Vector2 p2)
	{
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, to, c.CreateCubicBezierEasingFunction(p1, p2));
		scalarKeyFrameAnimation.Duration = duration;
		copy.StartAnimation(property, scalarKeyFrameAnimation);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("cover drag: gone", delegate
			{
				Ended(lift);
			});
		};
	}

	private void Ended(int lift)
	{
		if (lift == generation && !Following)
		{
			OnLift?.Invoke(obj: false);
			window?.Hide();
		}
	}

	private void Build(Artwork? art)
	{
		if (window == null)
		{
			window = new CoverFloatWindow();
			root = c.CreateContainerVisual();
			target = CompositionHost.Attach(c, window.Handle, root);
			copy = c.CreateSpriteVisual();
			copy.Size = new Vector2(120f, 120f);
			copy.CenterPoint = new Vector3(60f, 60f, 0f);
			root.Children.InsertAtTop(copy);
		}
		root.Scale = new Vector3((float)scale, (float)scale, 1f);
		(string, double)? tuple = drawn;
		if (tuple.HasValue)
		{
			(string, double) valueOrDefault = tuple.GetValueOrDefault();
			if (valueOrDefault.Item1 == art?.Key && valueOrDefault.Item2 == scale)
			{
				return;
			}
		}
		drawn = (art?.Key, scale);
		CompositionSurfaceBrush compositionSurfaceBrush = copy.Brush as CompositionSurfaceBrush;
		copy.Brush = Picture(g, art, scale);
		if (compositionSurfaceBrush != null)
		{
			(compositionSurfaceBrush.Surface as IDisposable)?.Dispose();
			compositionSurfaceBrush.Dispose();
		}
	}

	public static CompositionSurfaceBrush Picture(Graphics g, Artwork? art, double scale)
	{
		CompositionDrawingSurface surface = ScenePaint.FloatingCoverSurface(g, art, 80.0, 20.0, scale);
		CompositionSurfaceBrush compositionSurfaceBrush = g.Compositor.CreateSurfaceBrush(surface);
		compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
		return compositionSurfaceBrush;
	}

	public void Dispose()
	{
		frames.Stop();
		try
		{
			target?.Dispose();
		}
		catch (Exception)
		{
		}
		window?.Dispose();
	}
}
