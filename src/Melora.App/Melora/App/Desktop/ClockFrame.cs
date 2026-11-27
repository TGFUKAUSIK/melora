using System.Collections.Generic;
using Melora.Desktop;

namespace Melora.App.Desktop;

internal sealed record ClockFrame(List<ClockPiece> Pieces, double Left, double Top, double Right, double Bottom, double Cap)
{
	public double SceneTop(double width, double height)
	{
		if (Pieces.Count != 0)
		{
			return ClockLayout.SceneTop(width, height, Left, Right, Top, Bottom, Cap);
		}
		return 0.0;
	}

	public double SceneBottom(double width, double height)
	{
		if (Pieces.Count != 0)
		{
			return ClockLayout.SceneBottom(width, height, Left, Right, Top, Bottom, Cap);
		}
		return 0.0;
	}
}
