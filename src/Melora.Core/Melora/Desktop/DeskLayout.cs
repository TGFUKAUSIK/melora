using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Displays;

namespace Melora.Desktop;

public static class DeskLayout
{
	public static DeskFit Fit(IReadOnlyList<SceneRect> screens, double roomW, double roomH)
	{
		if (screens.Count == 0)
		{
			return new DeskFit(0.0, 0.0, 0.0, Array.Empty<SceneRect>());
		}
		double left = screens.Min((SceneRect d) => d.X);
		double top = screens.Min((SceneRect d) => d.Y);
		double num = screens.Max((SceneRect d) => d.X + d.Width);
		double num2 = screens.Max((SceneRect d) => d.Y + d.Height);
		double k = Math.Min(roomW / Math.Max(1.0, num - left), roomH / Math.Max(1.0, num2 - top));
		if (!double.IsFinite(k) || k < 0.0)
		{
			k = 0.0;
		}
		List<SceneRect> places = screens.Select((SceneRect d) => new SceneRect((d.X - left) * k, (d.Y - top) * k, d.Width * k, d.Height * k)).ToList();
		return new DeskFit(k, (num - left) * k, (num2 - top) * k, places);
	}

	public static IReadOnlyList<SceneRect> Rects(IEnumerable<DisplayInfo> displays)
	{
		return displays.Select((DisplayInfo d) => new SceneRect(d.Left, d.Top, d.Width, d.Height)).ToList();
	}

	public static double Aspect(IReadOnlyList<SceneRect> screens)
	{
		if (screens.Count == 0)
		{
			return 1.7777777777777777;
		}
		double num = screens.Max((SceneRect d) => d.X + d.Width) - screens.Min((SceneRect d) => d.X);
		double num2 = screens.Max((SceneRect d) => d.Y + d.Height) - screens.Min((SceneRect d) => d.Y);
		if (!(num > 0.0) || !(num2 > 0.0))
		{
			return 1.7777777777777777;
		}
		return num / num2;
	}
}
