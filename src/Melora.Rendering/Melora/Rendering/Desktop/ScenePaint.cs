using System;
using System.Drawing;
using System.Linq;
using System.Numerics;
using Melora.Desktop;
using Melora.Rendering.M9;
using Vortice;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Direct2D1.Effects;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Windows.UI.Composition;

namespace Melora.Rendering.Desktop;

public sealed class ScenePaint(Graphics g, Fonts fonts)
{
	public const double FillAlpha = 0.85;

	public Graphics Graphics => g;

	public static ID2D1Bitmap1? Bitmap(ID2D1DeviceContext ctx, Artwork? art)
	{
		if (art != null)
		{
			return CoverBitmaps.For(ctx, art);
		}
		return null;
	}

	public static void Artwork(ID2D1DeviceContext ctx, Artwork? art, RectangleF r, Color4 placeholder)
	{
		ID2D1Bitmap1 iD2D1Bitmap = Bitmap(ctx, art);
		if (iD2D1Bitmap == null || art == null)
		{
			Draw.Solid(ctx, placeholder, delegate(ID2D1Brush b)
			{
				ctx.FillRectangle(r, b);
			});
			return;
		}
		float num = Math.Max(r.Width / (float)art.Width, r.Height / (float)art.Height);
		float num2 = (float)art.Width * num;
		float num3 = (float)art.Height * num;
		ctx.PushAxisAlignedClip(r, AntialiasMode.Aliased);
		ctx.DrawBitmap(iD2D1Bitmap, new RawRectF(r.X + (r.Width - num2) / 2f, r.Y + (r.Height - num3) / 2f, r.X + (r.Width + num2) / 2f, r.Y + (r.Height + num3) / 2f), 1f, InterpolationMode.HighQualityCubic, null, null);
		ctx.PopAxisAlignedClip();
	}

	public void Backdrop(ID2D1DeviceContext ctx, double w, double h, Artwork? art)
	{
		RectangleF all = Draw.R(0.0, 0.0, w, h);
		ID2D1Bitmap1 soft = ((art == null) ? null : SoftCover(ctx, art, w, h));
		try
		{
			using ID2D1CommandList iD2D1CommandList = Draw.Record(ctx, delegate(ID2D1DeviceContext c)
			{
				if (soft == null)
				{
					Draw.Solid(c, Draw.W(0.12), delegate(ID2D1Brush b)
					{
						c.FillRectangle(all, b);
					});
				}
				else
				{
					c.DrawBitmap(soft, new RawRectF(0f, 0f, (float)w, (float)h), 1f, InterpolationMode.Linear, null, null);
				}
				Draw.Solid(c, Draw.W(0.0, 0.52), delegate(ID2D1Brush b)
				{
					c.FillRectangle(all, b);
				});
				using (ID2D1RadialGradientBrush brush = Draw.RadialFrom(c, new Vector2((float)(w * 0.3), (float)(h * 0.18)), 0.0, w * 0.65, Draw.W(1.0, 0.07), Draw.W(1.0, 0.0)))
				{
					PrimitiveBlend primitiveBlend = c.PrimitiveBlend;
					c.PrimitiveBlend = PrimitiveBlend.Add;
					c.FillRectangle(all, brush);
					c.PrimitiveBlend = primitiveBlend;
				}
				using ID2D1RadialGradientBrush brush2 = Draw.RadialFrom(c, new Vector2((float)(w / 2.0), (float)(h / 2.0)), h * 0.35, w * 0.78, Draw.W(0.0, 0.0), Draw.W(0.0, 0.55));
				c.FillRectangle(all, brush2);
			});
			ctx.DrawImage(iD2D1CommandList);
			using ID2D1RectangleGeometry shape = ctx.Factory.CreateRectangleGeometry(in all);
			Draw.Grain(ctx, iD2D1CommandList, shape, 0.05);
		}
		finally
		{
			if ((object)soft != null)
			{
				((IDisposable)soft).Dispose();
			}
		}
	}

	private static ID2D1Bitmap1 SoftCover(ID2D1DeviceContext ctx, Artwork art, double w, double h)
	{
		double scale = ctx.Dpi.Width / 96f;
		(int, int) tuple = DesktopLayout.BackdropPixels(w, h, scale);
		int tw = tuple.Item1;
		int th = tuple.Item2;
		ID2D1Bitmap1 iD2D1Bitmap = ctx.CreateBitmap(bitmapProperties: new BitmapProperties1(new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied), 96f, 96f, BitmapOptions.Target), size: new SizeI(tw, th), sourceData: IntPtr.Zero, pitch: 0u);
		ID2D1Image target = ctx.Target;
		Matrix3x2 transform = ctx.Transform;
		Vortice.Mathematics.Size dpi = ctx.Dpi;
		try
		{
			ctx.Target = iD2D1Bitmap;
			ctx.Dpi = new Vortice.Mathematics.Size(96f, 96f);
			ctx.Transform = Matrix3x2.Identity;
			ctx.Clear(Draw.W(0.12));
			using ID2D1CommandList input = Draw.Record(ctx, delegate(ID2D1DeviceContext c)
			{
				Artwork(c, art, Draw.R(0.0, 0.0, tw, th), Draw.W(0.12));
			});
			using GaussianBlur gaussianBlur = new GaussianBlur(ctx);
			gaussianBlur.SetInput(0u, input, true);
			gaussianBlur.StandardDeviation = (float)DesktopLayout.BackdropPixelSigma(scale);
			gaussianBlur.BorderMode = BorderMode.Hard;
			using Saturation saturation = new Saturation(ctx);
			using (ID2D1Image input2 = gaussianBlur.Output)
			{
				saturation.SetInput(0u, input2, true);
			}
			saturation.Value = 1.15f;
			using ID2D1Image image = saturation.Output;
			ctx.DrawImage(image, InterpolationMode.Linear, CompositeMode.SourceCopy);
			return iD2D1Bitmap;
		}
		finally
		{
			ctx.Target = target;
			ctx.Dpi = dpi;
			ctx.Transform = transform;
			target?.Dispose();
		}
	}

	public void Sleeve(ID2D1DeviceContext ctx, double side, double k, Artwork? art, double margin)
	{
		Draw.WithShadow(ctx, Draw.W(0.0, 0.6), 22.0 * k, 12.0 * k, 18.0 * k, delegate(ID2D1DeviceContext c)
		{
			RectangleF r = Draw.R(margin, margin, side, side);
			ID2D1Geometry shape = Draw.RoundRect(c, r, 2.5 * k);
			try
			{
				Draw.Clipped(c, shape, delegate
				{
					Draw.Grained(c, shape, 0.09, delegate(ID2D1DeviceContext cc)
					{
						Artwork(cc, art, r, Draw.W(0.22));
						using ID2D1LinearGradientBrush brush2 = Draw.Diagonal(cc, r, Draw.W(1.0, 0.1), Draw.W(1.0, 0.0), Draw.W(0.0, 0.16));
						cc.FillRectangle(r, brush2);
					});
				});
				using ID2D1LinearGradientBrush brush = Draw.Diagonal(c, r, Draw.W(1.0, 0.22), Draw.W(1.0, 0.04));
				Draw.BorderRound(c, r, 2.5 * k, brush, 0.8 * k);
			}
			finally
			{
				if ((object)shape != null)
				{
					((IDisposable)shape).Dispose();
				}
			}
		});
	}

	private static Vector2 P(double x, double y, double k, Vector2 o)
	{
		return o + new Vector2((float)(x * k), (float)(y * k));
	}

	private static ID2D1LinearGradientBrush Metal(ID2D1DeviceContext ctx, RectangleF r, double light = 0.78)
	{
		return Draw.Diagonal(ctx, r, Draw.W(light), Draw.W(light - 0.3), Draw.W(light - 0.12));
	}

	private static RectangleF Centred(Vector2 c, double w, double h)
	{
		return Draw.R((double)c.X - w / 2.0, (double)c.Y - h / 2.0, w, h);
	}

	public void Deck(ID2D1DeviceContext ctx, double k, Vector2 o, bool playing)
	{
		Draw.WithShadow(ctx, Draw.W(0.0, 0.6), 26.0 * k, 14.0 * k, 20.0 * k, delegate(ID2D1DeviceContext c)
		{
			RectangleF r2 = Draw.R(o.X, o.Y, 600.0 * k, 470.0 * k);
			using ID2D1Geometry shape = Draw.RoundRect(c, r2, 16.0 * k);
			Draw.Grained(c, shape, 0.07, delegate(ID2D1DeviceContext cc)
			{
				using ID2D1LinearGradientBrush brush2 = Draw.Diagonal(cc, r2, Draw.W(0.19), Draw.W(0.115), Draw.W(0.085));
				Draw.FillRound(cc, r2, 16.0 * k, brush2);
			});
			using ID2D1LinearGradientBrush brush = Draw.Diagonal(c, r2, Draw.W(1.0, 0.2), Draw.W(1.0, 0.03), Draw.W(0.0, 0.5));
			Draw.BorderRound(c, r2, 16.0 * k, brush, 1.4 * k);
		});
		double[] array = new double[2] { 110.0, 450.0 };
		foreach (double x in array)
		{
			RectangleF r = Centred(P(x, 4.0, k, o), 46.0 * k, 8.0 * k);
			Draw.Solid(ctx, Draw.W(0.06), delegate(ID2D1Brush b)
			{
				Draw.FillRound(ctx, r, 1.5 * k, b);
			});
			Draw.Solid(ctx, Draw.W(1.0, 0.08), delegate(ID2D1Brush b)
			{
				Draw.BorderRound(ctx, r, 1.5 * k, b, 0.6 * k);
			});
		}
		Draw.WithShadow(ctx, Draw.W(0.0, 0.5), 1.5 * k, 1.0 * k, 1.5 * k, delegate(ID2D1DeviceContext c)
		{
			RectangleF r2 = Centred(P(62.0, 432.0, k, o), 62.0 * k, 26.0 * k);
			using ID2D1LinearGradientBrush brush = Metal(c, r2, 0.62);
			Draw.FillRound(c, r2, 4.0 * k, brush);
			Draw.Solid(c, Draw.W(0.0, 0.45), delegate(ID2D1Brush b)
			{
				Draw.BorderRound(c, r2, 4.0 * k, b, 0.8 * k);
			});
		});
		string[] speeds = new string[2] { "33", "45" };
		for (int i = 0; i < 2; i++)
		{
			double x2 = 124 + i * 40;
			Draw.WithShadow(ctx, Draw.W(0.0, 0.5), 1.2 * k, 0.8 * k, 1.2 * k, delegate(ID2D1DeviceContext c)
			{
				RectangleF r2 = Centred(P(x2, 436.0, k, o), 32.0 * k, 17.0 * k);
				using ID2D1LinearGradientBrush brush = Metal(c, r2, 0.55);
				Draw.FillRound(c, r2, 3.0 * k, brush);
				IDWriteTextLayout layout = Draw.Text(fonts, g.DWrite, speeds[i], 7.5 * k, Weight.Semibold, r2.Width, TextAlignment.Center);
				try
				{
					layout.ParagraphAlignment = ParagraphAlignment.Center;
					layout.MaxHeight = r2.Height;
					Draw.Solid(c, Draw.W(0.0, 0.55), delegate(ID2D1Brush b)
					{
						c.DrawTextLayout(new Vector2(r2.X, r2.Y), layout, b);
					});
				}
				finally
				{
					if ((object)layout != null)
					{
						((IDisposable)layout).Dispose();
					}
				}
			});
			bool num2 = i == 0 && playing;
			Vector2 dot = P(x2, 420.0, k, o);
			if (num2)
			{
				Draw.WithShadow(ctx, Draw.C(1.0, 0.4, 0.15), 3.0 * k, 0.0, 0.0, delegate(ID2D1DeviceContext c)
				{
					Draw.Solid(c, Draw.C(1.0, 0.45, 0.2), delegate(ID2D1Brush b)
					{
						Draw.FillCircle(c, dot, 1.6 * k, b);
					});
				});
			}
			else
			{
				Draw.Solid(ctx, Draw.W(0.2), delegate(ID2D1Brush b)
				{
					Draw.FillCircle(ctx, dot, 1.6 * k, b);
				});
			}
		}
		if (playing)
		{
			Draw.WithShadow(ctx, Draw.C(1.0, 0.0, 0.0, 0.5), 6.0 * k, 0.0, 0.0, Lamp);
		}
		else
		{
			Lamp(ctx);
		}
		RectangleF slot = Centred(P(566.0, 352.0, k, o), 9.0 * k, 176.0 * k);
		Draw.Solid(ctx, Draw.W(0.0, 0.85), delegate(ID2D1Brush b)
		{
			Draw.FillRound(ctx, slot, 3.0 * k, b);
		});
		Draw.Solid(ctx, Draw.W(1.0, 0.07), delegate(ID2D1Brush b)
		{
			Draw.BorderRound(ctx, slot, 3.0 * k, b, 0.6 * k);
		});
		for (int num3 = 0; num3 < 9; num3++)
		{
			RectangleF tick = Centred(P(548.0, 282.0 + (double)num3 * 17.5, k, o), (double)((num3 == 4) ? 10 : 6) * k, 0.8 * k);
			Draw.Solid(ctx, Draw.W(1.0, (num3 == 4) ? 0.35 : 0.16), delegate(ID2D1Brush b)
			{
				ctx.FillRectangle(tick, b);
			});
		}
		Draw.WithShadow(ctx, Draw.W(0.0, 0.55), 2.0 * k, 1.5 * k, 2.5 * k, delegate(ID2D1DeviceContext c)
		{
			RectangleF r2 = Centred(P(566.0, 352.0, k, o), 30.0 * k, 15.0 * k);
			using ID2D1LinearGradientBrush brush = Metal(c, r2, 0.7);
			Draw.FillRound(c, r2, 2.5 * k, brush);
			Draw.Solid(c, Draw.W(0.0, 0.5), delegate(ID2D1Brush b)
			{
				c.FillRectangle(Centred(P(566.0, 352.0, k, o), 30.0 * k, 1.0 * k), b);
			});
		});
		RectangleF rest = Centred(P(DesktopLayout.Pivot.X, DesktopLayout.Pivot.Y + 214f, k, o), 16.0 * k, 24.0 * k);
		Draw.Solid(ctx, Draw.W(0.07), delegate(ID2D1Brush b)
		{
			Draw.FillRound(ctx, rest, 3.0 * k, b);
		});
		Draw.Solid(ctx, Draw.W(1.0, 0.1), delegate(ID2D1Brush b)
		{
			Draw.BorderRound(ctx, rest, 3.0 * k, b, 0.6 * k);
		});
		Draw.WithShadow(ctx, Draw.W(0.0, 0.5), 1.5 * k, 1.5 * k, 2.0 * k, delegate(ID2D1DeviceContext c)
		{
			Vector2 vector = P(DesktopLayout.Pivot.X + 50f, DesktopLayout.Pivot.Y + 120f, k, o);
			Matrix3x2 transform = c.Transform;
			c.Transform = Matrix3x2.CreateRotation(-(float)Math.PI / 6f, vector) * transform;
			RectangleF r2 = Centred(vector, 6.0 * k, 30.0 * k);
			using ID2D1LinearGradientBrush brush = Metal(c, r2, 0.7);
			Draw.FillRound(c, r2, 3.0 * k, brush);
			c.Transform = transform;
		});
		double pr = 200.0 * k;
		Vector2 spindle = P(DesktopLayout.Spindle.X, DesktopLayout.Spindle.Y, k, o);
		Draw.Blurred(ctx, 3.0 * k, opaque: false, delegate(ID2D1DeviceContext c)
		{
			Draw.Solid(c, Draw.W(0.0, 0.7), delegate(ID2D1Brush b)
			{
				Draw.FillCircle(c, spindle, pr + 3.0 * k, b);
			});
		});
		double[] source = new double[7] { 0.75, 0.42, 0.8, 0.38, 0.72, 0.45, 0.75 };
		Draw.Conic(ctx, spindle, pr, 0.0, source.Select((double v, int num4) => ((double)num4 / 6.0, Draw.W(v))).ToArray());
		void Lamp(ID2D1DeviceContext c)
		{
			Vector2 at = P(32.0, 392.0, k, o);
			Draw.Solid(c, Draw.W(0.08), delegate(ID2D1Brush b)
			{
				Draw.FillCircle(c, at, 11.0 * k, b);
			});
			Draw.Solid(c, playing ? Draw.C(1.0, 0.22, 0.15, 0.85) : Draw.W(0.15), delegate(ID2D1Brush b)
			{
				Draw.FillCircle(c, at, 7.0 * k, b);
			});
			RectangleF r2 = Centred(at, 22.0 * k, 22.0 * k);
			using ID2D1LinearGradientBrush brush = Metal(c, r2, 0.6);
			Draw.BorderCircle(c, at, 11.0 * k, brush, 2.0 * k);
		}
	}

	public static void StrobeDots(ID2D1DeviceContext ctx, Vector2 c, double radius, double dot)
	{
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(Draw.W(0.22));
		for (int i = 0; i < 120; i++)
		{
			double num = (double)i / 120.0 * 2.0 * Math.PI;
			Draw.FillCircle(ctx, c + new Vector2((float)(radius * Math.Cos(num)), (float)(radius * Math.Sin(num))), dot / 2.0, brush);
		}
	}

	public static void Label(ID2D1DeviceContext ctx, Vector2 c, double k, Artwork? art)
	{
		double r = 62.0 * k;
		using ID2D1Geometry shape = Draw.Circle(ctx, c, r);
		Draw.Clipped(ctx, shape, delegate
		{
			Artwork(ctx, art, Centred(c, 2.0 * r, 2.0 * r), Draw.W(0.35));
			Draw.Solid(ctx, Draw.W(0.0, 0.35), delegate(ID2D1Brush b)
			{
				Draw.BorderCircle(ctx, c, r, b, 1.5 * k);
			});
			Draw.Solid(ctx, Draw.W(1.0, 0.7), delegate(ID2D1Brush b)
			{
				Draw.FillRound(ctx, Centred(c + new Vector2(0f, (float)(-44.0 * k)), 10.0 * k, 2.0 * k), 1.0 * k, b);
			});
		});
	}

	public static void Vinyl(ID2D1DeviceContext ctx, Vector2 c, double outer, double k, Color4 vinyl)
	{
		Draw.Solid(ctx, vinyl, delegate(ID2D1Brush b)
		{
			Draw.FillCircle(ctx, c, outer, b);
		});
		uint num = 12345u;
		double r = outer - 4.0 * k;
		double[] source = new double[5] { 0.92, 0.8, 0.67, 0.55, 0.46 };
		using (ID2D1SolidColorBrush iD2D1SolidColorBrush = ctx.CreateSolidColorBrush(Draw.W(1.0, 0.0)))
		{
			bool flag;
			for (; r > outer * 0.4; r -= (flag ? (2.4 * k) : (0.85 * k)))
			{
				num ^= num << 13;
				num ^= num >> 17;
				num ^= num << 5;
				double num2 = (double)(num % 100) / 100.0;
				flag = source.Any((double x) => Math.Abs(r / outer - x) < 0.006);
				iD2D1SolidColorBrush.Color = Draw.W(1.0, flag ? 0.085 : (0.014 + 0.03 * num2));
				ctx.DrawEllipse(new Ellipse(in c, (float)r, (float)r), iD2D1SolidColorBrush, (float)(flag ? (1.4 * k) : (0.5 * k)));
			}
			iD2D1SolidColorBrush.Color = Draw.W(1.0, 0.09);
			ctx.DrawEllipse(new Ellipse(in c, (float)(outer - 0.8 * k), (float)(outer - 0.8 * k)), iD2D1SolidColorBrush, (float)(1.2 * k));
		}
		Draw.Conic(ctx, c, outer, 150.0, new(double, Color4)[7]
		{
			(0.0, Draw.W(1.0, 0.0)),
			(0.08, Draw.W(1.0, 0.26)),
			(0.17, Draw.W(1.0, 0.0)),
			(0.5, Draw.W(1.0, 0.0)),
			(0.58, Draw.W(1.0, 0.17)),
			(0.67, Draw.W(1.0, 0.0)),
			(1.0, Draw.W(1.0, 0.0))
		}, add: true);
		using ID2D1Geometry shape = Draw.Circle(ctx, c, outer);
		Draw.Clipped(ctx, shape, delegate
		{
			Vector2 centre = c + new Vector2((float)(0.0 - outer + 2.0 * outer * 0.32), (float)(0.0 - outer + 2.0 * outer * 0.3));
			using ID2D1RadialGradientBrush brush = Draw.Radial(ctx, centre, 200.0 * k, (0.0, Draw.W(1.0, 0.05)), (1.0, Draw.W(1.0, 0.0)));
			PrimitiveBlend primitiveBlend = ctx.PrimitiveBlend;
			ctx.PrimitiveBlend = PrimitiveBlend.Add;
			ctx.FillRectangle(Centred(c, 2.0 * outer, 2.0 * outer), brush);
			ctx.PrimitiveBlend = primitiveBlend;
		});
	}

	public void RecordAndPivot(ID2D1DeviceContext ctx, double k, Vector2 o)
	{
		Vector2 spindle = P(DesktopLayout.Spindle.X, DesktopLayout.Spindle.Y, k, o);
		using (ID2D1Geometry shape = Draw.Ring(ctx, spindle, 190.0 * k, 62.0 * k))
		{
			Draw.Clipped(ctx, shape, delegate
			{
				Vinyl(ctx, spindle, 190.0 * k, k, Draw.W(0.04));
			});
		}
		Spindle(ctx, spindle, k);
		Vector2 pivot = P(DesktopLayout.Pivot.X, DesktopLayout.Pivot.Y, k, o);
		Draw.WithShadow(ctx, Draw.W(0.0, 0.55), 5.0 * k, 4.0 * k, 6.0 * k, delegate(ID2D1DeviceContext c)
		{
			using ID2D1LinearGradientBrush brush = Metal(c, Centred(pivot, 72.0 * k, 72.0 * k), 0.74);
			Draw.FillCircle(c, pivot, 36.0 * k, brush);
		});
		Draw.Solid(ctx, Draw.W(0.0, 0.35), delegate(ID2D1Brush b)
		{
			Draw.BorderCircle(ctx, pivot, 30.0 * k, b, 1.0 * k);
		});
		Draw.Solid(ctx, Draw.W(0.12), delegate(ID2D1Brush b)
		{
			Draw.FillCircle(ctx, pivot, 22.0 * k, b);
		});
		Draw.Solid(ctx, Draw.W(1.0, 0.1), delegate(ID2D1Brush b)
		{
			Draw.BorderCircle(ctx, pivot, 22.0 * k, b, 0.8 * k);
		});
		Vector2 dial = pivot + new Vector2((float)(-30.0 * k), (float)(-44.0 * k));
		Draw.WithShadow(ctx, Draw.W(0.0, 0.5), 1.5 * k, 1.0 * k, 1.5 * k, delegate(ID2D1DeviceContext c)
		{
			using ID2D1LinearGradientBrush brush = Metal(c, Centred(dial, 22.0 * k, 22.0 * k), 0.68);
			Draw.FillCircle(c, dial, 11.0 * k, brush);
		});
	}

	private static void Spindle(ID2D1DeviceContext ctx, Vector2 c, double k)
	{
		Draw.WithShadow(ctx, Draw.W(0.0, 0.6), 1.0 * k, 1.0 * k, 1.2 * k, delegate(ID2D1DeviceContext cc)
		{
			RectangleF rectangleF = Centred(c, 9.0 * k, 9.0 * k);
			using ID2D1RadialGradientBrush brush = Draw.Radial(cc, new Vector2(rectangleF.X + rectangleF.Width * 0.35f, rectangleF.Y + rectangleF.Height * 0.35f), 5.0 * k, (0.0, Draw.W(0.95)), (1.0, Draw.W(0.5)));
			Draw.FillCircle(cc, c, 4.5 * k, brush);
		});
	}

	public static void Tonearm(ID2D1DeviceContext ctx, double k, Vector2 o)
	{
		double num = 300.0 - 34.0;
		double x = DesktopLayout.ArmPivot.X;
		double num2 = DesktopLayout.ArmPivot.Y;
		RectangleF weight = Centred(At(x, num2 - 44.0), 34.0 * k, 34.0 * k);
		using (ID2D1LinearGradientBrush brush = Draw.Across(ctx, weight, Draw.W(0.3), Draw.W(0.75), Draw.W(0.35)))
		{
			Draw.FillRound(ctx, weight, 4.0 * k, brush);
		}
		double num3 = 19.2;
		double y0 = (double)weight.Y + ((double)weight.Height - num3 * k) / 2.0;
		int i;
		for (i = 0; i < 6; i++)
		{
			Draw.Solid(ctx, Draw.W(0.0, 0.25), delegate(ID2D1Brush b)
			{
				ctx.FillRectangle(Draw.R(weight.X, y0 + (double)i * 3.7 * k, weight.Width, 0.7 * k), b);
			});
		}
		RectangleF r = Centred(At(x, num2 - 30.0 + (num + 30.0) / 2.0), 7.0 * k, (num + 30.0) * k);
		using (ID2D1LinearGradientBrush brush2 = Draw.Across(ctx, r, Draw.W(0.45), Draw.W(0.95), Draw.W(0.5)))
		{
			Draw.FillRound(ctx, r, 3.5 * k, brush2);
		}
		RectangleF rectangleF = Centred(At(x, num2), 24.0 * k, 24.0 * k);
		using (ID2D1RadialGradientBrush brush3 = Draw.Radial(ctx, new Vector2(rectangleF.X + rectangleF.Width * 0.35f, rectangleF.Y + rectangleF.Height * 0.3f), 14.0 * k, (0.0, Draw.W(0.85)), (1.0, Draw.W(0.35))))
		{
			Draw.FillCircle(ctx, At(x, num2), 12.0 * k, brush3);
		}
		Vector2 head = At(x, num2 + num + 18.0);
		Matrix3x2 transform = ctx.Transform;
		ctx.Transform = Matrix3x2.CreateRotation(0.38397244f, head) * transform;
		RectangleF shell = Centred(head, 20.0 * k, 44.0 * k);
		Draw.Solid(ctx, Draw.W(0.16), delegate(ID2D1Brush b)
		{
			Draw.FillRound(ctx, shell, 3.0 * k, b);
		});
		Draw.Solid(ctx, Draw.W(1.0, 0.18), delegate(ID2D1Brush b)
		{
			Draw.BorderRound(ctx, shell, 3.0 * k, b, 0.7 * k);
		});
		RectangleF cart = Centred(head + new Vector2(0f, (float)(8.0 * k)), 14.0 * k, 20.0 * k);
		Draw.Solid(ctx, Draw.W(0.05), delegate(ID2D1Brush b)
		{
			Draw.FillRound(ctx, cart, 2.0 * k, b);
		});
		Draw.Solid(ctx, Draw.C(0.75, 0.2, 0.15), delegate(ID2D1Brush b)
		{
			ctx.FillRectangle(Centred(head + new Vector2(0f, (float)(2.0 * k)), 12.0 * k, 3.0 * k), b);
		});
		Draw.Solid(ctx, Draw.W(0.7), delegate(ID2D1Brush b)
		{
			Draw.FillRound(ctx, Centred(head + new Vector2((float)(14.0 * k), (float)(-10.0 * k)), 14.0 * k, 3.0 * k), 1.5 * k, b);
		});
		ctx.Transform = transform;
		Vector2 At(double x2, double y1)
		{
			return P(x2, y1, k, o);
		}
	}

	public static void TonearmShadow(ID2D1DeviceContext ctx, double k, Vector2 o, bool playing)
	{
		using ID2D1CommandList content = Draw.Record(ctx, delegate(ID2D1DeviceContext c)
		{
			Tonearm(c, k, o);
		});
		Draw.Shadow(ctx, content, Draw.W(0.0, playing ? 0.5 : 0.38), (playing ? 3.5 : 7.0) * k, 0.0, 0.0);
	}

	public static void Disc(ID2D1DeviceContext ctx, Vector2 c, double disc, Rgb vinyl, double sceneK)
	{
		double k = disc / 380.0;
		Draw.WithShadow(ctx, Draw.W(0.0, 0.5), 16.0 * sceneK, 10.0 * sceneK, 14.0 * sceneK, delegate(ID2D1DeviceContext cc)
		{
			Vinyl(cc, c, disc / 2.0, k, Draw.C(vinyl));
		});
	}

	public static void DiscDot(ID2D1DeviceContext ctx, Vector2 c, double disc)
	{
		Draw.Solid(ctx, Draw.W(0.04), delegate(ID2D1Brush b)
		{
			Draw.FillCircle(ctx, c, 4.5 * disc / 380.0, b);
		});
	}

	public void Caption(ID2D1DeviceContext ctx, Vector2 o, double width, double k, bool centred, string title, string artist, string gone, string left, double fraction)
	{
		Draw.WithShadow(ctx, Draw.W(0.0, 0.25), 10.0 * k, 0.0, 0.0, delegate(ID2D1DeviceContext c)
		{
			TextAlignment align = (centred ? TextAlignment.Center : TextAlignment.Leading);
			double y = o.Y;
			IDWriteTextLayout t = Draw.Text(fonts, g.DWrite, title, 27.0 * k, Weight.Semibold, width, align);
			try
			{
				Draw.Solid(c, Draw.W(1.0, 0.95), delegate(ID2D1Brush b)
				{
					c.DrawTextLayout(new Vector2(o.X, (float)y), t, b);
				});
				y += (double)t.Metrics.Height + 4.0 * k;
			}
			finally
			{
				if ((object)t != null)
				{
					((IDisposable)t).Dispose();
				}
			}
			IDWriteTextLayout a = Draw.Text(fonts, g.DWrite, artist, 17.0 * k, Weight.Regular, width, align);
			try
			{
				Draw.Solid(c, Draw.W(1.0, 0.6), delegate(ID2D1Brush b)
				{
					c.DrawTextLayout(new Vector2(o.X, (float)y), a, b);
				});
				y += (double)a.Metrics.Height + 4.0 * k + 12.0 * k;
			}
			finally
			{
				if ((object)a != null)
				{
					((IDisposable)a).Dispose();
				}
			}
			RectangleF line = Draw.R(o.X, y, width, 3.0 * k);
			Draw.Solid(c, Draw.W(1.0, 0.16), delegate(ID2D1Brush b)
			{
				Draw.FillRound(c, line, 1.5 * k, b);
			});
			if (fraction > 0.0)
			{
				Draw.Solid(c, Draw.W(1.0, 0.85), delegate(ID2D1Brush b)
				{
					Draw.FillRound(c, Draw.R(o.X, y, width * Math.Clamp(fraction, 0.0, 1.0), 3.0 * k), 1.5 * k, b);
				});
			}
			y += 3.0 * k + 7.0 * k;
			IDWriteTextLayout gl = Draw.Text(fonts, g.DWrite, gone, 11.0 * k, Weight.Medium, width, TextAlignment.Leading, tabular: true);
			try
			{
				IDWriteTextLayout ll = Draw.Text(fonts, g.DWrite, left, 11.0 * k, Weight.Medium, width, TextAlignment.Trailing, tabular: true);
				try
				{
					Draw.Solid(c, Draw.W(1.0, 0.45), delegate(ID2D1Brush b)
					{
						c.DrawTextLayout(new Vector2(o.X, (float)y), gl, b);
						c.DrawTextLayout(new Vector2(o.X, (float)y), ll, b);
					});
				}
				finally
				{
					if ((object)ll != null)
					{
						((IDisposable)ll).Dispose();
					}
				}
			}
			finally
			{
				if ((object)gl != null)
				{
					((IDisposable)gl).Dispose();
				}
			}
		});
	}

	public SceneRect CaptionLine(Vector2 o, double width, double k, string title, string artist)
	{
		double num = o.Y;
		using (IDWriteTextLayout iDWriteTextLayout = Draw.Text(fonts, g.DWrite, title, 27.0 * k, Weight.Semibold, width))
		{
			num += (double)iDWriteTextLayout.Metrics.Height + 4.0 * k;
		}
		using (IDWriteTextLayout iDWriteTextLayout2 = Draw.Text(fonts, g.DWrite, artist, 17.0 * k, Weight.Regular, width))
		{
			num += (double)iDWriteTextLayout2.Metrics.Height + 4.0 * k + 12.0 * k;
		}
		return new SceneRect(o.X, num, width, 3.0 * k);
	}

	public static void AuraCover(ID2D1DeviceContext ctx, double side, double k, Artwork? art, Rgb deep, double margin)
	{
		Draw.WithShadow(ctx, Draw.C(deep, 0.7), 44.0 * k, 0.0, 26.0 * k, delegate(ID2D1DeviceContext c)
		{
			RectangleF r = Draw.R(margin, margin, side, side);
			using ID2D1Geometry shape = Draw.RoundRect(c, r, 22.0 * k);
			Draw.Clipped(c, shape, delegate
			{
				Artwork(c, art, r, Draw.W(0.3));
			});
			Draw.Solid(c, Draw.W(1.0, 0.14), delegate(ID2D1Brush b)
			{
				Draw.BorderRound(c, r, 22.0 * k, b, 1.0 * k);
			});
		});
	}

	public static void FloatingCover(ID2D1DeviceContext ctx, double side, Artwork? art, double margin)
	{
		Draw.WithShadow(ctx, Draw.W(0.0, 0.5), side * 0.12, 0.0, side * 0.07, delegate(ID2D1DeviceContext c)
		{
			RectangleF r = Draw.R(margin, margin, side, side);
			using ID2D1Geometry shape = Draw.RoundRect(c, r, side * 0.2);
			Draw.Clipped(c, shape, delegate
			{
				Artwork(c, art, r, Draw.W(0.3));
			});
		});
	}

	public static CompositionDrawingSurface FloatingCoverSurface(Graphics g, Artwork? art, double side, double margin, double scale)
	{
		int px = (int)Math.Ceiling((side + 2.0 * margin) * scale);
		byte[] pixels = M9Art.Offscreen(g, px, px, delegate(ID2D1DeviceContext ctx)
		{
			ctx.Dpi = new Vortice.Mathematics.Size((float)(96.0 * scale), (float)(96.0 * scale));
			FloatingCover(ctx, side, art, margin);
		});
		return g.Surface(new Vector2(px, px), delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1Bitmap1 image = Draw.Bitmap(ctx, pixels, px, px);
			ctx.DrawImage(image);
		}, "FloatingCoverSurface");
	}

	public static void AuraBase(ID2D1DeviceContext ctx, double w, double h)
	{
		Draw.Solid(ctx, Draw.W(0.08), delegate(ID2D1Brush b)
		{
			ctx.FillRectangle(Draw.R(0.0, 0.0, w, h), b);
		});
	}

	public static void AuraVeil(ID2D1DeviceContext ctx, double w, double h)
	{
		RectangleF all = Draw.R(0.0, 0.0, w, h);
		Draw.Solid(ctx, Draw.W(0.0, 0.21243523316062177), delegate(ID2D1Brush b)
		{
			ctx.FillRectangle(all, b);
		});
		Draw.Dither(ctx, all, 0.07);
		using ID2D1RadialGradientBrush brush = Draw.RadialFrom(ctx, new Vector2((float)(w / 2.0), (float)(h / 2.0)), h * 0.3, w * 0.75, Draw.W(0.0, 0.0), Draw.W(0.0, 0.4));
		ctx.FillRectangle(all, brush);
	}

	public static void AuraCopy(ID2D1DeviceContext ctx, Artwork art, double side, bool soft)
	{
		float n = 96f;
		using ID2D1CommandList input = Draw.Record(ctx, delegate(ID2D1DeviceContext c)
		{
			Artwork(c, art, Draw.R(0.0, 0.0, n, n), Draw.W(0.3));
		});
		using GaussianBlur gaussianBlur = new GaussianBlur(ctx);
		gaussianBlur.SetInput(0u, input, true);
		gaussianBlur.StandardDeviation = 7f;
		gaussianBlur.BorderMode = BorderMode.Hard;
		using Saturation saturation = new Saturation(ctx);
		using (ID2D1Image input2 = gaussianBlur.Output)
		{
			saturation.SetInput(0u, input2, true);
		}
		saturation.Value = 1.35f;
		using ID2D1Image image = saturation.Output;
		Matrix3x2 transform = ctx.Transform;
		ctx.Transform = Matrix3x2.CreateScale((float)(side / (double)n)) * transform;
		if (soft)
		{
			using ID2D1RadialGradientBrush opacityBrush = Draw.Radial(ctx, new Vector2(n / 2f, n / 2f), (double)n * 0.5, (0.0, Draw.W(1.0)), (0.32, Draw.W(1.0)), (1.0, Draw.W(1.0, 0.0)));
			LayerParameters1 layerParameters = new LayerParameters1
			{
				ContentBounds = new RawRectF(0f, 0f, n, n),
				MaskTransform = Matrix3x2.Identity,
				Opacity = 1f,
				OpacityBrush = opacityBrush,
				MaskAntialiasMode = AntialiasMode.PerPrimitive
			};
			ctx.PushLayer(layerParameters, null);
		}
		ctx.PushAxisAlignedClip(Draw.R(0.0, 0.0, n, n), AntialiasMode.Aliased);
		ctx.DrawImage(image);
		ctx.PopAxisAlignedClip();
		if (soft)
		{
			ctx.PopLayer();
		}
		ctx.Transform = transform;
	}

	public void Lyrics(ID2D1DeviceContext ctx, Vector2 o, double w, double h, double k, SceneLyrics lyrics, int current, Func<string, string> text)
	{
		using ID2D1LinearGradientBrush opacityBrush = Draw.Linear(ctx, new Vector2(o.X, o.Y), new Vector2(o.X, o.Y + (float)h), Draw.Stops(ctx, AuraLyricsLook.Mask.Select(((double Location, double Alpha) m) => (Location: m.Location, Draw.W(1.0, m.Alpha))).ToArray()));
		LayerParameters1 layerParameters = new LayerParameters1
		{
			ContentBounds = new RawRectF(o.X, o.Y, o.X + (float)w, o.Y + (float)h),
			MaskTransform = Matrix3x2.Identity,
			Opacity = 1f,
			OpacityBrush = opacityBrush,
			MaskAntialiasMode = AntialiasMode.PerPrimitive
		};
		ctx.PushLayer(layerParameters, null);
		Draw.WithShadow(ctx, Draw.W(0.0, 0.25), 8.0 * k, 0.0, 2.0 * k, delegate(ID2D1DeviceContext c)
		{
			if (lyrics.Status == SceneLyricsStatus.Loading)
			{
				double u = 1.6 * k;
				double y = (double)o.Y + h / 2.0;
				int i;
				for (i = 0; i < 3; i++)
				{
					Draw.Solid(c, Draw.W(1.0, 0.45), delegate(ID2D1Brush b)
					{
						Draw.FillCircle(c, new Vector2(o.X + (float)(3.0 * u + (double)(i * 11) * u), (float)y), 3.0 * u, b);
					});
				}
			}
			else
			{
				string messageKey = lyrics.MessageKey;
				if (messageKey != null)
				{
					IDWriteTextLayout m = Draw.Text(fonts, g.DWrite, text(messageKey), 26.0 * k, Weight.Bold, w);
					try
					{
						Draw.Solid(c, Draw.W(1.0, 0.6), delegate(ID2D1Brush b)
						{
							c.DrawTextLayout(new Vector2(o.X, (float)((double)o.Y + (h - (double)m.Metrics.Height) / 2.0)), m, b);
						});
						return;
					}
					finally
					{
						if ((object)m != null)
						{
							((IDisposable)m).Dispose();
						}
					}
				}
				AuraLyricsGrid auraLyricsGrid = AuraLyricsGrid.For(h, k, (double)ctx.Dpi.Width / 96.0);
				double row = auraLyricsGrid.Row;
				double num = (double)o.Y + auraLyricsGrid.Offset(current);
				c.PushAxisAlignedClip(Draw.R(o.X, o.Y, w, h), AntialiasMode.Aliased);
				foreach (SceneLyricLine line in lyrics.Lines)
				{
					double y2 = num + (double)line.Id * row;
					int distance;
					IDWriteTextLayout layout;
					double ty;
					float s;
					if (!(y2 + row < (double)o.Y - row) && !(y2 > (double)o.Y + h + row))
					{
						distance = line.Id - current;
						layout = Draw.Text(fonts, g.DWrite, line.Text, 30.0 * k, Weight.Bold, w);
						try
						{
							ty = y2 + (row - (double)layout.Metrics.Height) / 2.0;
							s = (float)AuraLyricsLook.Scale(distance);
							double num2 = AuraLyricsLook.Blur(distance) * k;
							if (num2 > 0.0)
							{
								Draw.Blurred(c, num2, opaque: false, Row);
							}
							else
							{
								Row(c);
							}
						}
						finally
						{
							if ((object)layout != null)
							{
								((IDisposable)layout).Dispose();
							}
						}
					}
					void Row(ID2D1DeviceContext cc)
					{
						Matrix3x2 transform = cc.Transform;
						cc.Transform = Matrix3x2.CreateScale(s, s, new Vector2(o.X, (float)(y2 + row / 2.0))) * transform;
						Draw.Solid(cc, Draw.W(1.0, AuraLyricsLook.Opacity(distance)), delegate(ID2D1Brush b)
						{
							cc.DrawTextLayout(new Vector2(o.X, (float)ty), layout, b);
						});
						cc.Transform = transform;
					}
				}
				c.PopAxisAlignedClip();
			}
		});
		ctx.PopLayer();
	}

	public void LyricLine(ID2D1DeviceContext ctx, Vector2 o, double w, double row, double k, string line, double blur, double size)
	{
		IDWriteTextLayout layout = Draw.Text(fonts, g.DWrite, line, 30.0 * k, Weight.Bold, w);
		double ty;
		try
		{
			ty = (double)o.Y + (row - (double)layout.Metrics.Height) / 2.0;
			Draw.WithShadow(ctx, Draw.W(0.0, 0.25), 8.0 * k, 0.0, 2.0 * k, delegate(ID2D1DeviceContext c)
			{
				if (blur > 0.0)
				{
					Draw.Blurred(c, blur, opaque: false, Row);
				}
				else
				{
					Row(c);
				}
			});
		}
		finally
		{
			if ((object)layout != null)
			{
				((IDisposable)layout).Dispose();
			}
		}
		void Row(ID2D1DeviceContext cc)
		{
			Matrix3x2 transform = cc.Transform;
			if (size != 1.0)
			{
				cc.Transform = Matrix3x2.CreateScale((float)size, (float)size, new Vector2(o.X, (float)((double)o.Y + row / 2.0))) * transform;
			}
			Draw.Solid(cc, Draw.W(1.0), delegate(ID2D1Brush b)
			{
				cc.DrawTextLayout(new Vector2(o.X, (float)ty), layout, b);
			});
			cc.Transform = transform;
		}
	}
}
