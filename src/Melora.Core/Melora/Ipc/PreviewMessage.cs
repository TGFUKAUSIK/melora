using System.Text.Json.Serialization;

namespace Melora.Ipc;

public sealed class PreviewMessage
{
	[JsonPropertyName("number")]
	public long Number { get; set; }

	[JsonPropertyName("kind")]
	public string Kind { get; set; } = "";

	[JsonPropertyName("part")]
	public string? Part { get; set; }

	[JsonPropertyName("width")]
	public int Width { get; set; }

	[JsonPropertyName("height")]
	public int Height { get; set; }

	[JsonPropertyName("path")]
	public string? Path { get; set; }

	[JsonPropertyName("problem")]
	public string? Problem { get; set; }
}
