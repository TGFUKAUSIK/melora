using System;

namespace Melora.Lock;

public static class LockModes
{
	public static LockMode AfterCoverClick(LockMode mode)
	{
		return mode switch
		{
			LockMode.Normal => LockMode.Enlarged, 
			LockMode.Enlarged => LockMode.Lyrics, 
			_ => LockMode.Normal, 
		};
	}

	public static LockMode? NextView(LockMode mode, bool hasCover, bool hasWords)
	{
		LockMode[] array = new LockMode[3]
		{
			LockMode.Normal,
			LockMode.Enlarged,
			LockMode.Lyrics
		};
		int num = Array.IndexOf(array, mode);
		for (int i = 1; i < array.Length; i++)
		{
			LockMode lockMode = array[(num + i) % array.Length];
			if (lockMode switch
			{
				LockMode.Enlarged => hasCover, 
				LockMode.Lyrics => hasWords, 
				_ => true, 
			})
			{
				return lockMode;
			}
		}
		return null;
	}

	public static bool HasWords(LockLyricsStatus status, int lines)
	{
		bool flag = status == LockLyricsStatus.Loading;
		if (!flag)
		{
			bool flag2 = (uint)(status - 2) <= 1u;
			flag = flag2 && lines > 0;
		}
		return flag;
	}

	public static string? Hint(LockMode mode, bool coverHintSeen, bool lyricsHintSeen)
	{
		if (mode != LockMode.Normal || coverHintSeen)
		{
			if (mode != LockMode.Enlarged || lyricsHintSeen)
			{
				return null;
			}
			return "Lock.HintLyrics";
		}
		return "Lock.HintCover";
	}
}
