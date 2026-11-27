namespace Melora.Live;

public readonly record struct LiveLevels(float Bass, float Mid, float Treble, int Beats, float BeatStrength)
{
	public static readonly LiveLevels Silent;
}
