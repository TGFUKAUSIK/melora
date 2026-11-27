namespace Melora.Desktop;

public static class DesktopLayerCheck
{
	public static bool Orphaned(DesktopLayer layer, bool windowAlive, long parent, bool parentAlive, long progman, uint parentProcess, uint progmanProcess)
	{
		if (!windowAlive)
		{
			return true;
		}
		if (layer == DesktopLayer.Bottom)
		{
			return false;
		}
		if (parent == 0L || !parentAlive || progman == 0L)
		{
			return true;
		}
		if (layer != DesktopLayer.Raised)
		{
			if (parentProcess != 0)
			{
				return parentProcess != progmanProcess;
			}
			return true;
		}
		return parent != progman;
	}
}
