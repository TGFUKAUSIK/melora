namespace Melora.Keys;

public static class KeyKinds
{
	public static KeyKind Of(int vk)
	{
		switch (vk)
		{
		case 32:
			return KeyKind.Space;
		case 8:
		case 9:
		case 13:
		case 46:
			return KeyKind.Wide;
		default:
			return KeyKind.Letter;
		}
	}

	public static KeyKind? Named(string name)
	{
		return name switch
		{
			"letter" => KeyKind.Letter, 
			"space" => KeyKind.Space, 
			"wide" => KeyKind.Wide, 
			_ => null, 
		};
	}
}
