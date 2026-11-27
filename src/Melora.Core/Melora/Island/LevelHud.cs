namespace Melora.Island;

public sealed record LevelHud(LevelKind Kind, double Level, bool Muted, string Symbol, bool OverOpen = false);
