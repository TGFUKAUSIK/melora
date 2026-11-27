using Melora.Updates;

namespace Melora.Ipc;

public sealed record UpdateState(string Phase, string Current, MeloraRelease? Release, long Received, long Total, string? Problem, long? LastCheckedMs, bool AutoCheck);
