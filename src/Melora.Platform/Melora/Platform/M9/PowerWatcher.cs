using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Melora.Diagnostics;

namespace Melora.Platform.M9;

public sealed partial class PowerWatcher : NativeWindow
{
	private struct POWERBROADCAST_SETTING
	{
		public Guid PowerSetting;

		public uint DataLength;

		public byte Data;
	}

	private static readonly Guid AcDcPowerSource = new Guid("5d3e9a59-e9D5-4b00-a6bd-ff34ff516548");

	private nint registration;

	private bool? onCharger;

	public Action<double>? Plugged { get; set; }

	public PowerWatcher()
	{
		Create("Melora.Power", 0u, 0u, 0, 0, 0, 0);
		if (Native.HasBattery())
		{
			Guid setting = AcDcPowerSource;
			registration = RegisterPowerSettingNotification(base.Handle, ref setting, 0u);
			if (registration == 0)
			{
				Log.Info("power: no notifications for the charger");
			}
		}
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		if (msg != 536 || wParam != 32787)
		{
			return null;
		}
		if (Marshal.PtrToStructure<POWERBROADCAST_SETTING>(lParam).PowerSetting != AcDcPowerSource)
		{
			return 1;
		}
		bool flag = Marshal.ReadInt32(lParam, ((IntPtr)Marshal.OffsetOf<POWERBROADCAST_SETTING>("Data")).ToInt32()) == 0;
		bool flag2 = onCharger ?? flag;
		onCharger = flag;
		if (flag && !flag2 && Native.GetSystemPowerStatus(out var s) && s.BatteryLifePercent <= 100)
		{
			Log.Info($"power: plugged in at {s.BatteryLifePercent}%");
			Plugged?.Invoke((double)(int)s.BatteryLifePercent / 100.0);
		}
		return 1;
	}

	public override void Dispose()
	{
		if (registration != 0)
		{
			UnregisterPowerSettingNotification(registration);
		}
		registration = 0;
		base.Dispose();
	}

	[SkipLocalsInit]
	private static unsafe nint RegisterPowerSettingNotification(nint recipient, ref Guid setting, uint flags)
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

}
