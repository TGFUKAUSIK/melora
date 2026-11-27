using System;
using System.Text.Json.Serialization;

namespace Melora.Settings;

public sealed class IslandTaskItem
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = Guid.NewGuid().ToString().ToUpperInvariant();

	[JsonPropertyName("title")]
	public string Title { get; set; } = "";

	[JsonPropertyName("ticked")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public DateTimeOffset? Ticked { get; set; }
}
