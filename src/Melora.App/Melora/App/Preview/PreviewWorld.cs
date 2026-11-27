using Melora.Media;
using Melora.Rendering;
using Melora.Settings;
using Melora.Weather;

namespace Melora.App.Preview;

internal sealed record PreviewWorld(MeloraSettings Settings, Track? Track, Artwork? Art, string? Licence, Forecast? Forecast, bool LiveCan);
