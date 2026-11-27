using System;

namespace Melora.Desktop;

public readonly record struct ClockPlace(double X, double Y)
{
	public ClockPlace Clamped => new ClockPlace(double.IsFinite(X) ? Math.Clamp(X, 0.0, 1.0) : 0.5, double.IsFinite(Y) ? Math.Clamp(Y, 0.0, 1.0) : Default.Y);

	public static readonly ClockPlace Default = new ClockPlace(0.5, 0.473);

	public override string ToString()
	{
		return $"ClockPlace {{ X = {X}, Y = {Y} }}";
	}
}
