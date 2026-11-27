namespace Melora.Media;

public sealed record Track(string App, string Title, string Artist, bool Playing, double Position, double Duration, string ArtworkKey, string Album = "", string AlbumArtist = "", bool Video = false, string Site = "", bool Controls = true, bool? Shuffle = null, bool NotMusic = false)
{
	public static Track Demo => new Track("Spotify", "Golden Hour", "Nova Lane", Playing: true, 74.0, 214.0, "demo:golden-hour", "Night Signals", "Nova Lane", Video: false, "", Controls: true, false);
}
