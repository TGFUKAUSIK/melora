namespace Melora.Desktop;

public readonly record struct SceneRect(double X, double Y, double Width, double Height)
{
	public double MidX => X + Width / 2.0;

	public double MidY => Y + Height / 2.0;

	public bool Contains(double x, double y)
	{
		if (x >= X && x <= X + Width && y >= Y)
		{
			return y <= Y + Height;
		}
		return false;
	}
}
