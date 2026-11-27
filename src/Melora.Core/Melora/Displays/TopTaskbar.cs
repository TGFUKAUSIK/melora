namespace Melora.Displays;

public static class TopTaskbar
{
	public static bool AlongTop((int Left, int Top, int Right, int Bottom) bar, (int Left, int Top, int Right, int Bottom) monitor, bool topOnAnother)
	{
		if (bar.Left >= monitor.Right || bar.Right <= monitor.Left)
		{
			return false;
		}
		if (bar.Right - bar.Left <= bar.Bottom - bar.Top)
		{
			return false;
		}
		if (bar.Top > monitor.Top || bar.Bottom <= monitor.Top)
		{
			return false;
		}
		if (bar.Bottom - monitor.Top > (monitor.Bottom - monitor.Top) / 2)
		{
			return false;
		}
		if (bar.Top == monitor.Top || !topOnAnother)
		{
			return true;
		}
		return monitor.Top - bar.Top > bar.Bottom - monitor.Top;
	}
}
