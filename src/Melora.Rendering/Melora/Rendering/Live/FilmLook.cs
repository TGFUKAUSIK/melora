namespace Melora.Rendering.Live;

public readonly record struct FilmLook(float Glow = 1f, float Focus = 0.56f, float Softness = 1f, float Vignette = 0.55f, float Grain = 0.022f, float Exposure = 1.05f, float Saturation = 1.12f, float GlowFrom = 0f, float RenderScale = 1f)
{
	public FilmLook()
		: this(1f, 0.56f, 1f, 0.55f, 0.022f, 1.05f, 1.12f, 0f, 1f)
	{
	}
}
