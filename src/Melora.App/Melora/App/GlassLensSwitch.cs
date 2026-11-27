using System;
using Melora.Diagnostics;
using Melora.Island;
using Windows.System;
using Windows.System.Power;
using Windows.UI.ViewManagement;

namespace Melora.App;

public sealed class GlassLensSwitch
{
	private static readonly int build = Environment.OSVersion.Version.Build;

	private readonly UISettings? ui;

	private readonly DispatcherQueue queue;

	public bool On { get; private set; }

	public event Action? Changed;

	public GlassLensSwitch(DispatcherQueue queue)
	{
		GlassLensSwitch glassLensSwitch = this;
		this.queue = queue;
		if (build < 22000)
		{
			return;
		}
		try
		{
			ui = new UISettings();
			ui.AdvancedEffectsEnabledChanged += delegate
			{
				queue.TryEnqueue(delegate
				{
					Guard.Run("glass: transparency effects changed", glassLensSwitch.Decide);
				});
			};
			PowerManager.EnergySaverStatusChanged += delegate
			{
				queue.TryEnqueue(delegate
				{
					Guard.Run("glass: energy saver changed", glassLensSwitch.Decide);
				});
			};
		}
		catch (Exception ex)
		{
			Log.Warn("glass: can't follow transparency effects or Energy Saver (no lens): " + ex.Message);
			ui = null;
		}
		On = Now();
		Log.Info($"glass: lens {(On ? "on" : "off")} (Windows {build})");
	}

	private bool Now()
	{
		if (ui == null)
		{
			return false;
		}
		try
		{
			return GlassLook.LensOn(build, ui.AdvancedEffectsEnabled, PowerManager.EnergySaverStatus == EnergySaverStatus.On);
		}
		catch
		{
			return false;
		}
	}

	private void Decide()
	{
		bool flag = Now();
		if (flag != On)
		{
			On = flag;
			Log.Info("glass: lens " + (On ? "on" : "off"));
			this.Changed?.Invoke();
		}
	}
}
