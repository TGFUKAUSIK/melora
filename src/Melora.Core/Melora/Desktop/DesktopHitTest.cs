using System.Collections.Generic;
using System.Linq;

namespace Melora.Desktop;

public static class DesktopHitTest
{
	public static bool IsDropSpot(double x, double y, IEnumerable<SceneRect> workAreas, SceneRect island)
	{
		SceneRect sceneRect = new SceneRect(island.X - 8.0, island.Y - 8.0, island.Width + 16.0, island.Height + 16.0);
		if (workAreas.Any((SceneRect a) => a.Contains(x, y)))
		{
			return !sceneRect.Contains(x, y);
		}
		return false;
	}
}
