using System;
using System.Threading;

namespace Melora.Ipc;

public sealed class PreviewAsker(string kind, string? part)
{
	private static long counter;

	private string? wanted;

	private string? asked;

	private long changedAt;

	private bool seen;

	public string Kind { get; } = kind;

	public string? Part { get; } = part;

	public long Waiting { get; private set; }

	public bool IsSeen => seen;

	public void Seen(bool on)
	{
		seen = on;
	}

	public void Want(string signature, long now)
	{
		if (!(signature == wanted))
		{
			wanted = signature;
			changedAt = now;
		}
	}

	public long? DueIn(long now)
	{
		if (seen && wanted != null && !(wanted == asked))
		{
			return Math.Max(0L, changedAt + 150 - now);
		}
		return null;
	}

	public UiMessage? Ask(long now, int width, int height)
	{
		if (DueIn(now) != 0)
		{
			return null;
		}
		asked = wanted;
		Waiting = Interlocked.Increment(ref counter);
		return Previews.Ask(Waiting, Kind, Part, width, height);
	}

	public bool Take(PreviewMessage answer)
	{
		if (Waiting == 0L || answer.Number != Waiting || answer.Kind != Kind || answer.Part != Part)
		{
			return false;
		}
		Waiting = 0L;
		return true;
	}

	public void Forget()
	{
		asked = null;
		Waiting = 0L;
	}
}
