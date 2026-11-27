using System.Text.Json.Serialization;

namespace Melora.Audio;

public sealed record OutputDevice([property: JsonPropertyName("id")] string Id, [property: JsonPropertyName("name")] string Name, [property: JsonPropertyName("kind")] OutputKind Kind);
