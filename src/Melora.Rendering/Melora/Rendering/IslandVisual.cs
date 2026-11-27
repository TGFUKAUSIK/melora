using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Melora.Animation;
using Melora.Diagnostics;
using Melora.Island;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.Rendering;

public sealed class IslandVisual
{
	public static readonly string Left = PixelGrid.Left;

	public static readonly string Right = PixelGrid.Right;

	public const string Top = "p.t";

	private readonly Compositor c;

	private readonly CompositionPropertySet p;

	private readonly Dictionary<string, SpringValue> values = new Dictionary<string, SpringValue>();

	private readonly bool classic;

	private readonly DispatcherQueue? queue = DispatcherQueue.GetForCurrentThread();

	private readonly Dictionary<string, (double To, Spring Spring)> pending = new Dictionary<string, (double, Spring)>();

	private double askedNow;

	private long askedAt;

	private bool flushQueued;

	private readonly double top;

	private readonly CompositionColorBrush black;

	private readonly CompositionSpriteShape body;

	private readonly ContainerVisual rim;

	private readonly double notchHeight;

	private ContainerVisual? lens;

	private volatile IslandBody published;

	private double clock;

	public double LastStart { get; private set; }

	public ContainerVisual Root { get; }

	public ContainerVisual Content { get; }

	public CompositionPropertySet Properties => p;

	public Compositor Compositor => c;

	private string Growth => "Max(0, p.h - " + F(notchHeight) + ")";

	private string Reveal => "Clamp((" + Growth + " - 6) / 24, 0, 1)";

	private string Solid => $"Min(p.h, {F(notchHeight)} + {Growth} * (1 - 0.8 * {Reveal}))";

	public IslandBody Body => published;

	public static event Action? BodyMoved;

	public static string Snap(string dips)
	{
		return PixelGrid.SnapExpression(dips);
	}

	public IslandVisual(Compositor compositor, float width, float height, NotchGeometry geometry, IslandMode start, float scale = 1f)
	{
		c = compositor;
		classic = geometry.HasNotch;
		p = c.CreatePropertySet();
		p.InsertScalar("win", width);
		p.InsertScalar("s", (scale > 0f) ? scale : 1f);
		p.InsertScalar("t", (float)geometry.Top);
		Size size = Melora.Island.Island.Size(geometry.NotchSize, start);
		Define("w", size.Width);
		Define("h", size.Height);
		Define("f", Melora.Island.Island.Flare(start, classic));
		Define("c", Melora.Island.Island.Corner(start, classic, size.Height));
		top = geometry.Top;
		Publish();
		Root = c.CreateContainerVisual();
		Root.Size = new Vector2(width, height);
		black = c.CreateColorBrush(Color.FromArgb(byte.MaxValue, 0, 0, 0));
		notchHeight = geometry.Notch.Height;
		ShapeVisual shapeVisual = c.CreateShapeVisual();
		shapeVisual.RelativeSizeAdjustment = Vector2.One;
		body = c.CreateSpriteShape(BodyGeometry());
		body.FillBrush = black;
		shapeVisual.Shapes.Add(body);
		Root.Children.InsertAtTop(shapeVisual);
		if (classic)
		{
			Root.Children.InsertAtTop(Flare(left: true, black));
			Root.Children.InsertAtTop(Flare(left: false, black));
		}
		rim = Rim();
		rim.IsVisible = false;
		Root.Children.InsertAtTop(rim);
		Content = c.CreateContainerVisual();
		Content.RelativeSizeAdjustment = Vector2.One;
		Content.Clip = c.CreateGeometricClip(BodyGeometry());
		Root.Children.InsertAtTop(Content);
	}

	private static string F(double v)
	{
		return v.ToString("0.###", CultureInfo.InvariantCulture);
	}

	public void SetLook(bool glass, double tint)
	{
		rim.IsVisible = glass;
		if (lens != null)
		{
			lens.IsVisible = glass;
		}
		if (!glass)
		{
			body.FillBrush = black;
			return;
		}
		(double Middle, double Bottom) tuple = GlassLook.Shade(tint);
		double item = tuple.Middle;
		double item2 = tuple.Bottom;
		CompositionLinearGradientBrush compositionLinearGradientBrush = c.CreateLinearGradientBrush();
		compositionLinearGradientBrush.MappingMode = CompositionMappingMode.Absolute;
		compositionLinearGradientBrush.ExtendMode = CompositionGradientExtendMode.Clamp;
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0f, Color.FromArgb(byte.MaxValue, 0, 0, 0)));
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0.5f, Color.FromArgb((byte)Math.Round(255.0 * item), 0, 0, 0)));
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(1f, Color.FromArgb((byte)Math.Round(255.0 * item2), 0, 0, 0)));
		BindFade(compositionLinearGradientBrush);
		body.FillBrush = compositionLinearGradientBrush;
	}

	public void SetLens(Func<CompositionBrush>? backdrop)
	{
		if (backdrop != null == (lens != null))
		{
			return;
		}
		if (lens != null)
		{
			Root.Children.Remove(lens);
			lens.Dispose();
			lens = null;
		}
		CompositionEffectFactory factory;
		if (backdrop != null)
		{
			factory = FrostEffect.Factory(c);
			if ((object)factory != null)
			{
				lens = c.CreateContainerVisual();
				lens.StartAnimation("Opacity", Expr(Reveal));
				string text = $"({Right} - {Left})";
				string text2 = F(16.0);
				Bind(lens, "Offset", "Vector3(" + Left + ", p.t, 0)");
				Bind(lens, "Size", "Vector2(" + text + ", p.h)");
				lens.Clip = c.CreateGeometricClip(Inset(0.0, text));
				Piece("Vector3(0, 0, 0)", $"Vector2({text2}, Max(p.h - {text2}, 0))", Fade(new Vector2(0f, 0f), new Vector2(1f, 0f)));
				Piece($"Vector3({text} - {text2}, 0, 0)", $"Vector2({text2}, Max(p.h - {text2}, 0))", Fade(new Vector2(1f, 0f), new Vector2(0f, 0f)));
				Piece($"Vector3({text2}, p.h - {text2}, 0)", $"Vector2(Max({text} - 2 * {text2}, 0), {text2})", Fade(new Vector2(0f, 1f), new Vector2(0f, 0f)));
				Piece("Vector3(0, p.h - " + text2 + ", 0)", $"Vector2({text2}, {text2})", Corner(new Vector2(1f, 0f)));
				Piece($"Vector3({text} - {text2}, p.h - {text2}, 0)", $"Vector2({text2}, {text2})", Corner(new Vector2(0f, 0f)));
				lens.IsVisible = rim.IsVisible;
				Root.Children.InsertAtBottom(lens);
			}
		}
		CompositionRadialGradientBrush Corner(Vector2 centre)
		{
			CompositionRadialGradientBrush compositionRadialGradientBrush = c.CreateRadialGradientBrush();
			compositionRadialGradientBrush.EllipseCenter = centre;
			compositionRadialGradientBrush.EllipseRadius = Vector2.One;
			compositionRadialGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0f, Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue)));
			compositionRadialGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0.55f, Color.FromArgb(110, byte.MaxValue, byte.MaxValue, byte.MaxValue)));
			compositionRadialGradientBrush.ColorStops.Add(c.CreateColorGradientStop(1f, Color.FromArgb(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue)));
			return compositionRadialGradientBrush;
		}
		CompositionLinearGradientBrush Fade(Vector2 from, Vector2 to)
		{
			CompositionLinearGradientBrush compositionLinearGradientBrush = c.CreateLinearGradientBrush();
			compositionLinearGradientBrush.StartPoint = from;
			compositionLinearGradientBrush.EndPoint = to;
			compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0f, Color.FromArgb(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue)));
			compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0.45f, Color.FromArgb(110, byte.MaxValue, byte.MaxValue, byte.MaxValue)));
			compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(1f, Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue)));
			return compositionLinearGradientBrush;
		}
		CompositionBrush Frost(CompositionBrush mask)
		{
			CompositionEffectBrush compositionEffectBrush = factory.CreateBrush();
			compositionEffectBrush.SetSourceParameter("backdrop", backdrop());
			CompositionMaskBrush compositionMaskBrush = c.CreateMaskBrush();
			compositionMaskBrush.Source = compositionEffectBrush;
			compositionMaskBrush.Mask = mask;
			return compositionMaskBrush;
		}
		void Piece(string offset, string size, CompositionBrush mask)
		{
			SpriteVisual spriteVisual = c.CreateSpriteVisual();
			Bind(spriteVisual, "Offset", offset);
			Bind(spriteVisual, "Size", size);
			spriteVisual.Brush = Frost(mask);
			lens.Children.InsertAtTop(spriteVisual);
		}
	}

	private CompositionRoundedRectangleGeometry Inset(double d, string width)
	{
		CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
		string text = F(d);
		compositionRoundedRectangleGeometry.StartAnimation("Offset", Expr(classic ? ("Vector2(" + text + ", -p.c)") : $"Vector2({text}, {text})"));
		compositionRoundedRectangleGeometry.StartAnimation("Size", Expr(classic ? $"Vector2(Max({width} - 2 * {text}, 0), Max(p.h + p.c - {text}, 0))" : $"Vector2(Max({width} - 2 * {text}, 0), Max(p.h - 2 * {text}, 0))"));
		compositionRoundedRectangleGeometry.StartAnimation("CornerRadius", Expr($"Vector2(Max(p.c - {text}, 0), Max(p.c - {text}, 0))"));
		return compositionRoundedRectangleGeometry;
	}

	private void BindFade(CompositionLinearGradientBrush brush)
	{
		brush.StartAnimation("StartPoint", Expr("Vector2(0, p.t + " + Solid + ")"));
		brush.StartAnimation("EndPoint", Expr($"Vector2(0, p.t + {Solid} + Max(p.h - {Solid}, 0.01))"));
	}

	private ContainerVisual Rim()
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.RelativeSizeAdjustment = Vector2.One;
		containerVisual.StartAnimation("Opacity", Expr(Reveal));
		ShapeVisual shapeVisual = c.CreateShapeVisual();
		shapeVisual.RelativeSizeAdjustment = Vector2.One;
		CompositionSpriteShape compositionSpriteShape = c.CreateSpriteShape(BodyGeometry());
		compositionSpriteShape.StrokeBrush = Light(0.024f);
		compositionSpriteShape.StrokeThickness = 6f;
		shapeVisual.Shapes.Add(compositionSpriteShape);
		shapeVisual.Clip = c.CreateGeometricClip(BodyGeometry());
		containerVisual.Children.InsertAtTop(shapeVisual);
		ShapeVisual shapeVisual2 = c.CreateShapeVisual();
		shapeVisual2.RelativeSizeAdjustment = Vector2.One;
		CompositionSpriteShape compositionSpriteShape2 = c.CreateSpriteShape(BodyGeometry());
		compositionSpriteShape2.StrokeBrush = Light(0.475f);
		compositionSpriteShape2.StrokeThickness = 0.9f;
		shapeVisual2.Shapes.Add(compositionSpriteShape2);
		containerVisual.Children.InsertAtTop(shapeVisual2);
		return containerVisual;
		CompositionLinearGradientBrush Light(float alpha)
		{
			CompositionLinearGradientBrush compositionLinearGradientBrush = c.CreateLinearGradientBrush();
			compositionLinearGradientBrush.MappingMode = CompositionMappingMode.Absolute;
			compositionLinearGradientBrush.ExtendMode = CompositionGradientExtendMode.Clamp;
			Color color = Color.FromArgb(0, 237, 250, byte.MaxValue);
			compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0f, color));
			compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0.5f, Color.FromArgb((byte)Math.Round((double)(255f * alpha) * 0.5), 237, 250, byte.MaxValue)));
			compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(1f, Color.FromArgb((byte)Math.Round(255f * alpha), 237, 250, byte.MaxValue)));
			BindFade(compositionLinearGradientBrush);
			return compositionLinearGradientBrush;
		}
	}

	public void Define(string name, double value)
	{
		if (!values.ContainsKey(name))
		{
			values[name] = new SpringValue(value);
			p.InsertScalar(name, (float)value);
		}
	}

	public ExpressionAnimation Expr(string e)
	{
		ExpressionAnimation expressionAnimation = c.CreateExpressionAnimation(e);
		expressionAnimation.SetReferenceParameter("p", p);
		return expressionAnimation;
	}

	public void Bind(CompositionObject o, string property, string expression)
	{
		o.StartAnimation(property, Expr(expression));
	}

	private CompositionRoundedRectangleGeometry BodyGeometry()
	{
		CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
		if (classic)
		{
			compositionRoundedRectangleGeometry.StartAnimation("Offset", Expr("Vector2(" + Left + ", p.t - p.c)"));
			compositionRoundedRectangleGeometry.StartAnimation("Size", Expr($"Vector2({Right} - {Left}, p.h + p.c)"));
		}
		else
		{
			compositionRoundedRectangleGeometry.StartAnimation("Offset", Expr("Vector2(" + Left + ", p.t)"));
			compositionRoundedRectangleGeometry.StartAnimation("Size", Expr($"Vector2({Right} - {Left}, p.h)"));
		}
		compositionRoundedRectangleGeometry.StartAnimation("CornerRadius", Expr("Vector2(p.c, p.c)"));
		return compositionRoundedRectangleGeometry;
	}

	private ShapeVisual Flare(bool left, CompositionBrush fill)
	{
		ShapeVisual shapeVisual = c.CreateShapeVisual();
		shapeVisual.Clip = c.CreateInsetClip();
		shapeVisual.StartAnimation("Offset", Expr(left ? ("Vector3(" + Left + " - p.f, p.t, 0)") : ("Vector3(" + Right + " - 0.5, p.t, 0)")));
		shapeVisual.StartAnimation("Size", Expr("Vector2(p.f + 0.5, p.f)"));
		CompositionEllipseGeometry compositionEllipseGeometry = c.CreateEllipseGeometry();
		compositionEllipseGeometry.StartAnimation("Center", Expr(left ? "Vector2(0, p.f)" : "Vector2(p.f + 0.5, p.f)"));
		compositionEllipseGeometry.StartAnimation("Radius", Expr("Vector2(p.f * 1.2071068, p.f * 1.2071068)"));
		CompositionSpriteShape compositionSpriteShape = c.CreateSpriteShape(compositionEllipseGeometry);
		compositionSpriteShape.StrokeBrush = fill;
		compositionSpriteShape.StartAnimation("StrokeThickness", Expr("p.f * 0.4142136"));
		shapeVisual.Shapes.Add(compositionSpriteShape);
		return shapeVisual;
	}

	public static Dictionary<string, double> Shape(Size size, double flare, double corner)
	{
		return new Dictionary<string, double>
		{
			["w"] = size.Width,
			["h"] = size.Height,
			["f"] = flare,
			["c"] = corner
		};
	}

	public void Set(IReadOnlyDictionary<string, double> targets)
	{
		foreach (var (text2, num2) in targets)
		{
			Define(text2, num2);
			pending.Remove(text2);
			values[text2].Set(num2);
			p.StopAnimation(text2);
			p.InsertScalar(text2, (float)num2);
		}
		Publish();
	}

	public double Animate(IReadOnlyDictionary<string, double> targets, Spring spring, double now)
	{
		if (queue == null)
		{
			return Start(targets.Select<KeyValuePair<string, double>, (string, double, Spring)>((KeyValuePair<string, double> t) => (Key: t.Key, Value: t.Value, spring: spring)).ToList(), now);
		}
		long timestamp = Stopwatch.GetTimestamp();
		double num = 0.0;
		foreach (var (text2, num3) in targets)
		{
			Define(text2, num3);
			SpringValue springValue = values[text2];
			if (springValue.Target != num3 || !(springValue.Remaining(now) <= 0.0) || pending.ContainsKey(text2))
			{
				pending[text2] = (num3, spring);
				double num4 = springValue.Value(now) - num3;
				double num5 = springValue.Velocity(now);
				num = Math.Max(num, (num4 == 0.0 && num5 == 0.0) ? 0.0 : spring.SettleTime(num4, num5));
			}
		}
		if (pending.Count > 0 && !flushQueued)
		{
			flushQueued = true;
			askedNow = now;
			askedAt = timestamp;
			if (!queue.TryEnqueue(DispatcherQueuePriority.High, Flush))
			{
				Flush();
			}
		}
		return num;
	}

	private void Flush()
	{
		flushQueued = false;
		if (pending.Count == 0)
		{
			return;
		}
		double now = askedNow + (double)(Stopwatch.GetTimestamp() - askedAt) / (double)Stopwatch.Frequency;
		List<(string, double, Spring)> springs = pending.Select<KeyValuePair<string, (double, Spring)>, (string, double, Spring)>((KeyValuePair<string, (double To, Spring Spring)> kv) => (Key: kv.Key, To: kv.Value.To, Spring: kv.Value.Spring)).ToList();
		pending.Clear();
		try
		{
			Start(springs, now);
		}
		catch (Exception ex) when (((ex is ObjectDisposedException || ex is COMException) ? 1 : 0) != 0)
		{
			Log.Warn("island: a spring started after the island went: " + ex.Message);
		}
	}

	private double Start(List<(string Name, double To, Spring Spring)> springs, double now)
	{
		LastStart = now;
		double num = 0.0;
		foreach (var (text, num2, with) in springs)
		{
			Define(text, num2);
			SpringValue springValue = values[text];
			if (springValue.Target == num2 && springValue.Remaining(now) <= 0.0)
			{
				continue;
			}
			springValue.Retarget(num2, with, now);
			double num3 = springValue.Remaining(now);
			num = Math.Max(num, num3);
			if (num3 <= 0.0)
			{
				p.StopAnimation(text);
				p.InsertScalar(text, (float)num2);
				continue;
			}
			int num4 = Math.Clamp((int)Math.Ceiling(num3 * 120.0), 2, 480);
			ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
			LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
			for (int i = 0; i <= num4; i++)
			{
				scalarKeyFrameAnimation.InsertKeyFrame((float)i / (float)num4, (float)springValue.Value(now + num3 * (double)i / (double)num4), easingFunction);
			}
			scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(num3);
			p.StartAnimation(text, scalarKeyFrameAnimation);
		}
		clock = now - (double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
		Publish();
		return num;
	}

	private void Publish()
	{
		published = new IslandBody(values["w"].Copy(), values["h"].Copy(), values["f"].Copy(), values["c"].Copy(), clock, top, classic);
		IslandVisual.BodyMoved?.Invoke();
	}

	public static void Shown()
	{
		IslandVisual.BodyMoved?.Invoke();
	}
}
