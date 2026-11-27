using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Melora.Storage;

namespace Melora.Wallpapers;

public sealed record OwnWallpaperSet(string Path, string? Monitor, string[] Before, long AtMs)
{
	public const long SettlingMs = 15000L;

	public bool Covers(string? monitor)
	{
		if (Monitor != null)
		{
			if (monitor != null)
			{
				return string.Equals(Monitor, monitor, StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
		return true;
	}

	public string Seen(string read, string? monitor, long nowMs)
	{
		if (!Covers(monitor) || Math.Abs(nowMs - AtMs) > 15000)
		{
			return read;
		}
		if (read.Length == 0)
		{
			return Path;
		}
		if (MeloraData.Same(read, Path))
		{
			return read;
		}
		if (!Before.Any((string b) => MeloraData.Same(read, b)))
		{
			return read;
		}
		return Path;
	}

	[CompilerGenerated]
	private OwnWallpaperSet(OwnWallpaperSet original)
	{
		Path = original.Path;
		Monitor = original.Monitor;
		Before = original.Before;
		AtMs = original.AtMs;
	}
}
