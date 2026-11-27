namespace Melora.Ipc;

public sealed record LicenceState(string Status, int DaysLeft, string? Code, string? Problem, bool Working = false, long? TrialEndsMs = null);
