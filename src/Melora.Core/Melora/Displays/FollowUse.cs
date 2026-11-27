namespace Melora.Displays;

public readonly record struct FollowUse(bool Open = false, bool Hovered = false, bool Dragging = false, bool Typing = false, bool Sheet = false)
{
	public bool InUse
	{
		get
		{
			if (!Open && !Hovered && !Dragging && !Typing)
			{
				return Sheet;
			}
			return true;
		}
	}
}
