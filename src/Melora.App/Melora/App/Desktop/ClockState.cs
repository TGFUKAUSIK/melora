using System;
using System.Globalization;
using Melora.Desktop;
using Melora.Rendering;

namespace Melora.App.Desktop;

internal sealed class ClockState
{
	public ClockLook Look { get; set; } = ClockLook.Default;

	public double Width { get; set; } = 1920.0;

	public double Height { get; set; } = 1080.0;

	public SceneRect Work { get; set; } = new SceneRect(0.0, 0.0, 1920.0, 1032.0);

	public DateTime Now { get; set; } = DateTime.Now;

	public CultureInfo Region { get; set; } = CultureInfo.CurrentCulture;

	public Artwork? Art { get; set; }

	public ClockPlace Place { get; set; } = ClockPlace.Default;

	public WallpaperSample? Wallpaper { get; set; }
}
