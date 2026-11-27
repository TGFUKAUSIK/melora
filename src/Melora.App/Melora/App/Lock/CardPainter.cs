using System;
using System.Drawing;
using System.Linq;
using System.Numerics;
using Melora.Audio;
using Melora.Localization;
using Melora.Lock;
using Melora.Media;
using Melora.Rendering;
using Vortice.Direct2D1;
using Vortice.Direct2D1.Effects;
using Vortice.DirectWrite;

namespace Melora.App.Lock;

internal sealed class CardPainter(LockPainter p)
{
	public void Body(ID2D1DeviceContext ctx, float m, float cu, CardShape shape, CardContent c)
	{
		LockSize lockSize = shape.Base;
		float width = (float)lockSize.Width * cu;
		float height = (float)lockSize.Height * cu;
		float corner = (float)shape.Corner * cu;
		RectangleF r = new RectangleF(m, m, width, height);
		double num = CardLook.Clamp(c.Opacity);
		if (CardLook.HasCard(num))
		{
			p.Shadow(ctx, 10f * cu, 4f * cu, CardLook.CardShadow(num), delegate(ID2D1DeviceContext x)
			{
				using ID2D1SolidColorBrush brush = x.CreateSolidColorBrush(LockPainter.Black(1.0));
				using ID2D1RoundedRectangleGeometry geometry = p.Rounded(r, corner);
				x.FillGeometry(geometry, brush);
			}, andDrawing: false);
			if (num >= 1.0)
			{
				p.CardGlass(ctx, r, corner, cu, c.Glass);
			}
			else
			{
				Faded(ctx, num, delegate
				{
					p.CardGlass(ctx, r, corner, cu, c.Glass);
				});
			}
		}
		Lifted(ctx, cu, num, delegate(ID2D1DeviceContext x)
		{
			Vector2 at = new Vector2(m, m);
			if (c.ShowDevices)
			{
				Devices(x, at, cu, shape, c);
			}
			else if (shape.Roomy)
			{
				Roomy(x, at, cu, c);
			}
			else
			{
				Player(x, at, cu, c);
			}
		});
	}

	private static void Faded(ID2D1DeviceContext ctx, double opacity, Action draw)
	{
		ctx.PushLayer(new LayerParameters1
		{
			ContentBounds = new RectangleF(-100000f, -100000f, 200000f, 200000f),
			MaskAntialiasMode = AntialiasMode.PerPrimitive,
			MaskTransform = Matrix3x2.Identity,
			Opacity = (float)opacity
		}, null);
		draw();
		ctx.PopLayer();
	}

	public void Lifted(ID2D1DeviceContext ctx, float cu, double opacity, Action<ID2D1DeviceContext> draw)
	{
		var (num, num2, num3) = CardLook.Soft(opacity);
		if (num3 <= 0.001)
		{
			p.Shadow(ctx, 2f * cu, 0.5f * cu, 0.35, draw);
			return;
		}
		using ID2D1CommandList iD2D1CommandList = p.Record(draw);
		Shade(ctx, iD2D1CommandList, num * (double)cu, (float)num2 * cu, num3);
		Shade(ctx, iD2D1CommandList, 2f * cu, 0.5f * cu, 0.35);
		ctx.DrawImage(iD2D1CommandList, Vector2.Zero, null, InterpolationMode.Linear, CompositeMode.SourceOver);
	}

	private static void Shade(ID2D1DeviceContext ctx, ID2D1CommandList list, double radius, float y, double alpha)
	{
		using Shadow shadow = new Shadow(ctx)
		{
			BlurStandardDeviation = (float)(radius / 2.0),
			Color = new Vector4(0f, 0f, 0f, (float)alpha)
		};
		shadow.SetInput(0u, list, true);
		ctx.DrawImage(shadow.Output, new Vector2(0f, y), null, InterpolationMode.Linear, CompositeMode.SourceOver);
	}

	public static string Title(Track? t)
	{
		string text = t?.Title;
		if (text == null || text.Length <= 0)
		{
			return Strings.Get("Player.NotPlaying");
		}
		return text;
	}

	public static string Artist(Track? t)
	{
		string text = t?.Artist;
		if (text == null || text.Length <= 0)
		{
			if (!(t == null) && t.Title.Length != 0)
			{
				return "";
			}
			return Strings.Get("Mini.PlaySomething");
		}
		return text;
	}

	private void SongTitle(ID2D1DeviceContext x, float left, float midY, float room, float cu, Track? t, float titleSize, float artistSize)
	{
		using IDWriteTextLayout layout = p.Layout(Title(t), titleSize * cu, Weight.Semibold, FontDesign.Default, room, tabular: false, trim: true);
		using IDWriteTextLayout layout2 = p.Layout(Artist(t), artistSize * cu, Weight.Regular, FontDesign.Default, room, tabular: false, trim: true);
		float num = LockPainter.Height(layout);
		float num2 = LockPainter.Height(layout2);
		float num3 = 1f * cu;
		float num4 = midY - (num + num3 + num2) / 2f;
		p.Text(x, layout, new Vector2(left, num4), LockPainter.White(1.0));
		p.Text(x, layout2, new Vector2(left, num4 + num + num3), LockPainter.White(0.75));
	}

	private void Player(ID2D1DeviceContext x, Vector2 at, float cu, CardContent c)
	{
		Track track = c.Track;
		float num = at.X + 10f * cu;
		float num2 = at.Y + 8f * cu;
		float num3 = 184f * cu;
		float num4 = num + 42f * cu;
		SongTitle(x, num4, num2 + 17f * cu, num + num3 - num4, cu, track, 10.5f, 9.5f);
		float y = num2 + 64f * cu;
		float num5 = num + num3 / 2f;
		bool flag = track?.Video ?? false;
		p.Glyph(x, flag ? "gobackward.15" : "backward.fill", 9f * cu, new Vector2(num5 - 36f * cu, y), LockPainter.White(1.0));
		p.Glyph(x, ((object)track != null && track.Playing) ? "pause.fill" : "play.fill", 11f * cu, new Vector2(num5, y), LockPainter.White(1.0));
		p.Glyph(x, flag ? "goforward.15" : "forward.fill", 9f * cu, new Vector2(num5 + 36f * cu, y), LockPainter.White(1.0));
		if (c.Output)
		{
			OutputButton(x, new Vector2(num + num3 - 10f * cu, y), cu, c, highlighted: false);
		}
	}

	private void Roomy(ID2D1DeviceContext x, Vector2 at, float cu, CardContent c)
	{
		Track track = c.Track;
		LockInsets barePadding = LockLayout.BarePadding;
		float num = at.X + (float)barePadding.Leading * cu;
		float num2 = at.Y + (float)barePadding.Top * cu;
		float num3 = (float)(204.0 - barePadding.Leading - barePadding.Trailing) * cu;
		float num4 = num + 43f * cu;
		SongTitle(x, num4, num2 + 18f * cu, num + num3 - 4f * cu - 7.5f * cu - 4f * cu - num4, cu, track, 9.5f, 8.5f);
		float y = num2 + 68f * cu;
		bool flag = track?.Video ?? false;
		if (!flag)
		{
			bool? flag2 = track?.Shuffle;
			if (flag2.HasValue)
			{
				bool valueOrDefault = flag2 == true;
				p.Glyph(x, "shuffle", 8.5f * cu, new Vector2(num + 10f * cu, y), LockPainter.White(valueOrDefault ? 1.0 : 0.45));
			}
		}
		float num5 = num + num3 / 2f;
		p.Glyph(x, flag ? "gobackward.15" : "backward.fill", 11f * cu, new Vector2(num5 - 41f * cu, y), LockPainter.White(1.0));
		p.Glyph(x, ((object)track != null && track.Playing) ? "pause.fill" : "play.fill", 13f * cu, new Vector2(num5, y), LockPainter.White(1.0));
		p.Glyph(x, flag ? "goforward.15" : "forward.fill", 11f * cu, new Vector2(num5 + 41f * cu, y), LockPainter.White(1.0));
		if (c.Output)
		{
			OutputButton(x, new Vector2(num + num3 - 10f * cu, y), cu, c, highlighted: false);
		}
	}

	private static string OutputSymbol(OutputDevice d, bool portable)
	{
		switch (d.Kind)
		{
		case OutputKind.Speakers:
			return portable ? "laptopcomputer" : "hifispeaker";
		case OutputKind.Headphones:
			return "headphones";
		case OutputKind.Bluetooth:
			return d.Name.Contains("speaker", StringComparison.OrdinalIgnoreCase) ? "hifispeaker" : "headphones";
		case OutputKind.Hdmi:
		case OutputKind.DisplayPort:
			return "display";
		default:
			return "hifispeaker";
		}
	}

	private static string CurrentSymbol(CardContent c)
	{
		OutputDevice outputDevice = c.Outputs.FirstOrDefault((OutputDevice o) => o.Id == c.CurrentOutput);
		if ((object)outputDevice == null)
		{
			return "laptopcomputer";
		}
		return OutputSymbol(outputDevice, c.Portable);
	}

	private void OutputButton(ID2D1DeviceContext x, Vector2 centre, float cu, CardContent c, bool highlighted)
	{
		if (highlighted)
		{
			using ID2D1SolidColorBrush brush = x.CreateSolidColorBrush(LockPainter.White(0.18));
			x.FillEllipse(new Ellipse(in centre, 9f * cu, 9f * cu), brush);
		}
		string text = CurrentSymbol(c);
		p.Glyph(x, text, LockPainter.OutputGlyph(text, 9f * cu), centre, LockPainter.White(highlighted ? 1.0 : 0.6));
	}

	private void Devices(ID2D1DeviceContext x, Vector2 at, float cu, CardShape shape, CardContent c)
	{
		LockInsets pad = shape.Pad;
		float num = at.X + (float)pad.Leading * cu;
		float num2 = at.Y + (float)pad.Top * cu;
		float num3 = (float)shape.Inner * cu;
		float num4 = (float)shape.ListHeight * cu;
		float num5 = num2;
		foreach (OutputDevice item in c.Outputs.Skip(c.DeviceTop).Take(3))
		{
			bool flag = item.Id == c.CurrentOutput;
			double a = (flag ? 1.0 : 0.75);
			string text = OutputSymbol(item, c.Portable);
			p.Glyph(x, text, LockPainter.OutputGlyph(text, 9f * cu), new Vector2(num + 7f * cu, num5 + 8.25f * cu), LockPainter.White(a));
			float maxWidth = num3 - 21f * cu - (flag ? (14f * cu) : 0f);
			using IDWriteTextLayout layout = p.Layout(item.Name, 10f * cu, flag ? Weight.Semibold : Weight.Regular, FontDesign.Default, maxWidth, tabular: false, trim: true);
			p.Text(x, layout, new Vector2(num + 21f * cu, num5 + 8.25f * cu - LockPainter.Height(layout) / 2f), LockPainter.White(a));
			if (flag)
			{
				p.Glyph(x, "checkmark", 8f * cu, new Vector2(num + num3 - 5f * cu, num5 + 8.25f * cu), LockPainter.White(1.0));
			}
			num5 += 16.5f * cu;
		}
		float num6 = num2 + num4 + 6f * cu + 8f * cu;
		p.Glyph(x, "speaker.fill", 7f * cu, new Vector2(num + 4f * cu, num6), LockPainter.White(0.7));
		float num7 = num + 14f * cu;
		float num8 = num + num3 - 20f * cu - 12f * cu - 6f * cu;
		float num9 = (float)(c.VolumeHeld ? 5 : 3) * cu;
		using (ID2D1SolidColorBrush brush = x.CreateSolidColorBrush(LockPainter.White(0.25)))
		{
			x.FillRoundedRectangle(new RoundedRectangle
			{
				Rect = new RectangleF(num7, num6 - num9 / 2f, num8 - num7, num9),
				RadiusX = num9 / 2f,
				RadiusY = num9 / 2f
			}, brush);
		}
		float width = Math.Max(num9, (num8 - num7) * (float)Math.Clamp(c.Volume, 0.0, 1.0));
		using (ID2D1SolidColorBrush brush2 = x.CreateSolidColorBrush(LockPainter.White(0.9)))
		{
			x.FillRoundedRectangle(new RoundedRectangle
			{
				Rect = new RectangleF(num7, num6 - num9 / 2f, width, num9),
				RadiusX = num9 / 2f,
				RadiusY = num9 / 2f
			}, brush2);
		}
		p.Glyph(x, "speaker.wave.3.fill", 7f * cu, new Vector2(num8 + 10f * cu, num6), LockPainter.White(0.7));
		OutputButton(x, new Vector2(num + num3 - 10f * cu, num6), cu, c, highlighted: true);
	}

	public static (float Left, float Top, float Width, float Height) ScrubBox(CardShape shape, float cu)
	{
		float item = (float)shape.Inner * cu;
		float num = 14f * cu;
		return (Left: (float)shape.Pad.Leading * cu, Top: (float)shape.ScrubY * cu - num / 2f, Width: item, Height: num);
	}

	public static float ScrubRoom(float cu, double opacity)
	{
		return (float)CardLook.LiftRoom(opacity) * cu;
	}

	public void Scrub(ID2D1DeviceContext x, float inner, float height, float room, float cu, CardShape shape, double shown, double duration, bool held, double opacity)
	{
		duration = Math.Max(duration, 1.0);
		double timeAlpha = (held ? 1.0 : 0.75);
		float size;
		double baseWidth;
		double baseWidth2;
		if (!shape.Roomy)
		{
			double num = 24.0;
			float num2 = 8f;
			size = num2;
			baseWidth = num;
			baseWidth2 = 22.0;
		}
		else
		{
			double num = 21.0;
			float num2 = 7f;
			size = num2;
			baseWidth = num;
			baseWidth2 = 17.0;
		}
		float lw = (float)Formats.TimeWidth(duration, baseWidth2) * cu;
		float rw = (float)Formats.TimeWidth(duration, baseWidth) * cu;
		float mid = room + height / 2f;
		Lifted(x, cu, opacity, delegate(ID2D1DeviceContext ctx)
		{
			using IDWriteTextLayout layout = p.Layout(Formats.Time(shown), size * cu, Weight.Medium, FontDesign.Default, 4000f, tabular: true);
			p.Text(ctx, layout, new Vector2(room, mid - LockPainter.Height(layout) / 2f), LockPainter.White(timeAlpha));
			using IDWriteTextLayout layout2 = p.Layout("-" + Formats.Time(duration - shown), size * cu, Weight.Medium, FontDesign.Default, 4000f, tabular: true);
			p.Text(ctx, layout2, new Vector2(room + inner - LockPainter.Width(layout2), mid - LockPainter.Height(layout2) / 2f), LockPainter.White(timeAlpha));
			float num3 = room + lw + 4f * cu;
			float num4 = room + inner - rw - 4f * cu;
			float num5 = (held ? 5f : 2.5f) * cu;
			using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(LockPainter.White(0.25)))
			{
				ctx.FillRoundedRectangle(new RoundedRectangle
				{
					Rect = new RectangleF(num3, mid - num5 / 2f, num4 - num3, num5),
					RadiusX = num5 / 2f,
					RadiusY = num5 / 2f
				}, brush);
			}
			float width = Math.Max(num5, (num4 - num3) * (float)Math.Clamp(shown / duration, 0.0, 1.0));
			using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(LockPainter.White(0.9));
			ctx.FillRoundedRectangle(new RoundedRectangle
			{
				Rect = new RectangleF(num3, mid - num5 / 2f, width, num5),
				RadiusX = num5 / 2f,
				RadiusY = num5 / 2f
			}, brush2);
		});
	}

	public void CoverShadow(ID2D1DeviceContext ctx, float side, float m, float u, float corner, double opacity)
	{
		var (num, alpha) = CardLook.CoverShadow(opacity);
		p.Blurred(ctx, num * (double)u, delegate(ID2D1DeviceContext x)
		{
			using ID2D1SolidColorBrush brush = x.CreateSolidColorBrush(LockPainter.Black(alpha));
			x.FillRoundedRectangle(new RoundedRectangle
			{
				Rect = new RectangleF(m, m, side, side),
				RadiusX = corner,
				RadiusY = corner
			}, brush);
		});
	}
}
