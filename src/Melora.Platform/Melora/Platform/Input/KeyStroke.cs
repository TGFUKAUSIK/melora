namespace Melora.Platform.Input;

public readonly record struct KeyStroke(bool Down, int Vk, bool Shortcut);
