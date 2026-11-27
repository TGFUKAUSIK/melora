using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Melora.Wallpapers;

public sealed record SpanPictures([property: JsonPropertyName("spread")] string Spread, [property: JsonPropertyName("monitors")] Dictionary<string, string> Monitors);
