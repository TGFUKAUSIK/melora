using System;
using Melora.Desktop;

namespace Melora.Lock;

public readonly record struct CardFrame(CardShape Shape, double CenterX, double Top, double Unit)
{
	public SceneRect Bounds => new SceneRect(CenterX - Shape.Base.Width / 2.0 * Unit, Top, Shape.Base.Width * Unit, Shape.Base.Height * Unit);

	public static CardFrame Of(LockPlacement place, double left, double top, double u)
	{
		CardShape cardShape = (place.Bare ? CardShape.Bare : CardShape.Normal);
		return new CardFrame(cardShape, left + place.CardCenterX * u, top + place.CardTop * u, u * place.CardScale * cardShape.Zoom);
	}

	public (double X, double Y) ToCard(double x, double y)
	{
		return (X: (x - CenterX) / Unit + Shape.Base.Width / 2.0, Y: (y - Top) / Unit);
	}

	public (double X, double Y) ToScreen(double kx, double ky)
	{
		return (X: CenterX + (kx - Shape.Base.Width / 2.0) * Unit, Y: Top + ky * Unit);
	}

	public SceneRect? Area(CardHit hit)
	{
		SceneRect? sceneRect = Shape.Area(hit);
		if (sceneRect.HasValue)
		{
			SceneRect valueOrDefault = sceneRect.GetValueOrDefault();
			var (x, y) = ToScreen(valueOrDefault.X, valueOrDefault.Y);
			return new SceneRect(x, y, valueOrDefault.Width * Unit, valueOrDefault.Height * Unit);
		}
		return null;
	}

	public (CardHit Hit, int Index) HitTest(double x, double y, CardState state)
	{
		var (kx, ky) = ToCard(x, y);
		return Shape.HitTest(kx, ky, state);
	}

	public double ScrubFraction(double x, double duration)
	{
		double item = ToCard(x, 0.0).X;
		var (num, num2) = Shape.ScrubEnds(duration);
		return Math.Clamp((item - num) / Math.Max(1E-06, num2 - num), 0.0, 1.0);
	}
}
