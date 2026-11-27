namespace Melora.Desktop;

public static class DesktopLayerPlace
{
	public const long WS_POPUP = 2147483648L;

	public const long WS_CHILD = 1073741824L;

	public const long WS_CLIPSIBLINGS = 67108864L;

	public static (int X, int Y) InParent(int left, int top, int parentLeft, int parentTop)
	{
		return (X: left - parentLeft, Y: top - parentTop);
	}

	public static long ChildStyle(long style, bool clipSiblings)
	{
		return (style & -2147483649L & (clipSiblings ? (-1) : (-67108865))) | 0x40000000;
	}
}
