using System.Collections.Generic;
using Melora.Rendering;
using Melora.Weather;

namespace Melora.App.Preview;

internal sealed record FxLook(IReadOnlyList<FxMonitor> Monitors, Artwork? SpanPicture, bool Span, bool Parallax, double Amount, Precip? Weather);
