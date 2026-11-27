using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Melora.Diagnostics;

namespace Melora.Platform.Desktop;

public sealed partial class ScreenState : NativeWindow
{
	private struct POWERBROADCAST_SETTING
	{
		public Guid PowerSetting;

		public uint DataLength;

		public byte Data;
	}

	private static readonly Guid ConsoleDisplayState = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47");

	private static readonly Guid AcDcPowerSource = new Guid("5D3E9A59-E9D5-4B00-A6BD-FF34FF516548");

	private static readonly Guid PowerSavingStatus = new Guid("E00958C0-C213-4ACE-AC77-FECCED2EEEA5");

	private static readonly Guid EnergySaverStatus = new Guid("550E8400-E29B-41D4-A716-446655440000");

	private const uint WM_POWERBROADCAST = 536u;

	private const uint WM_WTSSESSION_CHANGE = 689u;

	private const uint WTS_SESSION_LOCK = 7u;

	private const uint WTS_SESSION_UNLOCK = 8u;

	private const nint PBT_POWERSETTINGCHANGE = 32787;

	private readonly List<nint> registrations = new List<nint>();

	private readonly bool sessions;

	public bool DisplayOn { get; private set; } = true;

	public bool Locked { get; private set; }

	public bool OnBattery { get; private set; }

	public bool Saving { get; private set; }

	public bool EnergySaving { get; private set; }

	public bool LowPower
	{
		get
		{
			if (!OnBattery && !Saving)
			{
				return EnergySaving;
			}
			return true;
		}
	}

	public event Action? Changed;

	public ScreenState()
	{
		Create("Melora.ScreenState", 0u, 0u, 0, 0, 0, 0, "Melora screen state");
		Guid[] array = new Guid[4] { ConsoleDisplayState, AcDcPowerSource, PowerSavingStatus, EnergySaverStatus };
		for (int i = 0; i < array.Length; i++)
		{
			Guid setting = array[i];
			nint num = RegisterPowerSettingNotification(base.Handle, in setting, 0u);
			if (num != 0)
			{
				registrations.Add(num);
			}
		}
		sessions = WTSRegisterSessionNotification(base.Handle, 0u);
		if (!sessions)
		{
			Log.Info("screen state: no lock notifications (the live wallpaper goes on drawing under Windows' lock)");
		}
		Locked = SessionLocked();
	}

	private unsafe static bool SessionLocked()
	{
		if (!WTSQuerySessionInformationW(0, uint.MaxValue, 25, out var buffer, out var bytes) || buffer == 0)
		{
			return false;
		}
		try
		{
			if (bytes < 20 || *(uint*)buffer != 1)
			{
				return false;
			}
			return *(int*)(buffer + 16) == 0;
		}
		finally
		{
			WTSFreeMemory(buffer);
		}
	}

	protected unsafe override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 536u:
		{
			if (wParam != 32787 || lParam == 0)
			{
				break;
			}
			if (((POWERBROADCAST_SETTING*)lParam)->DataLength < 4)
			{
				return 1;
			}
			uint num = *(uint*)(&((POWERBROADCAST_SETTING*)lParam)->Data);
			if (((POWERBROADCAST_SETTING*)lParam)->PowerSetting == ConsoleDisplayState)
			{
				Set(() => DisplayOn, delegate(bool v)
				{
					DisplayOn = v;
				}, num != 0);
			}
			else if (((POWERBROADCAST_SETTING*)lParam)->PowerSetting == AcDcPowerSource)
			{
				Set(() => OnBattery, delegate(bool v)
				{
					OnBattery = v;
				}, num != 0);
			}
			else if (((POWERBROADCAST_SETTING*)lParam)->PowerSetting == PowerSavingStatus)
			{
				Set(() => Saving, delegate(bool v)
				{
					Saving = v;
				}, num != 0);
			}
			else if (((POWERBROADCAST_SETTING*)lParam)->PowerSetting == EnergySaverStatus)
			{
				Set(() => EnergySaving, delegate(bool v)
				{
					EnergySaving = v;
				}, num != 0);
			}
			return 1;
		}
		case 689u:
			switch (wParam)
			{
			case 7:
				Set(() => Locked, delegate(bool v)
				{
					Locked = v;
				}, value: true);
				break;
			case 8:
				Set(() => Locked, delegate(bool v)
				{
					Locked = v;
				}, value: false);
				break;
			}
			return 0;
		}
		return null;
	}

	private void Set(Func<bool> get, Action<bool> set, bool value)
	{
		if (get() == value)
		{
			return;
		}
		set(value);
		try
		{
			this.Changed?.Invoke();
		}
		catch (Exception e)
		{
			Log.Error("screen state", e);
		}
	}

	public override void Dispose()
	{
		foreach (nint registration in registrations)
		{
			UnregisterPowerSettingNotification(registration);
		}
		registrations.Clear();
		if (sessions && base.Handle != 0)
		{
			WTSUnRegisterSessionNotification(base.Handle);
		}
		base.Dispose();
	}

	[SkipLocalsInit]
	private static unsafe nint RegisterPowerSettingNotification(nint recipient, in Guid setting, uint flags)
	{
		nint result;
		fixed (Guid* _setting_native = &setting)
		{
			result = __PInvoke(recipient, _setting_native, flags);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "RegisterPowerSettingNotification", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(nint __recipient_native, Guid* __setting_native, uint __flags_native);
	}

	[DllImport("user32.dll", EntryPoint = "UnregisterPowerSettingNotification", ExactSpelling = true)]
	private static extern bool UnregisterPowerSettingNotification(nint handle);


	[DllImport("wtsapi32.dll", EntryPoint = "WTSRegisterSessionNotification", ExactSpelling = true)]
	private static extern bool WTSRegisterSessionNotification(nint hwnd, uint flags);


	[DllImport("wtsapi32.dll", EntryPoint = "WTSUnRegisterSessionNotification", ExactSpelling = true)]
	private static extern bool WTSUnRegisterSessionNotification(nint hwnd);


	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool WTSQuerySessionInformationW(nint server, uint session, int infoClass, out nint buffer, out uint bytes)
	{
		buffer = 0;
		bytes = 0u;
		int num;
		fixed (uint* _bytes_native = &bytes)
		{
			fixed (nint* _buffer_native = &buffer)
			{
				num = __PInvoke(server, session, infoClass, _buffer_native, _bytes_native);
			}
		}
		return num != 0;
		[DllImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __server_native, uint __session_native, int __infoClass_native, nint* __buffer_native, uint* __bytes_native);
	}

	[DllImport("wtsapi32.dll", ExactSpelling = true)]
	private static extern void WTSFreeMemory(nint memory);
}
