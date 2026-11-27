namespace Melora.Settings;

public static class UiTrims
{
	public static UiTrim For(int openAfterClosing, int openNow)
	{
		if (openNow <= openAfterClosing)
		{
			if (openNow <= 0)
			{
				return UiTrim.Full;
			}
			return UiTrim.Heap;
		}
		return UiTrim.Skip;
	}
}
