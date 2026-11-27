using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;

namespace Melora.Wallpapers;

public sealed class BundledWallpapers : IWallpaperFiles
{
	public static readonly IReadOnlyList<string> Kinds = new global::_003C_003Ez__ReadOnlyArray<string>(new string[3] { "thumb", "preview", "full" });

	private readonly string folder;

	private WallpaperCatalog? own;

	private WallpaperCatalog? lastSite;

	private readonly IWallpaperFiles _003Csite_003EP;

	public static string DefaultFolder => Path.Combine(AppContext.BaseDirectory, "Assets", "Wallpapers");

	public string Library => _003Csite_003EP.Library;

	public WallpaperCatalog Own => own ?? (own = ReadOwn(folder));

	public BundledWallpapers(IWallpaperFiles site, string? folder = null)
	{
		_003Csite_003EP = site;
		this.folder = folder ?? DefaultFolder;
	}

	public static int ShippedCount(string? folder = null)
	{
		return ReadOwn(folder ?? DefaultFolder).Items.Count;
	}

	public async Task<WallpaperCatalog> CatalogAsync(CancellationToken cancel = default(CancellationToken))
	{
		try
		{
			lastSite = await _003Csite_003EP.CatalogAsync(cancel);
		}
		catch (Exception ex) when (!cancel.IsCancellationRequested && (lastSite != null || Own.Items.Count > 0))
		{
			Log.Warn($"wallpapers: no catalog from the site ({ex.Message}); {((lastSite != null) ? "its last one and " : "")}the bundled ones shown");
		}
		return Merge(lastSite, Own);
	}

	public static WallpaperCatalog Merge(WallpaperCatalog? site, WallpaperCatalog own)
	{
		List<Wallpaper> list = new List<Wallpaper>(site?.Items ?? new List<Wallpaper>());
		HashSet<string> hashSet = new HashSet<string>(list.Select((Wallpaper w) => w.Id), StringComparer.OrdinalIgnoreCase);
		foreach (Wallpaper item in own.Items)
		{
			if (hashSet.Add(item.Id))
			{
				list.Add(item);
			}
		}
		List<string> list2 = new List<string>(site?.Categories ?? new List<string>());
		foreach (string c in own.Categories)
		{
			if (!list2.Contains<string>(c, StringComparer.Ordinal) && list.Any((Wallpaper w) => w.Category == c))
			{
				list2.Add(c);
			}
		}
		return new WallpaperCatalog
		{
			Categories = list2,
			Items = list
		};
	}

	public bool IsBundled(string id)
	{
		if (Own.Items.Any((Wallpaper w) => Same(w.Id, id)))
		{
			return !(lastSite?.Items.Any((Wallpaper w) => Same(w.Id, id)) ?? false);
		}
		return false;
	}

	public async Task<string> FileAsync(string kind, string id, CancellationToken cancel = default(CancellationToken))
	{
		if (!IsBundled(id))
		{
			try
			{
				return await _003Csite_003EP.FileAsync(kind, id, cancel);
			}
			catch (Exception ex) when (!cancel.IsCancellationRequested && Own.Items.Any((Wallpaper w) => Same(w.Id, id)))
			{
				Log.Warn($"wallpapers: {kind} of {id} not from the site ({ex.Message}); the bundled copy");
			}
		}
		return await FromBundleAsync(kind, id, cancel);
	}

	private async Task<string> FromBundleAsync(string kind, string id, CancellationToken cancel)
	{
		if (!WallpaperFiles.IsPlainId(id) || !Kinds.Contains(kind))
		{
			throw new ArgumentException("bad wallpaper");
		}
		string text = Path.Combine(folder, kind, id + ".jpg");
		if (kind != "full")
		{
			if (!File.Exists(text))
			{
				throw new FileNotFoundException("bundled wallpaper missing", text);
			}
			return text;
		}
		string kept = Path.Combine(Library, id + ".jpg");
		if (File.Exists(kept))
		{
			return kept;
		}
		Directory.CreateDirectory(Library);
		string tmp = kept + ".tmp";
		await using (FileStream from = new FileStream(text, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
		{
			await using FileStream to = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
			await from.CopyToAsync(to, cancel);
		}
		File.Move(tmp, kept, overwrite: true);
		return kept;
	}

	private static bool Same(string a, string b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	private static WallpaperCatalog ReadOwn(string folder)
	{
		try
		{
			WallpaperCatalog? obj = JsonSerializer.Deserialize(File.ReadAllText(Path.Combine(folder, "originals.json")), WallpaperJson.Default.WallpaperCatalog) ?? new WallpaperCatalog();
			obj.Items = obj.Items.Where((Wallpaper w) => WallpaperFiles.IsPlainId(w.Id) && Kinds.All((string k) => File.Exists(Path.Combine(folder, k, w.Id + ".jpg")))).ToList();
			return obj;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			Log.Warn("wallpapers: no bundled paintings (" + ex.Message + ")");
			return new WallpaperCatalog();
		}
	}
}
