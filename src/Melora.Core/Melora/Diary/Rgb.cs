using System;

namespace Melora.Diary;

public readonly record struct Rgb(double R, double G, double B)
{
	public byte R8 => (byte)Math.Round(Math.Clamp(R, 0.0, 1.0) * 255.0);

	public byte G8 => (byte)Math.Round(Math.Clamp(G, 0.0, 1.0) * 255.0);

	public byte B8 => (byte)Math.Round(Math.Clamp(B, 0.0, 1.0) * 255.0);
}
