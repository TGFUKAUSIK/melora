using Melora.Media;

namespace Melora.Ipc;

public sealed record TrackState(Track Track, double Position, long AtUnixMs, string ArtworkKey);
