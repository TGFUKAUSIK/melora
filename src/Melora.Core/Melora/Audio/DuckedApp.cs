using System.Text.Json.Serialization;

namespace Melora.Audio;

public sealed record DuckedApp([property: JsonPropertyName("key")] string Key, [property: JsonPropertyName("before")] double Before, [property: JsonPropertyName("ducked")] double Ducked);
