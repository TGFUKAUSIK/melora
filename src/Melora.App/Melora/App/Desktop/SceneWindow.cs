using System;
using Melora.Platform;

namespace Melora.App.Desktop;

internal sealed class SceneWindow : NativeWindow
{
	public const string ClassName = "Melora.DesktopScene";

	public Action? Lost;

	private bool closing;

	public bool Bottom { get; set; }

	public SceneWindow()
	{
		Create("Melora.DesktopScene", 136315008u, 2147483648u, 0, 0, 1, 1, "Melora Desktop");
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 33u:
			return 3;
		case 2u:
			if (!closing)
			{
				Lost?.Invoke();
				return null;
			}
			break;
		}
		return null;
	}

	public override void Dispose()
	{
		closing = true;
		base.Dispose();
	}
}
