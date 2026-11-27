using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Melora.Weather;
using Vortice.Direct2D1;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.Rendering.WallpaperFx;

public sealed class WeatherField : IDisposable
{
	private readonly Compositor c;

	private readonly ContainerVisual host;

	private readonly CompositionPropertySet clock;

	private readonly List<CompositionObject> made = new List<CompositionObject>();

	private SpriteVisual? flash;

	private bool running;

	private bool disposed;

	private bool leaving;

	private const float Loop = 600f;

	private static readonly TimeSpan FadeIn = TimeSpan.FromSeconds(2.5);

	private static readonly TimeSpan FadeOut = TimeSpan.FromSeconds(3L);

	private const string Rain = "Vector3(x0 + Slant * Mod(ph + Floor(clk.t * Fps) / Fps * r, 1) * span, Mod(ph + Floor(clk.t * Fps) / Fps * r, 1) * span - len, 0)";

	private const string Snow = "Vector3(x0 + sw * Sin(6.2831853 * (Floor(clk.t * Fps) / Fps * sr + sp)) - len / 2, Mod(ph + Floor(clk.t * Fps) / Fps * r, 1) * span - len, 0)";

	public ContainerVisual Root { get; }

	public Precip Precip { get; }

	public Vector2 Size { get; }

	public bool Leaving => leaving;

	public WeatherField(Graphics g, ContainerVisual host, Vector2 size, Precip precip, bool still = false, double t = 0.0, int seed = 1)
	{
		c = g.Compositor;
		this.host = host;
		Precip = precip;
		Size = size;
		Root = c.CreateContainerVisual();
		Root.Size = size;
		clock = c.CreatePropertySet();
		clock.InsertScalar("t", (float)t);
		IReadOnlyList<Particle> readOnlyList = WeatherParticles.Make(precip, size.X, size.Y, seed);
		CompositionBrush compositionBrush = null;
		CompositionBrush compositionBrush2 = null;
		ExpressionAnimation expressionAnimation = null;
		ExpressionAnimation expressionAnimation2 = null;
		foreach (Particle item3 in readOnlyList)
		{
			SpriteVisual spriteVisual = c.CreateSpriteVisual();
			made.Add(spriteVisual);
			if (!item3.Flake)
			{
				if ((object)compositionBrush == null)
				{
					compositionBrush = Streak();
				}
				spriteVisual.Size = new Vector2((float)item3.Width, (float)item3.Length);
				spriteVisual.Brush = compositionBrush;
				spriteVisual.CenterPoint = new Vector3(spriteVisual.Size / 2f, 0f);
				spriteVisual.RotationAngleInDegrees = (float)WeatherParticles.RainAngle;
			}
			else
			{
				if ((object)compositionBrush2 == null)
				{
					compositionBrush2 = Flake(g);
				}
				spriteVisual.Size = new Vector2((float)item3.Length, (float)item3.Length);
				spriteVisual.Brush = compositionBrush2;
			}
			spriteVisual.Opacity = (float)item3.Opacity;
			Root.Children.InsertAtTop(spriteVisual);
			if (still)
			{
				(double X, double Y) tuple = WeatherParticles.At(item3, WeatherParticles.Frame(t), size.Y);
				double item = tuple.X;
				double item2 = tuple.Y;
				spriteVisual.Offset = new Vector3((float)item, (float)item2, 0f);
				continue;
			}
			ExpressionAnimation expressionAnimation3 = (item3.Flake ? (expressionAnimation2 ?? (expressionAnimation2 = Expression("Vector3(x0 + sw * Sin(6.2831853 * (Floor(clk.t * Fps) / Fps * sr + sp)) - len / 2, Mod(ph + Floor(clk.t * Fps) / Fps * r, 1) * span - len, 0)"))) : (expressionAnimation ?? (expressionAnimation = Expression("Vector3(x0 + Slant * Mod(ph + Floor(clk.t * Fps) / Fps * r, 1) * span, Mod(ph + Floor(clk.t * Fps) / Fps * r, 1) * span - len, 0)"))));
			expressionAnimation3.SetScalarParameter("x0", (float)item3.X0);
			expressionAnimation3.SetScalarParameter("ph", (float)item3.Phase);
			expressionAnimation3.SetScalarParameter("r", (float)item3.Rate);
			expressionAnimation3.SetScalarParameter("len", (float)item3.Length);
			expressionAnimation3.SetScalarParameter("span", (float)((double)size.Y + item3.Length));
			if (item3.Flake)
			{
				expressionAnimation3.SetScalarParameter("sw", (float)item3.Sway);
				expressionAnimation3.SetScalarParameter("sr", (float)item3.SwayRate);
				expressionAnimation3.SetScalarParameter("sp", (float)item3.SwayPhase);
			}
			spriteVisual.StartAnimation("Offset", expressionAnimation3);
		}
		if (precip.Thunder)
		{
			Thunder(still);
		}
		host.Children.InsertAtTop(Root);
		if (!still)
		{
			Root.Opacity = 0f;
			Fade(1f, FadeIn);
			Run(on: true);
		}
	}

	private ExpressionAnimation Expression(string formula)
	{
		ExpressionAnimation expressionAnimation = c.CreateExpressionAnimation(formula);
		expressionAnimation.SetReferenceParameter("clk", clock);
		expressionAnimation.SetScalarParameter("Fps", 30f);
		expressionAnimation.SetScalarParameter("Slant", 0.2f);
		made.Add(expressionAnimation);
		return expressionAnimation;
	}

	private CompositionLinearGradientBrush Streak()
	{
		CompositionLinearGradientBrush compositionLinearGradientBrush = c.CreateLinearGradientBrush();
		compositionLinearGradientBrush.StartPoint = new Vector2(0f, 0f);
		compositionLinearGradientBrush.EndPoint = new Vector2(0f, 1f);
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0f, Color.FromArgb(0, 225, 235, 250)));
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(1f, Color.FromArgb(byte.MaxValue, 225, 235, 250)));
		made.Add(compositionLinearGradientBrush);
		return compositionLinearGradientBrush;
	}

	private CompositionSurfaceBrush Flake(Graphics g)
	{
		CompositionDrawingSurface compositionDrawingSurface = g.Surface(new Vector2(32f, 32f), delegate(ID2D1DeviceContext ctx)
		{
			WeatherPaint.FlakeDot(ctx, 32f);
		}, "weather");
		CompositionSurfaceBrush compositionSurfaceBrush = c.CreateSurfaceBrush(compositionDrawingSurface);
		compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
		made.Add(compositionDrawingSurface);
		made.Add(compositionSurfaceBrush);
		return compositionSurfaceBrush;
	}

	private void Thunder(bool still)
	{
		flash = c.CreateSpriteVisual();
		flash.Size = Size;
		flash.Brush = c.CreateColorBrush(Color.FromArgb(byte.MaxValue, 235, 240, byte.MaxValue));
		made.Add(flash.Brush);
		flash.Opacity = 0f;
		Root.Children.InsertAtBottom(flash);
		if (!still)
		{
			ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
			LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
			(float, float)[] array = new(float, float)[10]
			{
				(0f, 0f),
				(0.4f, 0f),
				(0.405f, 0.1f),
				(0.42f, 0.02f),
				(0.43f, 0.07f),
				(0.47f, 0f),
				(0.82f, 0f),
				(0.825f, 0.06f),
				(0.86f, 0f),
				(1f, 0f)
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (normalizedProgressKey, value) = array[i];
				scalarKeyFrameAnimation.InsertKeyFrame(normalizedProgressKey, value, easingFunction);
			}
			scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(23L);
			scalarKeyFrameAnimation.IterationBehavior = AnimationIterationBehavior.Forever;
			flash.StartAnimation("Opacity", scalarKeyFrameAnimation);
			made.Add(scalarKeyFrameAnimation);
		}
	}

	public void Run(bool on)
	{
		if (!disposed && on != running)
		{
			running = on;
			AnimationController animationController = clock.TryGetAnimationController("t");
			if (on && animationController == null)
			{
				ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
				LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
				scalarKeyFrameAnimation.InsertExpressionKeyFrame(0f, "this.StartingValue", easingFunction);
				scalarKeyFrameAnimation.InsertExpressionKeyFrame(1f, "this.StartingValue + Loop", easingFunction);
				scalarKeyFrameAnimation.SetScalarParameter("Loop", 600f);
				scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(600.0);
				scalarKeyFrameAnimation.IterationBehavior = AnimationIterationBehavior.Forever;
				clock.StartAnimation("t", scalarKeyFrameAnimation);
				scalarKeyFrameAnimation.Dispose();
			}
			else if (on)
			{
				animationController.Resume();
			}
			else
			{
				animationController?.Pause();
			}
			AnimationController animationController2 = flash?.TryGetAnimationController("Opacity");
			if (on)
			{
				animationController2?.Resume();
			}
			else
			{
				animationController2?.Pause();
			}
		}
	}

	public void Leave(Action? gone = null)
	{
		if (disposed || leaving)
		{
			return;
		}
		leaving = true;
		if (!running)
		{
			Dispose();
			gone?.Invoke();
			return;
		}
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		Fade(0f, FadeOut);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Dispose();
			gone?.Invoke();
		};
	}

	private void Fade(float to, TimeSpan duration)
	{
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, to, c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f)));
		scalarKeyFrameAnimation.Duration = duration;
		Root.StartAnimation("Opacity", scalarKeyFrameAnimation);
		scalarKeyFrameAnimation.Dispose();
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}
		disposed = true;
		running = false;
		try
		{
			host.Children.Remove(Root);
		}
		catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException || ex is COMException) ? 1 : 0) != 0)
		{
		}
		try
		{
			clock.StopAnimation("t");
		}
		catch (ObjectDisposedException)
		{
		}
		foreach (CompositionObject item in made)
		{
			try
			{
				item.Dispose();
			}
			catch (ObjectDisposedException)
			{
			}
		}
		made.Clear();
		try
		{
			Root.Children.RemoveAll();
			Root.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
		try
		{
			clock.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
	}
}
