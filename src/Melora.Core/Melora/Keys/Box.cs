namespace Melora.Keys;

public readonly record struct Box(double Left, double Top, double Right, double Bottom)
{
	public double Width => Right - Left;

	public double Height => Bottom - Top;

	public bool Intersects(Box o)
	{
		if (Left < o.Right && o.Left < Right && Top < o.Bottom)
		{
			return o.Top < Bottom;
		}
		return false;
	}
}
