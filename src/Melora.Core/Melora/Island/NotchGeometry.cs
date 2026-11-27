namespace Melora.Island;

public readonly record struct NotchGeometry(Rect Notch, bool HasNotch, double Top)
{
	public Size NotchSize => new Size(Notch.Width, Notch.Height);

	public static readonly Size ClassicNotch = new Size(185.0, 32.0);

	public static readonly Size FloatingCore = new Size(64.0, 28.0);

	public const double FloatGap = 6.0;

	public static NotchGeometry For(double monitorWidth, IslandShapeChoice shape, double topInset = 0.0)
	{
		if (shape == IslandShapeChoice.Floating)
		{
			double num = topInset + 6.0;
			return new NotchGeometry(new Rect(monitorWidth / 2.0 - FloatingCore.Width / 2.0, num, FloatingCore.Width, FloatingCore.Height), HasNotch: false, num);
		}
		return new NotchGeometry(new Rect(monitorWidth / 2.0 - ClassicNotch.Width / 2.0, topInset, ClassicNotch.Width, ClassicNotch.Height), HasNotch: true, topInset);
	}
}
