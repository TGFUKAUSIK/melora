using System.Collections.Generic;

namespace Melora.Wallpapers;

public interface IDesktop
{
	IReadOnlyList<string> Monitors { get; }

	string Recorded { get; }

	string Wallpaper(string? monitor = null);

	void Set(string file, string? monitor = null);
}
