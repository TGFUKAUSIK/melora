using Melora.Settings;

namespace Melora.Desktop;

public static class DesktopScenes
{
	public static bool Shows(bool on, DesktopStyle style, bool liveAlways, bool music, bool allowed)
	{
		if (on && allowed)
		{
			if (!music)
			{
				if (liveAlways)
				{
					return style == DesktopStyle.Live;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public static bool Shows(MeloraSettings s, bool music, bool allowed)
	{
		return Shows(s.DesktopTurntable, DesktopStyles.Parse(s.DesktopStyle), s.LiveAlways, music, allowed);
	}
}
