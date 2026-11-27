using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Windows.System;

namespace Melora.Platform.Audio;

internal sealed class AudioThreads(DispatcherQueue? queue)
{
	private static readonly object inTurnGate = new object();

	private static Task inTurnTail = Task.CompletedTask;

	public static AudioThreads ForCurrentThread()
	{
		DispatcherQueue queue = null;
		try
		{
			queue = DispatcherQueue.GetForCurrentThread();
		}
		catch (Exception)
		{
		}
		return new AudioThreads(queue);
	}

	public void Post(Action action)
	{
		if (queue == null || queue.HasThreadAccess)
		{
			Safe(action);
			return;
		}
		queue.TryEnqueue(delegate
		{
			Safe(action);
		});
	}

	public static T Mta<T>(Func<T> work)
	{
		if (Thread.CurrentThread.GetApartmentState() != ApartmentState.MTA)
		{
			return Task.Run(work).GetAwaiter().GetResult();
		}
		return work();
	}

	public static void Mta(Action work)
	{
		Mta(delegate
		{
			work();
			return 0;
		});
	}

	public static void Later(Action work)
	{
		Task.Run(delegate
		{
			Safe(work);
		});
	}

	public static void InTurn(Action work)
	{
		lock (inTurnGate)
		{
			inTurnTail = inTurnTail.ContinueWith(delegate
			{
				try
				{
					Safe(work);
				}
				catch (Exception e)
				{
					Log.Error("audio: a change", e);
				}
			}, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
		}
	}

	private static void Safe(Action action)
	{
		try
		{
			action();
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException || ex is InvalidComObjectException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			Log.Info("audio: " + ex.GetType().Name + " " + ex.Message);
		}
	}
}
