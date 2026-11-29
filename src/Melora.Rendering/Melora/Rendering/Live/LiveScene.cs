using System;
using System.Numerics;
using Melora.Live;

namespace Melora.Rendering.Live;

public abstract class LiveScene : IDisposable
{
	protected LiveGpu Gpu { get; }

	public float Time { get; protected set; }

	public float Reaction { get; set; } = 1f;

	public float Speed { get; set; } = 1f;

	public abstract FilmLook Look { get; }

	public virtual Vector3 Clear => Vector3.Zero;

	public virtual bool UsesDepth => false;

	public virtual bool UsesMultisampling => true;

	protected LiveScene(LiveGpu gpu)
	{
		Gpu = gpu;
	}

	public virtual void SetPalette(LivePalette palette)
	{
	}

	public virtual void SetCover(Artwork? cover, bool sameSong = false)
	{
	}

	public abstract void Step(LiveLevels levels, float dt);

	public abstract void Draw(in LiveDraw d);

	public virtual void Dispose()
	{
		GC.SuppressFinalize(this);
	}

	protected static float Frames(float dt)
	{
		return MathF.Max(1f, dt * 60f);
	}
}
