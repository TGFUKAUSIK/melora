using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Melora.Keys;
using Melora.Rendering.Desktop;
using Vortice.Direct2D1;
using Vortice.Mathematics;

namespace Melora.Rendering.M9;

public static class BuddyPainter
{
	[Flags]
	public enum Layers
	{
		Halo = 1,
		Lines = 2,
		Cap = 4,
		Extras = 8,
		Label = 0x10,
		All = 0x1F
	}

	public readonly record struct Frame(bool Dip = false, float Jump = 0f, bool Blink = false);

	public static readonly Vector2 Size = new Vector2(112f, 118f);

	public static readonly Vector2 Centre = new Vector2(56f, 49f);

	private const double Sigma = 2.0;

	private const Weight NumberWeight = Weight.Bold;

	private const Weight WordWeight = Weight.Heavy;

	public static void Draw(ID2D1DeviceContext ctx, Sketch s, TypingSpeedModel m, double t, Frame frame = default(Frame), Layers layers = Layers.All, bool label = true)
	{
		KeycapColor c = m.Color;
		BuddyMood mood = m.Mood;
		bool flag = (uint)(mood - 1) <= 1u;
		bool flag2 = flag;
		Matrix3x2 transform = ctx.Transform;
		if (m.Lifted)
		{
			ctx.Transform = Matrix3x2.CreateScale(1.08f, new Vector2(56f, label ? 60 : 49)) * transform;
		}
		Matrix3x2 transform2 = ctx.Transform;
		ctx.Transform = Matrix3x2.CreateTranslation(0f, 0f - frame.Jump) * transform2;
		Vector2 centre = Centre;
		if (flag2 && layers.HasFlag(Layers.Halo))
		{
			float opacity = ((mood == BuddyMood.Record) ? ((float)(0.62 + 0.28 * Math.Sin(t * 4.0))) : 0.8f);
			RectangleF halo = Sketch.R(centre.X - 27f, centre.Y - 27f, 54f, 54f);
			Melora.Rendering.Desktop.Draw.Blurred(ctx, 18.0, opaque: false, delegate(ID2D1DeviceContext d)
			{
				Sketch.FillRound(d, halo, 14f, Sketch.Hex(c.Light, opacity));
			});
		}
		flag = (uint)(mood - 2) <= 1u;
		if (flag && layers.HasFlag(Layers.Lines))
		{
			SpeedLines(ctx, centre + new Vector2(-35f, 0f), Sketch.Hex(c.Light), t);
		}
		if (layers.HasFlag(Layers.Cap))
		{
			Matrix3x2 transform3 = ctx.Transform;
			flag = m.Music;
			if (flag)
			{
				bool flag3 = ((mood == BuddyMood.Typing || mood == BuddyMood.Resting) ? true : false);
				flag = flag3;
			}
			if (flag)
			{
				double a = t * 2.0 * Math.PI * 0.9;
				ctx.Transform = Matrix3x2.CreateRotation((float)(3.0 * Math.Sin(a) * Math.PI / 180.0), centre + new Vector2(0f, 25f)) * Matrix3x2.CreateTranslation(0f, (float)(-1.2 * Math.Abs(Math.Sin(a)))) * transform3;
			}
			Keycap(ctx, s, m, mood, flag2, frame, centre);
			if (m.Music && mood != BuddyMood.Sleepy)
			{
				Headphones(ctx, c, centre);
			}
			ctx.Transform = transform3;
		}
		if (layers.HasFlag(Layers.Extras))
		{
			if (mood == BuddyMood.Celebrating)
			{
				Crown(ctx, s, centre + new Vector2(-9f, -31f));
			}
			if (mood == BuddyMood.Sleepy)
			{
				Snooze(ctx, s, c, centre + new Vector2(24f, -24f), t);
			}
			if (m.NewBest)
			{
				double? celebratedAt = m.CelebratedAt;
				if (celebratedAt.HasValue)
				{
					double valueOrDefault = celebratedAt.GetValueOrDefault();
					Confetti(ctx, s, c, centre, t - valueOrDefault);
				}
			}
		}
		ctx.Transform = transform2;
		if (label && layers.HasFlag(Layers.Label))
		{
			Label(ctx, s, m, c);
		}
		ctx.Transform = transform;
	}

	private static void Keycap(ID2D1DeviceContext ctx, Sketch s, TypingSpeedModel m, BuddyMood mood, bool lit, Frame frame, Vector2 centre)
	{
		KeycapColor c = m.Color;
		RectangleF side = Sketch.R(centre.X - 25f, centre.Y - 25f, 50f, 50f);
		float num = (m.Lifted ? 8 : 3);
		float num2 = (m.Lifted ? 4f : 1.5f);
		float alpha = (m.Lifted ? 0.35f : 0.22f);
		Melora.Rendering.Desktop.Draw.WithShadow(ctx, new Color4(0f, 0f, 0f, alpha), (double)num * 2.0, 0.0, num2, delegate(ID2D1DeviceContext d)
		{
			Sketch.FillRound(d, side, 12f, Sketch.Hex(c.Side));
		});
		Sketch.StrokeRound(ctx, side, 12f, new Color4(0f, 0f, 0f, 0.22f), 0.5f);
		float y = centre.Y - 18.5f + (frame.Dip ? (-1.8f) : (-3.4f));
		RectangleF value = Sketch.R(centre.X - 19.5f, y, 39f, 37f);
		using (ID2D1GradientStopCollection gradientStopCollection = ctx.CreateGradientStopCollection(new GradientStop[2]
		{
			new GradientStop(0f, Sketch.Hex(c.Shine)),
			new GradientStop(1f, Sketch.Hex(c.Top))
		}))
		{
			using ID2D1LinearGradientBrush brush = ctx.CreateLinearGradientBrush(new LinearGradientBrushProperties(new Vector2(0f, value.Y), new Vector2(0f, value.Bottom)), gradientStopCollection);
			ctx.FillRoundedRectangle(new RoundedRectangle
			{
				Rect = value,
				RadiusX = 9f,
				RadiusY = 9f
			}, brush);
		}
		if (lit)
		{
			Sketch.FillRound(ctx, value, 9f, Sketch.Hex(c.Light, 0.16f));
		}
		using (ID2D1GradientStopCollection gradientStopCollection2 = ctx.CreateGradientStopCollection(new GradientStop[2]
		{
			new GradientStop(0f, new Color4(1f, 1f, 1f, 0.32f)),
			new GradientStop(1f, new Color4(1f, 1f, 1f, 0f))
		}))
		{
			using ID2D1LinearGradientBrush brush2 = ctx.CreateLinearGradientBrush(new LinearGradientBrushProperties(new Vector2(0f, value.Y), new Vector2(0f, value.Bottom)), gradientStopCollection2);
			ctx.DrawRoundedRectangle(new RoundedRectangle
			{
				Rect = Sketch.R(value.X + 0.3f, value.Y + 0.3f, value.Width - 0.6f, value.Height - 0.6f),
				RadiusX = 8.7f,
				RadiusY = 8.7f
			}, brush2, 0.6f);
		}
		Vector2 vector;
		switch (mood)
		{
		case BuddyMood.Record:
		case BuddyMood.Fast:
		case BuddyMood.Typing:
			vector = new Vector2(0f, 1.1f);
			break;
		case BuddyMood.Resting:
			vector = new Vector2((float)m.Look.X, (float)m.Look.Y);
			break;
		default:
			vector = Vector2.Zero;
			break;
		}
		Vector2 position = vector;
		Vector2 position2 = new Vector2(centre.X, value.Y + value.Height / 2f);
		Matrix3x2 transform = ctx.Transform;
		ctx.Transform = Matrix3x2.CreateTranslation(position) * Matrix3x2.CreateScale(1.15f) * Matrix3x2.CreateTranslation(position2) * transform;
		if (lit)
		{
			Melora.Rendering.Desktop.Draw.WithShadow(ctx, Sketch.Hex(c.Light, 0.9f), 4.347826086956522, 0.0, 0.0, delegate(ID2D1DeviceContext d)
			{
				Face(d, mood, Sketch.Hex(c.Legend), frame.Blink);
			});
		}
		else
		{
			Face(ctx, mood, Sketch.Hex(c.Legend), frame.Blink);
		}
		ctx.Transform = transform;
	}

	public static void Face(ID2D1DeviceContext ctx, BuddyMood mood, Color4 ink, bool blink, bool cheeks = true)
	{
		ID2D1Factory factory = ctx.Factory;
		using ID2D1SolidColorBrush iD2D1SolidColorBrush = ctx.CreateSolidColorBrush(ink);
		using ID2D1StrokeStyle style = factory.CreateStrokeStyle(new StrokeStyleProperties
		{
			StartCap = CapStyle.Round,
			EndCap = CapStyle.Round,
			LineJoin = LineJoin.Round
		});
		bool flag = cheeks;
		if (flag)
		{
			bool flag2 = ((mood == BuddyMood.Celebrating || mood == BuddyMood.Typing) ? true : false);
			flag = flag2;
		}
		float[] array;
		if (flag)
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(new Color4(1f, 0.42f, 0.5f, 0.38f));
			array = new float[2] { -9.5f, 9.5f };
			foreach (float x in array)
			{
				ctx.FillEllipse(new Ellipse(new Vector2(x, 2.8f), 2.2f, 1.2f), brush);
			}
		}
		array = new float[2] { -6.5f, 6.5f };
		foreach (float x2 in array)
		{
			Vector2 point = new Vector2(x2, -2.6f);
			switch (mood)
			{
			case BuddyMood.Resting:
				Capsule(ctx, point, 3.6f, blink ? 0.8f : 5.4f, iD2D1SolidColorBrush);
				break;
			case BuddyMood.Typing:
				Capsule(ctx, point, 3.6f, blink ? 0.8f : 4.4f, iD2D1SolidColorBrush);
				break;
			case BuddyMood.Fast:
				ctx.FillEllipse(new Ellipse(in point, 1.9f, 1.9f), iD2D1SolidColorBrush);
				break;
			case BuddyMood.Record:
				Star(ctx, point, 3.75f, 1.75f, iD2D1SolidColorBrush, 0.8f);
				break;
			case BuddyMood.Celebrating:
				Line(ctx, point, style, iD2D1SolidColorBrush, 1.5f, (-2.4f, 1.1f), (0f, -1.3f), (2.4f, 1.1f));
				break;
			case BuddyMood.Sleepy:
				Quad(ctx, point, style, iD2D1SolidColorBrush, 1.3f, (x: -2.4f, y: -0.4f), (x: 0f, y: 1.8f), (x: 2.4f, y: -0.4f));
				break;
			case BuddyMood.Lifted:
				ctx.FillEllipse(new Ellipse(in point, 2.4f, 2.4f), iD2D1SolidColorBrush);
				break;
			}
		}
		if (mood == BuddyMood.Fast)
		{
			Line(ctx, new Vector2(-6.5f, -7.4f), style, iD2D1SolidColorBrush, 1.2f, (-2.2f, -0.8f), (2f, 0.6f));
			Line(ctx, new Vector2(6.5f, -7.4f), style, iD2D1SolidColorBrush, 1.2f, (-2f, 0.6f), (2.2f, -0.8f));
		}
		Vector2 point2 = new Vector2(0f, 5f);
		switch (mood)
		{
		case BuddyMood.Resting:
			Quad(ctx, point2, style, iD2D1SolidColorBrush, 1.3f, (x: -2.8f, y: -0.6f), (x: 0f, y: 2f), (x: 2.8f, y: -0.6f));
			break;
		case BuddyMood.Typing:
			OpenSmile(ctx, point2, 2.8f, 4.8f, iD2D1SolidColorBrush);
			break;
		case BuddyMood.Fast:
			Quad(ctx, point2, style, iD2D1SolidColorBrush, 1.4f, (x: -3.4f, y: 0f), (x: 0f, y: 1.6f), (x: 3.4f, y: 0f));
			break;
		case BuddyMood.Celebrating:
		case BuddyMood.Record:
			OpenSmile(ctx, point2, 3.8f, 6.6f, iD2D1SolidColorBrush);
			break;
		case BuddyMood.Sleepy:
			ctx.DrawEllipse(new Ellipse(in point2, 1.3f, 1.3f), iD2D1SolidColorBrush, 1.1f);
			break;
		case BuddyMood.Lifted:
			ctx.DrawEllipse(new Ellipse(in point2, 1.7f, 2f), iD2D1SolidColorBrush, 1.3f);
			break;
		}
	}

	private static void Capsule(ID2D1DeviceContext ctx, Vector2 c, float w, float h, ID2D1Brush b)
	{
		ctx.FillRoundedRectangle(new RoundedRectangle
		{
			Rect = Sketch.R(c.X - w / 2f, c.Y - h / 2f, w, h),
			RadiusX = MathF.Min(w, h) / 2f,
			RadiusY = MathF.Min(w, h) / 2f
		}, b);
	}

	private static void Line(ID2D1DeviceContext ctx, Vector2 at, ID2D1StrokeStyle style, ID2D1Brush b, float width, params (float x, float y)[] pts)
	{
		using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
		using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
		{
			iD2D1GeometrySink.BeginFigure(at + new Vector2(pts[0].x, pts[0].y), FigureBegin.Hollow);
			foreach (var item in pts.Skip(1))
			{
				iD2D1GeometrySink.AddLine(at + new Vector2(item.x, item.y));
			}
			iD2D1GeometrySink.EndFigure(FigureEnd.Open);
			iD2D1GeometrySink.Close();
		}
		ctx.DrawGeometry(iD2D1PathGeometry, b, width, style);
	}

	private static void Quad(ID2D1DeviceContext ctx, Vector2 at, ID2D1StrokeStyle style, ID2D1Brush b, float width, (float x, float y) from, (float x, float y) control, (float x, float y) to)
	{
		using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
		using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
		{
			iD2D1GeometrySink.BeginFigure(at + new Vector2(from.x, from.y), FigureBegin.Hollow);
			iD2D1GeometrySink.AddQuadraticBezier(new QuadraticBezierSegment
			{
				Point1 = at + new Vector2(control.x, control.y),
				Point2 = at + new Vector2(to.x, to.y)
			});
			iD2D1GeometrySink.EndFigure(FigureEnd.Open);
			iD2D1GeometrySink.Close();
		}
		ctx.DrawGeometry(iD2D1PathGeometry, b, width, style);
	}

	private static void OpenSmile(ID2D1DeviceContext ctx, Vector2 at, float w, float d, ID2D1Brush b)
	{
		using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
		using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
		{
			iD2D1GeometrySink.BeginFigure(at + new Vector2(0f - w, -1f), FigureBegin.Filled);
			iD2D1GeometrySink.AddLine(at + new Vector2(w, -1f));
			iD2D1GeometrySink.AddQuadraticBezier(new QuadraticBezierSegment
			{
				Point1 = at + new Vector2(0f, -1f + d),
				Point2 = at + new Vector2(0f - w, -1f)
			});
			iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
			iD2D1GeometrySink.Close();
		}
		ctx.FillGeometry(iD2D1PathGeometry, b);
	}

	private static void Star(ID2D1DeviceContext ctx, Vector2 c, float outer, float inner, ID2D1Brush b, float round = 0f)
	{
		using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
		using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
		{
			for (int i = 0; i < 10; i++)
			{
				float num = ((i % 2 == 0) ? outer : inner);
				float x = -(float)Math.PI / 2f + (float)i * (float)Math.PI / 5f;
				Vector2 vector = c + new Vector2(num * MathF.Cos(x), num * MathF.Sin(x));
				if (i == 0)
				{
					iD2D1GeometrySink.BeginFigure(vector, FigureBegin.Filled);
				}
				else
				{
					iD2D1GeometrySink.AddLine(vector);
				}
			}
			iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
			iD2D1GeometrySink.Close();
		}
		ctx.FillGeometry(iD2D1PathGeometry, b);
		if (round > 0f)
		{
			using (ID2D1StrokeStyle strokeStyle = ctx.Factory.CreateStrokeStyle(new StrokeStyleProperties
			{
				LineJoin = LineJoin.Round
			}))
			{
				ctx.DrawGeometry(iD2D1PathGeometry, b, round, strokeStyle);
				return;
			}
		}
	}

	private static void SpeedLines(ID2D1DeviceContext ctx, Vector2 at, Color4 color, double t)
	{
		for (int i = 0; i < 3; i++)
		{
			double num = (t * 2.2 + (double)i * 0.37) % 1.0;
			float num2 = 7 + i % 2 * 3;
			float num3 = (float)Math.Sin(num * Math.PI);
			Vector2 vector = at + new Vector2((float)((0.0 - num) * 8.0), (i - 1) * 7);
			Sketch.FillRound(ctx, Sketch.R(vector.X - num2 / 2f, vector.Y - 0.9f + 0.4f, num2, 1.8f), 0.9f, new Color4(0f, 0f, 0f, 0.18f * num3));
			Sketch.FillRound(ctx, Sketch.R(vector.X - num2 / 2f, vector.Y - 0.9f, num2, 1.8f), 0.9f, new Color4(color.R, color.G, color.B, num3));
		}
	}

	private static void Headphones(ID2D1DeviceContext ctx, KeycapColor c, Vector2 centre)
	{
		Color4 color = Sketch.Hex(c.Phones ?? c.Light);
		Color4 color2 = ((!c.Phones.HasValue) ? new Color4(0f, 0f, 0f, 0.25f) : new Color4(1f, 1f, 1f, 0.3f));
		using ID2D1StrokeStyle style = ctx.Factory.CreateStrokeStyle(new StrokeStyleProperties
		{
			StartCap = CapStyle.Round,
			EndCap = CapStyle.Round
		});
		using (ID2D1SolidColorBrush b = ctx.CreateSolidColorBrush(color2))
		{
			Quad(ctx, centre, style, b, 3.2f, (x: -26.5f, y: -7f), (x: 0f, y: -53f), (x: 26.5f, y: -7f));
		}
		using (ID2D1SolidColorBrush b2 = ctx.CreateSolidColorBrush(color))
		{
			Quad(ctx, centre, style, b2, 2.2f, (x: -26.5f, y: -7f), (x: 0f, y: -53f), (x: 26.5f, y: -7f));
		}
		float[] array = new float[2] { -26.5f, 26.5f };
		foreach (float num in array)
		{
			RectangleF value = Sketch.R(centre.X + num - 3.25f, centre.Y - 1f - 7f, 6.5f, 14f);
			Sketch.FillRound(ctx, value, 3.2f, color);
			using (ID2D1GradientStopCollection gradientStopCollection = ctx.CreateGradientStopCollection(new GradientStop[2]
			{
				new GradientStop(0f, new Color4(1f, 1f, 1f, 0.22f)),
				new GradientStop(0.5f, new Color4(1f, 1f, 1f, 0f))
			}))
			{
				using ID2D1LinearGradientBrush brush = ctx.CreateLinearGradientBrush(new LinearGradientBrushProperties(new Vector2(0f, value.Y), new Vector2(0f, value.Bottom)), gradientStopCollection);
				ctx.FillRoundedRectangle(new RoundedRectangle
				{
					Rect = value,
					RadiusX = 3.2f,
					RadiusY = 3.2f
				}, brush);
			}
			Sketch.StrokeRound(ctx, value, 3.2f, color2, 0.6f);
		}
	}

	private static void Crown(ID2D1DeviceContext ctx, Sketch s, Vector2 at)
	{
		Matrix3x2 transform = ctx.Transform;
		ctx.Transform = Matrix3x2.CreateRotation((float)Math.PI * -7f / 90f, at) * transform;
		using (ID2D1SolidColorBrush b = ctx.CreateSolidColorBrush(new Color4(0f, 0f, 0f, 0.3f)))
		{
			CrownShape(ctx, at + new Vector2(0f, 0.5f), 13f, b);
		}
		using (ID2D1GradientStopCollection gradientStopCollection = ctx.CreateGradientStopCollection(new GradientStop[2]
		{
			new GradientStop(0f, new Color4(1f, 0.88f, 0.4f)),
			new GradientStop(1f, new Color4(0.98f, 0.66f, 0.16f))
		}))
		{
			using ID2D1LinearGradientBrush b2 = ctx.CreateLinearGradientBrush(new LinearGradientBrushProperties(at - new Vector2(0f, 5.5f), at + new Vector2(0f, 5.5f)), gradientStopCollection);
			CrownShape(ctx, at, 13f, b2);
		}
		ctx.Transform = transform;
	}

	private static void CrownShape(ID2D1DeviceContext ctx, Vector2 c, float size, ID2D1Brush b)
	{
		float k = size / 13f;
		using (ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry())
		{
			using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
			{
				iD2D1GeometrySink.BeginFigure(P(-5.6f, 2.6f), FigureBegin.Filled);
				iD2D1GeometrySink.AddLine(P(-6.6f, -2.9f));
				iD2D1GeometrySink.AddLine(P(-2.9f, -0.2f));
				iD2D1GeometrySink.AddLine(P(0f, -4.4f));
				iD2D1GeometrySink.AddLine(P(2.9f, -0.2f));
				iD2D1GeometrySink.AddLine(P(6.6f, -2.9f));
				iD2D1GeometrySink.AddLine(P(5.6f, 2.6f));
				iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
				iD2D1GeometrySink.Close();
			}
			ctx.FillGeometry(iD2D1PathGeometry, b);
			ctx.FillRoundedRectangle(new RoundedRectangle
			{
				Rect = Sketch.R(c.X - 5.6f * k, c.Y + 3.3f * k, 11.2f * k, 2f * k),
				RadiusX = 0.8f * k,
				RadiusY = 0.8f * k
			}, b);
			(float, float)[] array = new(float, float)[3]
			{
				(-6.6f, -3.3f),
				(0f, -4.9f),
				(6.6f, -3.3f)
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (x, y) = array[i];
				ctx.FillEllipse(new Ellipse(P(x, y), 1.15f * k, 1.15f * k), b);
			}
		}
		Vector2 P(float num, float num2)
		{
			return c + new Vector2(num * k, num2 * k);
		}
	}

	private static void Snooze(ID2D1DeviceContext ctx, Sketch s, KeycapColor c, Vector2 at, double t)
	{
		for (int i = 0; i < 3; i++)
		{
			double num = (t / 2.4 + (double)i / 3.0) % 1.0;
			float size = (float)(7.0 + num * 5.0);
			float num2 = (float)Math.Sin(num * Math.PI);
			Vector2 vector = at + new Vector2((float)(num * 10.0), (float)((0.0 - num) * 16.0));
			Color4 color = Sketch.Hex(c.Light, num2);
			Vector2 vector2 = s.Measure("z", size, Weight.Heavy, FontDesign.Rounded);
			s.Text(ctx, "z", size, Weight.Heavy, vector - vector2 / 2f + new Vector2(0f, 0.6f), new Color4(0f, 0f, 0f, 0.35f * num2), FontDesign.Rounded);
			s.Text(ctx, "z", size, Weight.Heavy, vector - vector2 / 2f, color, FontDesign.Rounded);
		}
	}

	private static void Confetti(ID2D1DeviceContext ctx, Sketch s, KeycapColor c, Vector2 centre, double age)
	{
		if (age < 0.0 || age >= 1.3)
		{
			return;
		}
		Color4[] array = new Color4[4]
		{
			Sketch.Hex(c.Light),
			new Color4(1f, 0.8f, 0.3f),
			new Color4(1f, 0.45f, 0.55f),
			new Color4(1f, 1f, 1f)
		};
		float fade = (float)(1.0 - Math.Max(0.0, (age - 0.7) / 0.6));
		for (int i = 0; i < 12; i++)
		{
			double num = (double)i / 12.0 * 2.0 * Math.PI + ((i % 2 == 0) ? 0.2 : (-0.1));
			double num2 = 30 + i % 3 * 6;
			double num3 = Math.Min(1.0, age);
			double num4 = 1.0 - Math.Pow(1.0 - num3, 3.0);
			Vector2 point = centre + new Vector2((float)(Math.Cos(num) * num2 * num4), (float)(Math.Sin(num) * num2 * num4 + 14.0 * num3 * num3));
			Matrix3x2 transform = ctx.Transform;
			ctx.Transform = Matrix3x2.CreateRotation((float)(age * 300.0 * (double)((i % 2 == 0) ? 1 : (-1)) * Math.PI / 180.0), point) * transform;
			switch (i % 3)
			{
			case 0:
				s.Glyph(ctx, "star.fill", 6f, point, Fade(array[1]));
				break;
			case 1:
			{
				using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(Fade(array[i % 4])))
				{
					ctx.FillEllipse(new Ellipse(in point, 1.6f, 1.6f), brush);
				}
				break;
			}
			default:
				Sketch.FillRound(ctx, Sketch.R(point.X - 1f, point.Y - 2.25f, 2f, 4.5f), 0.6f, Fade(array[(i + 1) % 4]));
				break;
			}
			ctx.Transform = transform;
		}
		Color4 Fade(Color4 x)
		{
			return new Color4(x.R, x.G, x.B, fade);
		}
	}

	private static (List<(string kind, string text, float size, Weight weight, float alpha, float gapAfter)> parts, List<Vector2> sizes, float width) LabelParts(Sketch s, TypingSpeedModel m)
	{
		List<(string, string, float, Weight, float, float)> list = new List<(string, string, float, Weight, float, float)>();
		if (m.NewBest)
		{
			list.Add(("t", "NEW BEST", 6.5f, Weight.Heavy, 0.75f, 4f));
			list.Add(("n", Num(m.Best), 9.5f, Weight.Bold, 1f, 0f));
		}
		else
		{
			float num = (m.Typing ? 1f : 0.75f);
			list.Add(("n", Num(m.Wpm), 9.5f, Weight.Bold, num, 2f));
			list.Add(("t", "WPM", 6f, Weight.Heavy, 0.6f * num, (m.Best > 0) ? 4 : 0));
			if (m.Best > 0)
			{
				list.Add(("d", "", 0f, (Weight)0, 0.25f, 4f));
				list.Add(("c", "", 6f, (Weight)0, 0.7f, 2f));
				list.Add(("n", Num(m.Best), 9.5f, Weight.Bold, 1f, 0f));
			}
		}
		List<Vector2> list2 = list.Select<(string, string, float, Weight, float, float), Vector2>(delegate((string kind, string text, float size, Weight weight, float alpha, float gapAfter) p)
		{
			var (text, _, _, _, _, _) = p;
			if (text == "d")
			{
				return new Vector2(0.6f, 8f);
			}
			return (text == "c") ? new Vector2(7f, 7f) : s.Measure(p.text, p.size, p.weight, FontDesign.Rounded, (p.kind == "t") ? 0.4f : 0f);
		}).ToList();
		float num2 = 14f;
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			num2 += list2[num3].X + list[num3].Item6;
		}
		return (parts: list, sizes: list2, width: num2);
		static string Num(int? v)
		{
			return v?.ToString(CultureInfo.InvariantCulture) ?? "–";
		}
	}

	public static float LabelWidth(Sketch s, TypingSpeedModel m)
	{
		return LabelParts(s, m).width;
	}

	public static IReadOnlyList<(float l, float t, float r, float b)> Parts(TypingSpeedModel m, float labelWidth)
	{
		BuddyMood mood = m.Mood;
		if ((uint)mood <= 1u)
		{
			return new global::_003C_003Ez__ReadOnlySingleElementList<(float, float, float, float)>((0f, 0f, Size.X, Size.Y));
		}
		List<(float, float, float, float)> list = new List<(float, float, float, float)>
		{
			(22f, 12f, 90f, 86f),
			(56f - labelWidth / 2f - 5f, 76f, 56f + labelWidth / 2f + 5f, 102f)
		};
		if ((uint)(mood - 2) <= 1u)
		{
			list.Add((4f, 36f, 32f, 62f));
		}
		if (mood == BuddyMood.Record)
		{
			list.Add((2f, 0f, 110f, 102f));
		}
		if (mood == BuddyMood.Sleepy)
		{
			list.Add((70f, 0f, 102f, 34f));
		}
		return list;
	}

	private static void Label(ID2D1DeviceContext ctx, Sketch s, TypingSpeedModel m, KeycapColor c)
	{
		Color4 legend = Sketch.Hex(c.Legend);
		(List<(string kind, string text, float size, Weight weight, float alpha, float gapAfter)> parts, List<Vector2> sizes, float width) tuple = LabelParts(s, m);
		List<(string, string, float, Weight, float, float)> item = tuple.parts;
		List<Vector2> item2 = tuple.sizes;
		float item3 = tuple.width;
		float num = 16f;
		float num2 = 56f - item3 / 2f;
		float num3 = 80f;
		Matrix3x2 transform = ctx.Transform;
		if (m.NewBest)
		{
			ctx.Transform = Matrix3x2.CreateScale(1.06f, new Vector2(56f, num3 + num / 2f)) * transform;
		}
		RectangleF box = Sketch.R(num2, num3, item3, num);
		Melora.Rendering.Desktop.Draw.WithShadow(ctx, m.NewBest ? Sketch.Hex(c.Light, 0.8f) : new Color4(0f, 0f, 0f, 0.18f), (m.NewBest ? 5.0 : 1.5) * 2.0, 0.0, (!m.NewBest) ? 1 : 0, delegate(ID2D1DeviceContext d)
		{
			Sketch.FillRound(d, box, 8f, Sketch.Hex(c.Side, 0.95f));
		});
		Sketch.StrokeRound(ctx, box, 8f, m.NewBest ? Sketch.Hex(c.Light) : new Color4(0f, 0f, 0f, 0.18f), m.NewBest ? 1f : 0.5f);
		float num4 = num2 + 7f;
		float num5 = num3 + num / 2f;
		for (int num6 = 0; num6 < item.Count; num6++)
		{
			(string, string, float, Weight, float, float) tuple2 = item[num6];
			Vector2 vector = item2[num6];
			var (text, _, _, _, _, _) = tuple2;
			if (!(text == "d"))
			{
				if (text == "c")
				{
					using ID2D1SolidColorBrush b = ctx.CreateSolidColorBrush(A(tuple2.Item5));
					CrownShape(ctx, new Vector2(num4 + 3.5f, num5), 6f, b);
				}
				else
				{
					s.Text(ctx, tuple2.Item2, tuple2.Item3, tuple2.Item4, new Vector2(num4, num5 - vector.Y / 2f + ((tuple2.Item1 == "t") ? 0.6f : 0f)), A(tuple2.Item5), FontDesign.Rounded, tuple2.Item1 == "n", (tuple2.Item1 == "t") ? 0.4f : 0f);
				}
			}
			else
			{
				Sketch.FillRound(ctx, Sketch.R(num4, num5 - 4f, 0.6f, 8f), 0f, A(tuple2.Item5));
			}
			num4 += vector.X + tuple2.Item6;
		}
		ctx.Transform = transform;
		Color4 A(float a)
		{
			return new Color4(legend.R, legend.G, legend.B, a);
		}
	}
}
