using System;
using System.IO;
using Melora.Storage;

namespace Melora.Keys;

public static class KeySetFolders
{
	public static string Own => MeloraData.KeySoundsFolder;

	public static string Bundled => Path.Combine(AppContext.BaseDirectory, "Assets", "M9", "KeySounds");

	public static string?[] All()
	{
		return new string[2] { Own, Bundled };
	}
}
