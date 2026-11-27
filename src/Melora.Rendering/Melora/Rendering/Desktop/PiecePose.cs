using System.Numerics;

namespace Melora.Rendering.Desktop;

public readonly record struct PiecePose(Vector2 Position, double Rotation, double Scale, double Opacity);
