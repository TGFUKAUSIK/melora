using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Lock;
using Melora.Media;
using Melora.Rendering;
using Vortice.Direct2D1;
using Windows.UI.Composition;

namespace Melora.App.Desktop;

internal sealed class PlayerView : IDisposable
{
	private readonly LockPainter p;

	private readonly CardPainter card;

	private readonly Compositor c;

	private readonly CompositionEasingFunction easeInOut;

	private readonly CompositionEasingFunction easeOut;

	private readonly ContainerVisual cover;

	private readonly SpriteVisual body;

	private readonly SpriteVisual scrub;

	private readonly SpriteVisual coverShadow;

	private readonly SpriteVisual press;

	private readonly HashSet<Visual> leaving = new HashSet<Visual>();

	private Track? track;

	private Artwork? art;

	private double? scrubHeld;

	private double u;

	private double opacity = -1.0;

	private float scale;

	public ContainerVisual Root { get; }

	public bool Still { get; init; }

	public Func<double> Position { get; set; } = () => 0.0;

	private static CardShape Shape => CardShape.Bare;

	private float Cu => (float)(u * Shape.Zoom);

	private float Margin => (float)(CardLook.HasCard(opacity) ? 24 : 10) * Cu;

	public Vector2 Size
	{
		get
		{
			LockSize lockSize = Shape.Base;
			return new Vector2((float)lockSize.Width * Cu + 2f * Margin, (float)lockSize.Height * Cu + 2f * Margin);
		}
	}

	public float Inset => Margin;

	public CardFrame Frame => new CardFrame(Shape, (double)Margin + Shape.Base.Width * (double)Cu / 2.0, Margin, Cu);

	private bool Laid
	{
		get
		{
			if (u > 0.0)
			{
				return scale > 0f;
			}
			return false;
		}
	}

	public bool ScrubHeld => scrubHeld.HasValue;

	public PlayerView(LockPainter painter)
	{
		p = painter;
		c = painter.Compositor;
		card = new CardPainter(painter);
		easeInOut = c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f));
		easeOut = c.CreateCubicBezierEasingFunction(new Vector2(0f, 0f), new Vector2(0.58f, 1f));
		Root = c.CreateContainerVisual();
		body = c.CreateSpriteVisual();
		coverShadow = c.CreateSpriteVisual();
		cover = c.CreateContainerVisual();
		scrub = c.CreateSpriteVisual();
		press = c.CreateSpriteVisual();
		press.AnchorPoint = new Vector2(0.5f, 0.5f);
		press.Opacity = 0f;
		Visual[] array = new Visual[5] { body, coverShadow, cover, scrub, press };
		foreach (Visual newChild in array)
		{
			Root.Children.InsertAtTop(newChild);
		}
	}

	public bool Layout(double unit, float pixels, double cardOpacity)
	{
		cardOpacity = CardLook.Clamp(cardOpacity);
		if (unit == u && pixels == scale && cardOpacity == opacity)
		{
			return false;
		}
		u = unit;
		scale = pixels;
		opacity = cardOpacity;
		Root.Size = Size;
		Root.Scale = new Vector3(scale, scale, 1f);
		DrawBody(fade: false);
		DrawCoverShadow();
		DrawCover(fade: false);
		DrawScrub();
		return true;
	}

	public void SetTrack(Track? song)
	{
		Track track = this.track;
		this.track = song;
		if (Laid)
		{
			bool flag = track?.Title != song?.Title || track?.Artist != song?.Artist;
			bool flag2 = track?.Playing != song?.Playing || track?.Shuffle != song?.Shuffle || track?.Video != song?.Video;
			if (flag || flag2)
			{
				DrawBody(flag && track != null);
			}
			DrawScrub();
		}
	}

	public void SetArtwork(Artwork? picture)
	{
		if (!(picture?.Key == art?.Key) || picture == null)
		{
			bool fade = art != null;
			art = picture;
			if (Laid)
			{
				DrawCover(fade);
			}
		}
	}

	public void Tick()
	{
		if (Laid)
		{
			DrawScrub();
		}
	}

	private CardContent Content()
	{
		return new CardContent
		{
			Track = track,
			Output = false,
			Opacity = opacity
		};
	}

	private void DrawBody(bool fade)
	{
		float m = Margin;
		float cu = Cu;
		Vector2 size = Size;
		CardContent content = Content();
		CompositionSurfaceBrush brush = p.Brush(size, scale, delegate(ID2D1DeviceContext ctx)
		{
			card.Body(ctx, m, cu, Shape, content);
		});
		body.Size = size;
		if (!fade || Still || body.Brush == null)
		{
			Swap(body, brush);
			return;
		}
		SpriteVisual old = c.CreateSpriteVisual();
		old.Size = size;
		old.Brush = body.Brush;
		Root.Children.InsertAbove(old, body);
		body.Brush = brush;
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		Fade(old, 0f, 0.4, easeInOut);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("desktop player: the card's fade", delegate
			{
				Drop(Root, old);
			});
		};
	}

	private void DrawCoverShadow()
	{
		RectangleF rectangleF = Slot();
		float side = rectangleF.Width;
		float m = 12f * (float)u;
		coverShadow.Size = new Vector2(side + 2f * m, side + 2f * m);
		coverShadow.Offset = new Vector3(rectangleF.X - m, rectangleF.Y - m + 2f * (float)u, 0f);
		float corner = 6f * (float)u;
		float at = (float)u;
		double look = opacity;
		Swap(coverShadow, p.Brush(coverShadow.Size, scale, delegate(ID2D1DeviceContext ctx)
		{
			card.CoverShadow(ctx, side, m, at, corner, look);
		}));
	}

	private RectangleF Slot()
	{
		SceneRect sceneRect = Shape.Cover;
		float cu = Cu;
		float margin = Margin;
		return new RectangleF(margin + (float)sceneRect.X * cu, margin + (float)sceneRect.Y * cu, (float)sceneRect.Width * cu, (float)sceneRect.Height * cu);
	}

	private void DrawCover(bool fade)
	{
		RectangleF rectangleF = Slot();
		cover.Offset = new Vector3(rectangleF.X, rectangleF.Y, 0f);
		cover.Size = new Vector2(rectangleF.Width, rectangleF.Height);
		float side = rectangleF.Width;
		float corner = 6f * (float)u;
		Artwork picture = art;
		CompositionSurfaceBrush brush = p.Brush(new Vector2(side, side), scale, delegate(ID2D1DeviceContext ctx)
		{
			RectangleF rectangleF2 = new RectangleF(0f, 0f, side, side);
			using ID2D1RoundedRectangleGeometry iD2D1RoundedRectangleGeometry = p.Rounded(rectangleF2, corner);
			if (picture == null)
			{
				using (ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(LockPainter.Gray(0.3)))
				{
					ctx.FillGeometry(iD2D1RoundedRectangleGeometry, brush2);
					return;
				}
			}
			ID2D1Bitmap1 bitmap = LockPainter.ArtBitmap(ctx, picture);
			LockPainter.DrawFill(ctx, bitmap, picture.Width, picture.Height, rectangleF2, iD2D1RoundedRectangleGeometry);
		});
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.RelativeSizeAdjustment = Vector2.One;
		spriteVisual.Brush = brush;
		List<Visual> list = cover.Children.ToList();
		cover.Children.InsertAtTop(spriteVisual);
		if (!fade || Still || list.Count == 0)
		{
			foreach (Visual item in list)
			{
				Drop(cover, item);
			}
			return;
		}
		List<Visual> old = list.Where((Visual v) => !leaving.Contains(v)).ToList();
		foreach (Visual item2 in old)
		{
			leaving.Add(item2);
		}
		spriteVisual.Opacity = 0f;
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		Fade(spriteVisual, 1f, 0.45, easeInOut);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("desktop player: a cover's fade", delegate
			{
				foreach (Visual item3 in old)
				{
					leaving.Remove(item3);
					Drop(cover, item3);
				}
			});
		};
	}

	private void DrawScrub()
	{
		float cu = Cu;
		float margin = Margin;
		(float, float, float, float) tuple = CardPainter.ScrubBox(Shape, cu);
		float item = tuple.Item1;
		float item2 = tuple.Item2;
		float inner = tuple.Item3;
		float height = tuple.Item4;
		float room = CardPainter.ScrubRoom(cu, opacity);
		scrub.Size = new Vector2(inner + 2f * room, height + 2f * room);
		scrub.Offset = new Vector3(margin + item - room, margin + item2 - room, 0f);
		double duration = Math.Max(track?.Duration ?? 0.0, 1.0);
		double? num = scrubHeld;
		double num2;
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			num2 = valueOrDefault * duration;
		}
		else
		{
			num2 = Math.Clamp(Position(), 0.0, duration);
		}
		double shown = num2;
		bool holding = scrubHeld.HasValue;
		double look = opacity;
		CardShape shape = Shape;
		Swap(scrub, p.Brush(scrub.Size, scale, delegate(ID2D1DeviceContext x)
		{
			card.Scrub(x, inner, height, room, cu, shape, shown, duration, holding, look);
		}));
	}

	public (CardHit Hit, int Index) HitTest(double x, double y)
	{
		if (!Laid)
		{
			return (Hit: CardHit.None, Index: 0);
		}
		CardFrame frame = Frame;
		Track track = this.track;
		return frame.HitTest(x, y, new CardState(ShowDevices: false, 0, 0, (object)track != null && !track.Video && track.Shuffle.HasValue, Output: false, this.track?.Duration ?? 0.0));
	}

	public void Press(CardHit hit)
	{
		if ((uint)(hit - 1) > 2u)
		{
			return;
		}
		(double, double)? tuple = Shape.Centre(hit);
		if (!tuple.HasValue)
		{
			return;
		}
		(double, double) valueOrDefault = tuple.GetValueOrDefault();
		CardFrame frame = Frame;
		(double X, double Y) tuple2 = frame.ToScreen(valueOrDefault.Item1, valueOrDefault.Item2);
		double item = tuple2.X;
		double item2 = tuple2.Y;
		float side = (float)(26.0 * frame.Unit);
		press.Size = new Vector2(side, side);
		press.Offset = new Vector3((float)item, (float)item2, 0f);
		Swap(press, p.Brush(press.Size, scale, delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(LockPainter.White(0.13));
			ctx.FillEllipse(new Ellipse(new Vector2(side / 2f, side / 2f), side / 2f, side / 2f), brush);
		}));
		if (Still)
		{
			press.Opacity = 1f;
		}
		else
		{
			Fade(press, 1f, 0.12, easeOut);
		}
	}

	public void Unpress()
	{
		if (Still)
		{
			press.Opacity = 0f;
		}
		else
		{
			Fade(press, 0f, 0.28, easeOut);
		}
	}

	public void HoldScrub(double fraction)
	{
		scrubHeld = Math.Clamp(fraction, 0.0, 1.0);
		DrawScrub();
	}

	public double ScrubFractionAt(double x)
	{
		return Frame.ScrubFraction(x, track?.Duration ?? 0.0);
	}

	public double? ReleaseScrub()
	{
		double? result = scrubHeld;
		scrubHeld = null;
		if (result.HasValue)
		{
			DrawScrub();
		}
		return result;
	}

	private void Fade(Visual v, float to, double seconds, CompositionEasingFunction curve)
	{
		v.StopAnimation("Opacity");
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, to, curve);
		scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(seconds);
		v.StartAnimation("Opacity", scalarKeyFrameAnimation);
	}

	private static void Swap(SpriteVisual sprite, CompositionBrush brush)
	{
		CompositionBrush brush2 = sprite.Brush;
		sprite.Brush = brush;
		Release(brush2);
	}

	private static void Drop(ContainerVisual holder, Visual visual)
	{
		try
		{
			if (holder.Children.Contains(visual))
			{
				holder.Children.Remove(visual);
				if (visual is SpriteVisual { Brush: var brush } spriteVisual)
				{
					spriteVisual.Brush = null;
					Release(brush);
				}
				visual.Dispose();
			}
		}
		catch (Exception ex)
		{
			Log.Warn("desktop player: dropping a picture (" + ex.Message + ")");
		}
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
			foreach (Visual item in Root.Children.ToList())
			{
				if (item is SpriteVisual spriteVisual && spriteVisual != body && spriteVisual != coverShadow && spriteVisual != scrub && spriteVisual != press)
				{
					Drop(Root, spriteVisual);
				}
			}
			SpriteVisual[] array = new SpriteVisual[4] { body, coverShadow, scrub, press };
			foreach (SpriteVisual obj in array)
			{
				CompositionBrush brush = obj.Brush;
				obj.Brush = null;
				Release(brush);
			}
			foreach (Visual item2 in cover.Children.ToList())
			{
				Drop(cover, item2);
			}
			Root.Children.RemoveAll();
		}
		catch (ObjectDisposedException)
		{
		}
	}
}
