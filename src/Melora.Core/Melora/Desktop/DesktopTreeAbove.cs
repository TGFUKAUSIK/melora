namespace Melora.Desktop;

public static class DesktopTreeAbove
{
	public static (DesktopLayer Layer, long Parent) Choose(DesktopWindows w, int build, bool fuseBlown)
	{
		if (fuseBlown || w.Progman == 0L)
		{
			return (Layer: DesktopLayer.Bottom, Parent: 0L);
		}
		bool iconsInProgman = w.IconsInProgman;
		bool flag = w.IconsWorkerW != 0;
		if (iconsInProgman && (!flag || build >= 26100))
		{
			return (Layer: DesktopLayer.Raised, Parent: w.Progman);
		}
		if (flag)
		{
			return (Layer: DesktopLayer.Classic, Parent: w.IconsWorkerW);
		}
		return (Layer: DesktopLayer.Bottom, Parent: 0L);
	}
}
