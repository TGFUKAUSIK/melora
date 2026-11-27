using System;
using System.Globalization;
using Melora.Desktop;
using Melora.Media;
using Melora.Rendering;

namespace Melora.App.Preview;

internal sealed record DeskLook(Artwork? Wallpaper, ClockLook Clock, ClockPlace ClockAt, bool ClockShown, bool ClockFaint, bool PlayerShown, bool PlayerFaint, bool PlayerUnderClock, ClockPlace PlayerAt, double PlayerSize, double PlayerOpacity, Track Track, Artwork? Art, DateTime Now, CultureInfo Region)
{
	public WallpaperSample? Sample { get; init; }
}
