using System.Numerics;
using Melora.Desktop;
using Melora.Media;

namespace Melora.Rendering.Desktop;

public sealed class SceneState
{
	public DesktopStyle Style { get; set; }

	public double Width { get; set; } = 1470.0;

	public double Height { get; set; } = 956.0;

	public Track? Track { get; set; }

	public double Position { get; set; }

	public Artwork? Art { get; set; }

	public SceneLyrics Lyrics { get; set; } = SceneLyrics.None;

	public bool Settled { get; set; } = true;

	public Vector2? Landing { get; set; }

	public bool LyricsShown { get; set; }

	public bool LyricsResting { get; set; } = true;

	public bool LiveFill { get; set; }

	public bool CoverHovered { get; set; }

	public bool Playing => Track?.Playing ?? false;

	public double K => DesktopLayout.Scale(Width, Height);

	public CoverPalette Palette => Art?.ScenePalette ?? CoverPalette.Plain;
}
