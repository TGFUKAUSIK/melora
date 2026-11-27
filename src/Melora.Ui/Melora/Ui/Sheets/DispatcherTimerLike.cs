using System;
using Microsoft.UI.Dispatching;

namespace Melora.Ui.Sheets;

internal sealed class DispatcherTimerLike
{
	private readonly DispatcherQueueTimer timer;

	public DispatcherTimerLike(TimeSpan after, Action action)
	{
		DispatcherTimerLike dispatcherTimerLike = this;
		timer = DispatcherQueue.GetForCurrentThread().CreateTimer();
		timer.Interval = after;
		timer.IsRepeating = false;
		timer.Tick += delegate
		{
			dispatcherTimerLike.timer.Stop();
			action();
		};
	}

	public void Restart()
	{
		timer.Stop();
		timer.Start();
	}

	public void Stop()
	{
		timer.Stop();
	}
}
