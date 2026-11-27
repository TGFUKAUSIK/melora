namespace Melora.Rendering;

public readonly struct CapturedFrame
{
	private unsafe readonly byte* pixels;

	private readonly int pitch;

	public long Time { get; }

	public int Width { get; }

	public int Height { get; }

	public unsafe CapturedFrame(long time, int width, int height, byte* pixels, int pitch)
	{
		Time = time;
		Width = width;
		Height = height;
		this.pixels = pixels;
		this.pitch = pitch;
	}

	public unsafe byte* Row(int y)
	{
		return pixels + (nint)y * (nint)pitch;
	}
}
