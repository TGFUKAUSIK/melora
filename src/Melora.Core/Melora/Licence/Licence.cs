using System;

namespace Melora.Licence;

public enum LicenceStatus
{
	Free,
	Trial,
	TrialOver,
	Activated
}

public enum TrialNoticeKind
{
	None,
	LastDay,
	Over
}

public sealed class Licence
{
	public static Licence Instance { get; } = new();

	public string? Code => null;

	public string? PendingCode => null;

	public LicenceStatus Status => LicenceStatus.Activated;

	public int DaysLeft => int.MaxValue;

	public DateTimeOffset? TrialEnds => null;

	public LicenceProblem? Problem => null;

	public bool Working => false;

	public bool Allowed => true;

	public bool MusicAllowed => true;

	public bool WallpapersAllowed => true;

	public event Action? Changed;

	public event Action? TrialOver;

	public DateTimeOffset TrialEnd()
	{
		return DateTimeOffset.UtcNow.AddDays(3650);
	}

	public TimeSpan? NextChange() => null;

	public TimeSpan? CheckDueIn() => null;

	public TimeSpan? TrialAskDueIn() => null;

	public TimeSpan? RebindDueIn() => null;

	public void Refresh()
	{
	}

	public void DistrustGrants()
	{
	}

	public Task ActivateAsync(string typed) => Task.CompletedTask;

	public Task DeactivateAsync() => Task.CompletedTask;

	public Task CheckAgainIfDueAsync() => Task.CompletedTask;

	public Task AskTrialIfDueAsync() => Task.CompletedTask;

	public Task RebindIfDueAsync() => Task.CompletedTask;
}

public enum LicenceProblem
{
	WrongCode,
	TooManyDevices,
	Refunded,
	Offline,
	Server,
	MacCode
}
