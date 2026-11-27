using System.Text.Json.Serialization;

namespace Melora.Wallpapers;

public sealed record Wallpaper
{
	[JsonPropertyName("id")]
	public string Id { get; init; } = "";

	[JsonPropertyName("title")]
	public string Title { get; init; } = "";

	[JsonPropertyName("category")]
	public string Category { get; init; } = "";
}
