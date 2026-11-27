using Melora.Desktop;

namespace Melora.Glow;

public readonly record struct GlowFrame(GlowStyle Style, double Wash, double Reach, double Strength, GlowRimLook Rim, Rgb First, Rgb Second);
