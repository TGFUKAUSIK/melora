namespace Melora.ScreenSaver;

public static class MeloraRun
{
	public const MeloraParts Lock = MeloraParts.MediaSessions | MeloraParts.Covers | MeloraParts.Lyrics | MeloraParts.Outputs | MeloraParts.MeloraLock | MeloraParts.LockSounds;

	public const MeloraParts App = MeloraParts.SingleInstance | MeloraParts.TrayIcons | MeloraParts.Island | MeloraParts.Hotkeys | MeloraParts.Taskbar | MeloraParts.Updater | MeloraParts.UiProcess | MeloraParts.DesktopScene | MeloraParts.Mixer | MeloraParts.LicenceWrites | MeloraParts.SettingsWrites | MeloraParts.ScreenSaverSetup | MeloraParts.RestoreAtExit | MeloraParts.LockScreenPicture | MeloraParts.SignInTile | MeloraParts.IdleLock | MeloraParts.SessionSounds | MeloraParts.MediaSessions | MeloraParts.Covers | MeloraParts.Lyrics | MeloraParts.Outputs | MeloraParts.MeloraLock | MeloraParts.LockSounds | MeloraParts.BeatGlow;

	public static MeloraParts ScreenSaverHost(bool beatGlow, bool glowOnLock)
	{
		return (MeloraParts)(0x3F000000L | (long)((beatGlow && glowOnLock) ? 1073741824 : 0));
	}

	public static bool Has(this MeloraParts parts, MeloraParts part)
	{
		return (parts & part) == part;
	}
}
