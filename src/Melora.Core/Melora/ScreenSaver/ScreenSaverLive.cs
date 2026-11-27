using System.Text.Json.Serialization;

namespace Melora.ScreenSaver;

public sealed record ScreenSaverLive([property: JsonPropertyName("active")] bool Active, [property: JsonPropertyName("timeOut")] int TimeOutSeconds, [property: JsonPropertyName("secure")] bool Secure);
