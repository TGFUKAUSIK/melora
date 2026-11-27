using Melora.Desktop;
using Melora.Rendering;

namespace Melora.App.Preview;

internal sealed record FxMonitor(FxRect Bounds, double Scale, bool Main, Artwork? Picture, bool Covered = true);
