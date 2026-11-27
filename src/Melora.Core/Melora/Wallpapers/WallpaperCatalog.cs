using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Melora.Wallpapers;

public sealed class WallpaperCatalog
{
	[JsonPropertyName("categories")]
	public List<string> Categories { get; set; } = new List<string>();

	[JsonPropertyName("items")]
	public List<Wallpaper> Items { get; set; } = new List<Wallpaper>();
}
