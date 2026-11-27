namespace Melora.Media;

public sealed record CoverCandidate(string Artist, string Title, string Album, string AlbumArtist, string ArtworkUrl)
{
	public CoverSource Source { get; init; }

	public string? BigUrl { get; init; }

	public int BigSide { get; init; }

	public bool Various { get; init; }
}
