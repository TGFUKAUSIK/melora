namespace Melora.Desktop;

public readonly record struct FaceStep(FacePoint To, double Radius = 0.0, bool Clockwise = true)
{
	public bool Arc => Radius > 0.0;
}
