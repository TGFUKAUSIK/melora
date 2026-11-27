using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Melora.Audio;

internal sealed record SavedDuck([property: JsonPropertyName("at")] DateTimeOffset At, [property: JsonPropertyName("apps")] List<DuckedApp> Apps);
