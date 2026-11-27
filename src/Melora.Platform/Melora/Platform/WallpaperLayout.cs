using System.Collections.Generic;

namespace Melora.Platform;

public sealed record WallpaperLayout(bool Span, IReadOnlyList<(Native.RECT Bounds, string Path)> Monitors);
