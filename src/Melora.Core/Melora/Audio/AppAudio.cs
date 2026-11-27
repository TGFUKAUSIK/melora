using System.Text.Json.Serialization;

namespace Melora.Audio;

public sealed record AppAudio([property: JsonPropertyName("key")] string Key, [property: JsonPropertyName("name")] string Name, [property: JsonPropertyName("icon")] string? IconPath, [property: JsonPropertyName("volume")] double Volume, [property: JsonPropertyName("muted")] bool Muted, [property: JsonPropertyName("output")] string? OutputId, [property: JsonPropertyName("active")] bool Active);
