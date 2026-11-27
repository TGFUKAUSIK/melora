using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Melora.Audio;

public sealed record MixerState([property: JsonPropertyName("outputs")] IReadOnlyList<OutputDevice> Outputs, [property: JsonPropertyName("default")] string? DefaultId, [property: JsonPropertyName("volume")] double Volume, [property: JsonPropertyName("muted")] bool Muted, [property: JsonPropertyName("apps")] IReadOnlyList<AppAudio> Apps, [property: JsonPropertyName("perAppOutput")] bool PerAppOutput, [property: JsonPropertyName("brightness")] double? Brightness);
