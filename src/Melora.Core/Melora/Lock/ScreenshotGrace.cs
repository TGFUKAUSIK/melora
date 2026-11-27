namespace Melora.Lock;

public sealed class ScreenshotGrace
{
	public const long Longest = 60000L;

	public const long OverlayWait = 1500L;

	public const long LateOverlay = 10000L;

	private long? since;

	private long? shot;

	private nint from;

	private nint overlay;

	public nint Overlay => overlay;

	public bool Begun => since.HasValue;

	public bool EndedWithNoOverlay { get; private set; }

	public void Begin(long now, nint foreground)
	{
		bool num = Active(now);
		EndedWithNoOverlay = false;
		since = (shot = now);
		if (!num)
		{
			from = foreground;
			overlay = 0;
		}
	}

	public void End()
	{
		since = (shot = null);
		from = (overlay = 0);
		EndedWithNoOverlay = false;
	}

	public bool Active(long now)
	{
		long? num = since;
		if (num.HasValue)
		{
			long valueOrDefault = num.GetValueOrDefault();
			long num2 = now - valueOrDefault;
			if (num2 >= 0 && num2 < 60000 && (overlay != 0 || num2 < 1500))
			{
				return true;
			}
			if (num2 >= 0 && num2 < 60000 && overlay == 0)
			{
				since = null;
				EndedWithNoOverlay = true;
				return false;
			}
			End();
			return false;
		}
		return false;
	}

	public bool ClicksPass(long now)
	{
		return Active(now);
	}

	public bool EscPasses(long now)
	{
		if (Active(now))
		{
			return overlay != 0;
		}
		return false;
	}

	public void Foreground(nint window, long now)
	{
		if (window == 0)
		{
			return;
		}
		if (!Active(now))
		{
			if (since.HasValue)
			{
				return;
			}
			long? num = shot;
			if (num.HasValue)
			{
				long valueOrDefault = num.GetValueOrDefault();
				if (now - valueOrDefault >= 0 && now - valueOrDefault < 10000 && window != from)
				{
					since = valueOrDefault;
					overlay = window;
					EndedWithNoOverlay = false;
				}
			}
		}
		else if (window == from)
		{
			if (overlay != 0)
			{
				End();
			}
		}
		else
		{
			overlay = window;
		}
	}

	public void OverlayGone()
	{
		if (overlay != 0)
		{
			End();
		}
	}
}
