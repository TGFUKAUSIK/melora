using Melora.Media;

namespace Melora.Live;

public sealed class LiveCoverSong
{
	private string? song = "";

	private bool picture;

	public static string Of(Track? track)
	{
		if (!(track == null) && !string.IsNullOrWhiteSpace(track.Title))
		{
			return $"{track.App}\n{track.Artist}\n{track.Title}\n{track.Album}";
		}
		return "";
	}

	public bool Cover(bool cover, Track? track)
	{
		string text = Of(track);
		bool result = cover && picture && text.Length > 0 && text == song;
		picture = cover;
		song = ((!cover) ? "" : ((text.Length > 0) ? text : null));
		return result;
	}

	public void Song(Track? track)
	{
		if (song == null && picture)
		{
			string text = Of(track);
			if (text != null && text.Length > 0)
			{
				song = text;
			}
		}
	}

	public static bool Merged(bool waiting, bool waitingSame, bool sameSong)
	{
		if (sameSong)
		{
			return !waiting || waitingSame;
		}
		return false;
	}
}
