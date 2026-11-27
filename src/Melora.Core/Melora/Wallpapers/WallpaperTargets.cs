using System.IO;
using Melora.Ipc;
using Melora.Settings;

namespace Melora.Wallpapers;

public static class WallpaperTargets
{
	public static bool HasDesktop(this WallpaperTarget t)
	{
		return (t & WallpaperTarget.Desktop) != 0;
	}

	public static bool HasLock(this WallpaperTarget t)
	{
		return (t & WallpaperTarget.Lock) != 0;
	}

	public static WallpaperTarget Parse(string? key)
	{
		if (!(key == "lock"))
		{
			if (key == "both")
			{
				return WallpaperTarget.Both;
			}
			return WallpaperTarget.Desktop;
		}
		return WallpaperTarget.Lock;
	}

	public static string Key(WallpaperTarget target)
	{
		return target switch
		{
			WallpaperTarget.Lock => "lock", 
			WallpaperTarget.Both => "both", 
			_ => "desktop", 
		};
	}

	public static WallpaperSetRoute Route(UiMessage m)
	{
		WallpaperTarget num = Parse(m.WallpaperTarget);
		bool flag = num.HasDesktop();
		return new WallpaperSetRoute(num, flag, flag ? m.WallpaperSet : null);
	}

	public static string? LockPicture(MeloraSettings? s)
	{
		if (s == null || Looks.Background(s) != LockBackgroundKind.Picture || string.IsNullOrWhiteSpace(s.LockWallpaper))
		{
			return null;
		}
		return s.LockWallpaper;
	}

	public static void PutOnLock(MeloraSettings s, string path)
	{
		s.LockWallpaper = Path.GetFullPath(path);
		s.LockBackground = Looks.Key(LockBackgroundKind.Picture);
	}
}
