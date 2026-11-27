namespace Melora.Taskbar;

public readonly record struct AccentPolicy(int State, int Flags, uint GradientAbgr)
{
	public const int Disabled = 0;

	public const int Gradient = 1;

	public const int TransparentGradient = 2;

	public const int BlurBehind = 3;

	public const int AcrylicBlurBehind = 4;

	public const int UseGradientColor = 2;

	public static AccentPolicy? For(TaskbarAppearance look)
	{
		uint argb = look.Argb;
		return look.Mode switch
		{
			TaskbarMode.Opaque => new AccentPolicy(1, 2, Abgr(TaskbarColor.WithAlpha(argb, byte.MaxValue))), 
			TaskbarMode.Clear => new AccentPolicy(2, 2, Abgr(argb)), 
			TaskbarMode.Blur => new AccentPolicy(3, 2, Abgr(argb)), 
			TaskbarMode.Acrylic => new AccentPolicy(4, 2, Abgr((TaskbarColor.A(argb) == 0) ? TaskbarColor.WithAlpha(argb, 1) : argb)), 
			_ => null, 
		};
	}

	public static uint Abgr(uint argb)
	{
		return (argb & 0xFF00FF00u) | ((argb & 0xFF) << 16) | ((argb >> 16) & 0xFF);
	}
}
