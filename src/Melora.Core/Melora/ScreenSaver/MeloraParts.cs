using System;

namespace Melora.ScreenSaver;

[Flags]
public enum MeloraParts : long
{
	None = 0L,
	SingleInstance = 1L,
	TrayIcons = 2L,
	Island = 4L,
	Hotkeys = 8L,
	Taskbar = 0x10L,
	Updater = 0x20L,
	UiProcess = 0x40L,
	DesktopScene = 0x80L,
	Mixer = 0x100L,
	LicenceWrites = 0x200L,
	SettingsWrites = 0x400L,
	ScreenSaverSetup = 0x800L,
	RestoreAtExit = 0x1000L,
	LockScreenPicture = 0x2000L,
	SignInTile = 0x4000L,
	IdleLock = 0x8000L,
	SessionSounds = 0x10000L,
	MediaSessions = 0x1000000L,
	Covers = 0x2000000L,
	Lyrics = 0x4000000L,
	Outputs = 0x8000000L,
	MeloraLock = 0x10000000L,
	LockSounds = 0x20000000L,
	BeatGlow = 0x40000000L
}
