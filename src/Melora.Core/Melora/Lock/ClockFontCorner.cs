using Melora.Desktop;

namespace Melora.Lock;

public static class ClockFontCorner
{
	public const double Button = 34.0;

	public const double Margin = 22.0;

	public const double Gap = 10.0;

	public static readonly LockSize Card = new LockSize(320.0, 326.0);

	private const double TileX = 14.0;

	private const double TileY = 40.0;

	private const double TileW = 92.0;

	private const double TileH = 72.0;

	private const double TileGap = 8.0;

	public static LockSize Collapsed => new LockSize(78.0, 78.0);

	public static LockSize Expanded => new LockSize(Card.Width + 44.0, Card.Height + 10.0 + 34.0 + 44.0);

	public static SceneRect GlassRow
	{
		get
		{
			SceneRect sceneRect = Tile(LockClockFonts.All.Length - 1);
			return new SceneRect(14.0, sceneRect.Y + sceneRect.Height + 10.0, Card.Width - 28.0, 30.0);
		}
	}

	public static SceneRect Tile(int i)
	{
		if (i < 6)
		{
			return new SceneRect(14.0 + (double)(i % 3) * 100.0, 40.0 + (double)(i / 3) * 80.0, 92.0, 72.0);
		}
		return new SceneRect(14.0, 40.0 + (double)(i - 4) * 80.0, 292.0, 72.0);
	}

	public static int? TileAt(double x, double y)
	{
		for (int i = 0; i < LockClockFonts.All.Length; i++)
		{
			if (Tile(i).Contains(x, y))
			{
				return i;
			}
		}
		return null;
	}
}
