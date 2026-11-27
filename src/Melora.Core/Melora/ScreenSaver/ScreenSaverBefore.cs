using System.Text.Json;
using System.Text.Json.Serialization;

namespace Melora.ScreenSaver;

public sealed record ScreenSaverBefore([property: JsonPropertyName("values")] ScreenSaverValues Values, [property: JsonPropertyName("live")] ScreenSaverLive Live)
{
	public JsonElement ToJson()
	{
		return JsonSerializer.SerializeToElement(this, ScreenSaverJson.Default.ScreenSaverBefore);
	}

	public static ScreenSaverBefore? FromJson(JsonElement e)
	{
		if (e.ValueKind != JsonValueKind.Object)
		{
			return null;
		}
		try
		{
			ScreenSaverBefore screenSaverBefore = e.Deserialize(ScreenSaverJson.Default.ScreenSaverBefore);
			return ((object)screenSaverBefore != null && (object)screenSaverBefore.Values != null && (object)screenSaverBefore.Live != null) ? screenSaverBefore : null;
		}
		catch (JsonException)
		{
			return null;
		}
	}
}
