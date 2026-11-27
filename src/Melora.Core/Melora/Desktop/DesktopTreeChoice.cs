namespace Melora.Desktop;

public static class DesktopTreeChoice
{
	public static (DesktopLayer Layer, long Parent) Choose(DesktopWindows w, int build, bool fuseBlown)
	{
		if (fuseBlown || w.Progman == 0L)
		{
			return (Layer: DesktopLayer.Bottom, Parent: 0L);
		}
		bool num = w.IconsInProgman && w.ProgmanWorkerW != 0;
		bool flag = w.IconsWorkerW != 0L && w.WallpaperWorkerW != 0L && !w.IconsInProgman;
		if (num && (!flag || build >= 26100))
		{
			return (Layer: DesktopLayer.Raised, Parent: w.Progman);
		}
		if (flag)
		{
			return (Layer: DesktopLayer.Classic, Parent: w.WallpaperWorkerW);
		}
		return (Layer: DesktopLayer.Bottom, Parent: 0L);
	}
}
