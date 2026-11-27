namespace Melora.Symbols;

public readonly record struct Glyph(int Code, bool Filled)
{
	public string Text => char.ConvertFromUtf32(Code);

	public string Family
	{
		get
		{
			if (!Filled)
			{
				return "FluentSystemIcons-Regular";
			}
			return "FluentSystemIcons-Filled";
		}
	}
}
