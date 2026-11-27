namespace Melora.Media;

public readonly record struct NameAgreement(int Title, int Artist, int Album)
{
	public bool Nominated
	{
		get
		{
			if (Title <= 0)
			{
				if (Album > 0)
				{
					return Artist > 0;
				}
				return false;
			}
			return true;
		}
	}

	public bool Strong
	{
		get
		{
			if (Artist > 0)
			{
				if (Title < 2)
				{
					return Album > 0;
				}
				return true;
			}
			return false;
		}
	}
}
