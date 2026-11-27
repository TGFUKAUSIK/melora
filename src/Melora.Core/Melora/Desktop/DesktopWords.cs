using System;

namespace Melora.Desktop;

public static class DesktopWords
{
	public static Func<object, IDesktopWords>? Factory { get; set; }
}
