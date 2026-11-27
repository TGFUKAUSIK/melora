using System;
using Windows.System;

namespace Melora.App.Lock;

internal sealed class DispatcherQueueTimerHolder
{
	private readonly DispatcherQueueTimer timer;

	private Action? next;

	public DispatcherQueueTimerHolder(DispatcherQueue queue)
	{
		timer = queue.CreateTimer();
		timer.IsRepeating = false;
		timer.Tick += delegate
		{
			timer.Stop();
			Action run = next;
			next = null;
			Guard.Run("Melora lock: later", delegate
			{
				run?.Invoke();
			});
		};
	}

	public void Once(TimeSpan after, Action action)
	{
		next = action;
		timer.Stop();
		timer.Interval = after;
		timer.Start();
	}

	public void Stop()
	{
		timer.Stop();
		next = null;
	}
}
