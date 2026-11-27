namespace Melora.Weather;

public readonly record struct Particle(bool Flake, double X0, double Phase, double Rate, double Length, double Width, double Opacity, double Sway, double SwayRate, double SwayPhase);
