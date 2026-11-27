namespace Melora.Desktop;

public readonly record struct FaceCut(double Dx, double Dy)
{
	public static readonly FaceCut Level = new FaceCut(1.0, 0.0);
}
