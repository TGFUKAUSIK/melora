namespace Melora.Island;

public readonly record struct Rect(double X, double Y, double Width, double Height)
{
	public double Right => X + Width;

	public double Bottom => Y + Height;

	public bool Contains(double x, double y)
	{
		if (x >= X && x <= Right && y >= Y)
		{
			return y <= Bottom;
		}
		return false;
	}

	public Rect Inflate(double d)
	{
		return new Rect(X - d, Y - d, Width + 2.0 * d, Height + 2.0 * d);
	}
}
