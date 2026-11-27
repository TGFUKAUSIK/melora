using System;

namespace Melora.Media;

public sealed record MediaSession(string Aumid, string App, PlayerKind Kind, int Priority, Track Track, DateTimeOffset LastPlayed);
