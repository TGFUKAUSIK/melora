namespace Melora.Displays;

public sealed record DisplayInfo(string Id, string Name, int Left, int Top, int Width, int Height, double Scale, bool Main, bool BuiltIn = false, string Key = "");
