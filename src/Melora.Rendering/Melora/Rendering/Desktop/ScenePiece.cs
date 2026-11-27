using System;
using System.Numerics;
using Melora.Desktop;
using Vortice.Direct2D1;

namespace Melora.Rendering.Desktop;

public sealed record ScenePiece(string Name, double Width, double Height, Vector2 Anchor, string Key, Action<ID2D1DeviceContext> Paint)
{
	public bool Spins { get; init; }

	public int Drift { get; init; } = -1;

	public double? MaxPixels { get; init; }

	public double Density { get; init; } = 1.0;

	public SceneRect? Fill { get; init; }
}
