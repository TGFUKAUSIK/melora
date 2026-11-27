namespace Melora.Island;

public static class OutsideClick
{
	public static bool Watch(bool open, bool pointerAway, bool untouchable)
	{
		if (open && pointerAway)
		{
			return !untouchable;
		}
		return false;
	}

	public static OutsidePress Judge(bool open, bool onIsland, bool dragging, bool typing, bool untouchable)
	{
		if (!open || onIsland || dragging || untouchable)
		{
			return OutsidePress.Ignore;
		}
		if (!typing)
		{
			return OutsidePress.Close;
		}
		return OutsidePress.EndTypingAndClose;
	}
}
