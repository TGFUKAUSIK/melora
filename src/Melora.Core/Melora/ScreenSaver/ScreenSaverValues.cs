using System.Text.Json.Serialization;

namespace Melora.ScreenSaver;

public sealed record ScreenSaverValues([property: JsonPropertyName("exe")] string? Exe, [property: JsonPropertyName("active")] string? Active, [property: JsonPropertyName("timeOut")] string? TimeOut, [property: JsonPropertyName("secure")] string? Secure);
