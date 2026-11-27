using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Rendering;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.App.Desktop;

internal sealed class ArrangeView : IDisposable
{
	public const float Dim = 0.28f;

	private const float Pad = 14f;

	private const float Corner = 16f;

	private const float BarEdge = 36f;

	private const float BarGap = 14f;

	private const float PillGap = 10f;

	private const float BarTop = 84f;

	private readonly LockPainter p;

	private readonly Compositor c;

	private readonly ContainerVisual stage;

	private readonly ContainerVisual item;

	private readonly ContainerVisual bar;

	private readonly SpriteVisual dim;

	private readonly SpriteVisual vertical;

	private readonly SpriteVisual horizontal;

	private readonly SpriteVisual outline;

	private readonly SpriteVisual hint;

	private readonly SpriteVisual done;

	private readonly SpriteVisual cancel;

	private readonly List<SpriteVisual> pictures = new List<SpriteVisual>();

	private readonly float scale;

	private Visual? player;

	private bool barAtTop;

	private RectangleF doneAt;

	private RectangleF cancelAt;

	public double Width { get; }

	public double Height { get; }

	public SceneRect Work { get; }

	public double BlockWidth { get; private set; }

	public double BlockHeight { get; private set; }

	public double X { get; private set; }

	public double Y { get; private set; }

	public ContainerVisual Root { get; }

	private RectangleF Outlined => new RectangleF((float)(X - BlockWidth / 2.0) - 14f, (float)(Y - BlockHeight / 2.0) - 14f, (float)BlockWidth + 28f, (float)BlockHeight + 28f);

	public ArrangeView(LockPainter painter, double width, double height, SceneRect work, double pixels, string hintText, string keysText, string doneText, string cancelText)
	{
		p = painter;
		c = painter.Compositor;
		scale = (float)pixels;
		Width = width;
		Height = height;
		Work = work;
		Root = c.CreateContainerVisual();
		Root.Size = new Vector2((float)(width * (double)scale), (float)(height * (double)scale));
		stage = c.CreateContainerVisual();
		stage.Size = new Vector2((float)width, (float)height);
		stage.Scale = new Vector3(scale, scale, 1f);
		Root.Children.InsertAtTop(stage);
		dim = c.CreateSpriteVisual();
		dim.Size = stage.Size;
		dim.Brush = c.CreateColorBrush(Windows.UI.Color.FromArgb((byte)Math.Round(71.4000015258789), 0, 0, 0));
		stage.Children.InsertAtTop(dim);
		CompositionColorBrush brush = c.CreateColorBrush(Windows.UI.Color.FromArgb(235, byte.MaxValue, 77, 140));
		float num = 1.5f;
		vertical = c.CreateSpriteVisual();
		vertical.Brush = brush;
		vertical.Size = new Vector2(num, (float)work.Height);
		vertical.Offset = new Vector3((float)(width / 2.0) - num / 2f, (float)work.Y, 0f);
		vertical.Opacity = 0f;
		horizontal = c.CreateSpriteVisual();
		horizontal.Brush = brush;
		horizontal.Size = new Vector2((float)work.Width, num);
		horizontal.Opacity = 0f;
		stage.Children.InsertAtTop(vertical);
		stage.Children.InsertAtTop(horizontal);
		item = c.CreateContainerVisual();
		outline = c.CreateSpriteVisual();
		item.Children.InsertAtTop(outline);
		stage.Children.InsertAtTop(item);
		bar = c.CreateContainerVisual();
		hint = c.CreateSpriteVisual();
		done = c.CreateSpriteVisual();
		cancel = c.CreateSpriteVisual();
		SpriteVisual[] array = new SpriteVisual[3] { hint, cancel, done };
		foreach (SpriteVisual newChild in array)
		{
			bar.Children.InsertAtTop(newChild);
		}
		stage.Children.InsertAtTop(bar);
		DrawBar(hintText, keysText, doneText, cancelText);
	}

	public void ShowClock(ClockFrame frame)
	{
		if (frame.Pieces.Count != 0)
		{
			double l = frame.Pieces.Min((ClockPiece x) => x.X);
			double t = frame.Pieces.Min((ClockPiece x) => x.Y);
			double num = frame.Pieces.Max((ClockPiece x) => x.X + x.Width);
			double num2 = frame.Pieces.Max((ClockPiece x) => x.Y + x.Height);
			SpriteVisual spriteVisual = c.CreateSpriteVisual();
			spriteVisual.Size = new Vector2((float)(num - l), (float)(num2 - t));
			spriteVisual.Offset = new Vector3((float)(l - frame.Left), (float)(t - frame.Top), 0f);
			List<ClockPiece> pieces = frame.Pieces;
			CompositionDrawingSurface surface = Surface(spriteVisual.Size, delegate(ID2D1DeviceContext ctx)
			{
				ctx.Transform = Matrix3x2.CreateTranslation((float)(0.0 - l), (float)(0.0 - t)) * ctx.Transform;
				ClockPieces.Still(ctx, pieces);
			});
			CompositionSurfaceBrush compositionSurfaceBrush = c.CreateSurfaceBrush(surface);
			compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
			spriteVisual.Brush = compositionSurfaceBrush;
			item.Children.InsertAtTop(spriteVisual);
			pictures.Add(spriteVisual);
			Block(frame.Right - frame.Left, frame.Bottom - frame.Top);
			MoveTo(new ArrangeSnap((frame.Left + frame.Right) / 2.0, (frame.Top + frame.Bottom) / 2.0, Vertical: false, null));
		}
	}

	public void ShowPlayer(PlayerView view, double left, double top, double unit)
	{
		view.Root.Scale = Vector3.One;
		view.Root.Offset = new Vector3(0f - view.Inset, 0f - view.Inset, 0f);
		item.Children.InsertAtTop(view.Root);
		player = view.Root;
		var (num, num2) = DesktopPlayerLayout.CardSize(unit);
		Block(num, num2);
		MoveTo(new ArrangeSnap(left + num / 2.0, top + num2 / 2.0, Vertical: false, null));
	}

	private void Block(double w, double h)
	{
		BlockWidth = w;
		BlockHeight = h;
		Vector2 size = new Vector2((float)w + 28f, (float)h + 28f);
		outline.Size = size;
		outline.Offset = new Vector3(-14f, -14f, 0f);
		Swap(outline, p.Brush(size, scale, delegate(ID2D1DeviceContext ctx)
		{
			RectangleF r = new RectangleF(1f, 1f, size.X - 2f, size.Y - 2f);
			using ID2D1RoundedRectangleGeometry geometry = p.Rounded(r, 16f);
			using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(LockPainter.White(0.07)))
			{
				ctx.FillGeometry(geometry, brush);
			}
			using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(LockPainter.White(0.8));
			using ID2D1StrokeStyle strokeStyle = ctx.Factory.CreateStrokeStyle(new StrokeStyleProperties
			{
				DashStyle = DashStyle.Dash,
				DashCap = CapStyle.Round,
				StartCap = CapStyle.Round,
				EndCap = CapStyle.Round
			});
			ctx.DrawGeometry(geometry, brush2, 1.5f, strokeStyle);
		}));
	}

	public void MoveTo(ArrangeSnap at)
	{
		X = at.X;
		Y = at.Y;
		item.Offset = new Vector3((float)(at.X - BlockWidth / 2.0), (float)(at.Y - BlockHeight / 2.0), 0f);
		vertical.Opacity = (at.Vertical ? 1 : 0);
		double? num = at.Horizontal;
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			horizontal.Offset = new Vector3((float)Work.X, (float)valueOrDefault - horizontal.Size.Y / 2f, 0f);
			horizontal.Opacity = 1f;
		}
		else
		{
			horizontal.Opacity = 0f;
		}
		PlaceBar();
	}

	private void DrawBar(string hintText, string keysText, string doneText, string cancelText)
	{
		IDWriteTextLayout title = p.Layout(hintText, 15f, Weight.Semibold);
		try
		{
			IDWriteTextLayout keys = p.Layout(keysText, 12.5f, Weight.Regular);
			try
			{
				float tw = LockPainter.Width(title);
				float th = LockPainter.Height(title);
				float kw = LockPainter.Width(keys);
				float num = LockPainter.Height(keys);
				float num2 = MathF.Max(tw, kw);
				float num3 = th + 3f + num;
				Vector2 vector = Pill(done, doneText, primary: true);
				Vector2 vector2 = Pill(cancel, cancelText, primary: false);
				float num4 = vector2.X + 10f + vector.X;
				float barW = MathF.Max(num2 + 28f, num4);
				hint.Size = new Vector2(barW, num3 + 28f);
				hint.Offset = new Vector3(0f, -14f, 0f);
				Swap(hint, p.Brush(hint.Size, scale, delegate(ID2D1DeviceContext ctx)
				{
					p.Shadow(ctx, 10.0, 1f, 0.55, delegate(ID2D1DeviceContext x)
					{
						p.Text(x, title, new Vector2((barW - tw) / 2f, 14f), LockPainter.White(0.96));
						p.Text(x, keys, new Vector2((barW - kw) / 2f, 14f + th + 3f), LockPainter.White(0.78));
					});
				}));
				float num5 = num3 + 14f;
				cancel.Offset = new Vector3((barW - num4) / 2f, num5, 0f);
				done.Offset = new Vector3((barW - num4) / 2f + vector2.X + 10f, num5, 0f);
				bar.Size = new Vector2(barW, num5 + vector.Y);
				PlaceBar(force: true);
			}
			finally
			{
				if ((object)keys != null)
				{
					((IDisposable)keys).Dispose();
				}
			}
		}
		finally
		{
			if ((object)title != null)
			{
				((IDisposable)title).Dispose();
			}
		}
	}

	private Vector2 Pill(SpriteVisual pill, string text, bool primary)
	{
		IDWriteTextLayout words = p.Layout(text, 13.5f, Weight.Semibold);
		try
		{
			float w = LockPainter.Width(words);
			float h = 34f;
			float side = MathF.Max(92f, w + 44f);
			Vector2 vector = (pill.Size = new Vector2(side, h));
			Swap(pill, p.Brush(vector, scale, delegate(ID2D1DeviceContext ctx)
			{
				RectangleF r = new RectangleF(0.5f, 0.5f, side - 1f, h - 1f);
				using ID2D1RoundedRectangleGeometry geometry = p.Rounded(r, h / 2f);
				using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(primary ? LockPainter.White(0.95) : LockPainter.Black(0.5)))
				{
					ctx.FillGeometry(geometry, brush);
				}
				if (!primary)
				{
					using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(LockPainter.White(0.35));
					ctx.DrawGeometry(geometry, brush2, 1f);
				}
				p.Text(ctx, words, new Vector2((side - w) / 2f, (h - LockPainter.Height(words)) / 2f), primary ? LockPainter.Gray(0.08) : LockPainter.White(0.95));
			}));
			return vector;
		}
		finally
		{
			if ((object)words != null)
			{
				((IDisposable)words).Dispose();
			}
		}
	}

	private void PlaceBar(bool force = false)
	{
		float num = (float)(Work.X + Work.Width / 2.0 - (double)(bar.Size.X / 2f));
		float num2 = (float)(Work.Y + Work.Height - 36.0 - (double)bar.Size.Y);
		float num3 = (float)(Work.Y + 84.0);
		RectangleF rect = new RectangleF(num - 20f, num2 - 20f, bar.Size.X + 40f, bar.Size.Y + 40f);
		bool flag = Outlined.IntersectsWith(rect);
		if (force || flag != barAtTop)
		{
			barAtTop = flag;
			bar.Offset = new Vector3(num, flag ? num3 : num2, 0f);
			doneAt = new RectangleF(bar.Offset.X + done.Offset.X, bar.Offset.Y + done.Offset.Y, done.Size.X, done.Size.Y);
			cancelAt = new RectangleF(bar.Offset.X + cancel.Offset.X, bar.Offset.Y + cancel.Offset.Y, cancel.Size.X, cancel.Size.Y);
		}
	}

	public ArrangeHit Hit(double x, double y)
	{
		float x2 = (float)x;
		float y2 = (float)y;
		if (doneAt.Contains(x2, y2))
		{
			return ArrangeHit.Done;
		}
		if (cancelAt.Contains(x2, y2))
		{
			return ArrangeHit.Cancel;
		}
		if (!Outlined.Contains(x2, y2))
		{
			return ArrangeHit.None;
		}
		return ArrangeHit.Block;
	}

	public void Press(ArrangeHit pill)
	{
		done.Opacity = ((pill == ArrangeHit.Done) ? 0.8f : 1f);
		cancel.Opacity = ((pill == ArrangeHit.Cancel) ? 0.8f : 1f);
	}

	private CompositionDrawingSurface Surface(Vector2 dips, Action<ID2D1DeviceContext> draw)
	{
		Vector2 pixels = new Vector2(MathF.Max(1f, MathF.Ceiling(dips.X * scale)), MathF.Max(1f, MathF.Ceiling(dips.Y * scale)));
		return p.G.Surface(pixels, delegate(ID2D1DeviceContext ctx)
		{
			Vector2 position = ctx.Transform.Translation / scale;
			ctx.Dpi = new Vortice.Mathematics.Size(96f * scale, 96f * scale);
			ctx.Transform = Matrix3x2.CreateTranslation(position);
			ctx.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
			try
			{
				draw(ctx);
			}
			finally
			{
				ctx.Dpi = new Vortice.Mathematics.Size(96f, 96f);
			}
		}, "ArrangeView");
	}

	private static void Swap(SpriteVisual sprite, CompositionBrush brush)
	{
		CompositionBrush brush2 = sprite.Brush;
		sprite.Brush = brush;
		Release(brush2);
	}

	private static void Release(CompositionBrush? brush)
	{
		if (!(brush is CompositionSurfaceBrush compositionSurfaceBrush))
		{
			return;
		}
		try
		{
			ICompositionSurface surface = compositionSurfaceBrush.Surface;
			compositionSurfaceBrush.Dispose();
			(surface as IDisposable)?.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
	}

	public void Dispose()
	{
		try
		{
			if (player != null)
			{
				item.Children.Remove(player);
			}
			foreach (SpriteVisual item in pictures.Concat(new global::_003C_003Ez__ReadOnlyArray<SpriteVisual>(new SpriteVisual[4] { outline, hint, done, cancel })))
			{
				CompositionBrush brush = item.Brush;
				item.Brush = null;
				Release(brush);
			}
			Root.Children.RemoveAll();
		}
		catch (ObjectDisposedException)
		{
		}
	}
}
