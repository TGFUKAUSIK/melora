using System.Threading;
using System.Threading.Tasks;

namespace Melora.Wallpapers;

public interface IWallpaperFiles
{
	string Library { get; }

	Task<WallpaperCatalog> CatalogAsync(CancellationToken cancel = default(CancellationToken));

	Task<string> FileAsync(string kind, string id, CancellationToken cancel = default(CancellationToken));
}
