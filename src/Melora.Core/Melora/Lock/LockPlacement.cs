namespace Melora.Lock;

public sealed record LockPlacement(bool Bare, double CardCenterX, double CardTop, double CardWidth, double CardHeight, double CardScale, double CardGrowth, double CardOpacity, LockPoint VinylCenter, double VinylSize, double VinylOpacity, LockPoint CoverCenter, double CoverSize, double CoverRadius, bool CoverShadow, double CoverOpacity, double LyricsOpacity);
