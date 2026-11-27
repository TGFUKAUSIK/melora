namespace Melora.Island;

public sealed class IslandPress
{
	private bool down;

	public void Pressed()
	{
		down = true;
	}

	public void Lost()
	{
		down = false;
	}

	public bool Released()
	{
		bool result = down;
		down = false;
		return result;
	}
}
