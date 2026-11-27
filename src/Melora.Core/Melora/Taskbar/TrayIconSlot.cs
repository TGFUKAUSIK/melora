namespace Melora.Taskbar;

public sealed class TrayIconSlot
{
	public bool In { get; private set; }

	public (int Size, bool Light)? Drawn { get; private set; }

	public TrayStep Want(int size, bool light)
	{
		if (In)
		{
			(int, bool)? drawn = Drawn;
			bool flag = light;
			bool hasValue = drawn.HasValue;
			if (hasValue)
			{
				if (hasValue)
				{
					(int, bool) valueOrDefault = drawn.GetValueOrDefault();
					if (valueOrDefault.Item1 != size || valueOrDefault.Item2 != flag)
					{
						goto IL_0049;
					}
				}
				return TrayStep.Nothing;
			}
			goto IL_0049;
		}
		return TrayStep.Add;
		IL_0049:
		return TrayStep.Modify;
	}

	public void Put(int size, bool light)
	{
		In = true;
		Drawn = (size, light);
	}

	public void Lost()
	{
		In = false;
		Drawn = null;
	}
}
