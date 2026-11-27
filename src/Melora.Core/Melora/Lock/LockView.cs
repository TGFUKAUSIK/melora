using Melora.Desktop;

namespace Melora.Lock;

public readonly record struct LockView(LockMode Mode, DesktopStyle? Scene = null)
{
	public override string ToString()
	{
		DesktopStyle? scene = Scene;
		if (scene.HasValue)
		{
			DesktopStyle valueOrDefault = scene.GetValueOrDefault();
			return "desktop " + DesktopStyles.Raw(valueOrDefault);
		}
		return Mode.ToString();
	}
}
