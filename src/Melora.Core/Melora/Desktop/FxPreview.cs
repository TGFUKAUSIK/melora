using System;
using System.Collections.Generic;

namespace Melora.Desktop;

public static class FxPreview
{
	public static readonly (double X, double Y) Pointer = (X: 0.75, Y: 0.5);

	public static IReadOnlyList<FxRect> Slices(IReadOnlyList<FxRect> monitors, bool span, bool parallax, double amount, (double X, double Y) pointer)
	{
		FxRect desktop = FxRect.Around(monitors);
		List<FxRect> list = new List<FxRect>(monitors.Count);
		foreach (FxRect monitor in monitors)
		{
			FxRect frame = Parallax.Frame(span, monitor, desktop);
			double x = frame.X + frame.Width / 2.0 * (1.0 + Math.Clamp(pointer.X, -1.0, 1.0));
			double y = frame.Y + frame.Height / 2.0 * (1.0 + Math.Clamp(pointer.Y, -1.0, 1.0));
			list.Add(parallax ? Parallax.Aim(frame, monitor, amount, x, y) : Parallax.Placed(frame, monitor, 0.0, (X: 0.0, Y: 0.0)));
		}
		return list;
	}
}
