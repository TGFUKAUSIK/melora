using System;
using System.Runtime.CompilerServices;

namespace Melora.Platform;

public sealed record MenuItem(string? Text, Action? Action = null, bool Checked = false)
{
	public static readonly MenuItem Separator = new MenuItem(null, null, Checked: false);

	[CompilerGenerated]
	private MenuItem(MenuItem original)
	{
		Text = original.Text;
		Action = original.Action;
		Checked = original.Checked;
	}
}
