using System.Collections.Generic;
using System.Numerics;
using Melora.Weather;
using Vortice.Direct2D1;
using Vortice.Mathematics;

namespace Melora.Rendering.WallpaperFx;

public static class WeatherPaint
{
	public static void FlakeDot(ID2D1DeviceContext ctx, float size)
	{
		using ID2D1GradientStopCollection gradientStopCollection = ctx.CreateGradientStopCollection(new GradientStop[3]
		{
			new GradientStop(0f, new Color4(1f, 1f, 1f)),
			new GradientStop(0.6f, new Color4(1f, 1f, 1f, 0.9f)),
			new GradientStop(1f, new Color4(1f, 1f, 1f, 0f))
		});
		Vector2 center = new Vector2(size / 2f, size / 2f);
		using ID2D1RadialGradientBrush brush = ctx.CreateRadialGradientBrush(new RadialGradientBrushProperties(in center, Vector2.Zero, size / 2f, size / 2f), gradientStopCollection);
		ctx.FillEllipse(new Ellipse(in center, size / 2f, size / 2f), brush);
	}

	public static void Draw(ID2D1DeviceContext ctx, Precip p, float w, float h, double t, int seed = 1)
	{
		IReadOnlyList<Particle> readOnlyList = WeatherParticles.Make(p, w, h, seed);
		double t2 = WeatherParticles.Frame(t);
		Color4 color = new Color4(0.88235295f, 47f / 51f, 50f / 51f);
		using ID2D1GradientStopCollection gradientStopCollection = ctx.CreateGradientStopCollection(new GradientStop[2]
		{
			new GradientStop(0f, new Color4(color.R, color.G, color.B, 0f)),
			new GradientStop(1f, in color)
		});
		using ID2D1GradientStopCollection gradientStopCollection2 = ctx.CreateGradientStopCollection(new GradientStop[3]
		{
			new GradientStop(0f, new Color4(1f, 1f, 1f)),
			new GradientStop(0.6f, new Color4(1f, 1f, 1f, 0.9f)),
			new GradientStop(1f, new Color4(1f, 1f, 1f, 0f))
		});
		Vector2 vector = Vector2.Normalize(new Vector2(0.2f, 1f));
		foreach (Particle item in readOnlyList)
		{
			var (num, num2) = WeatherParticles.At(item, t2, h);
			if (!item.Flake)
			{
				float num3 = (float)item.Length;
				float num4 = (float)item.Width;
				Vector2 vector2 = new Vector2((float)num + num4 / 2f, (float)num2 + num3 / 2f);
				Vector2 startPoint = vector2 - vector * (num3 / 2f);
				Vector2 endPoint = vector2 + vector * (num3 / 2f);
				using ID2D1LinearGradientBrush iD2D1LinearGradientBrush = ctx.CreateLinearGradientBrush(new LinearGradientBrushProperties(in startPoint, in endPoint), gradientStopCollection);
				iD2D1LinearGradientBrush.Opacity = (float)item.Opacity;
				ctx.DrawLine(in startPoint, in endPoint, iD2D1LinearGradientBrush, num4);
			}
			else
			{
				float num5 = (float)item.Length / 2f;
				Vector2 center = new Vector2((float)num + num5, (float)num2 + num5);
				using ID2D1RadialGradientBrush iD2D1RadialGradientBrush = ctx.CreateRadialGradientBrush(new RadialGradientBrushProperties(in center, Vector2.Zero, num5, num5), gradientStopCollection2);
				iD2D1RadialGradientBrush.Opacity = (float)item.Opacity;
				ctx.FillEllipse(new Ellipse(in center, num5, num5), iD2D1RadialGradientBrush);
			}
		}
	}
}
