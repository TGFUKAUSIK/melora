using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Melora.Platform;

namespace Melora.App.Glow;

internal sealed class GlowWindow : NativeWindow
{
	public const string ClassName = "Melora.BeatGlow";

	private const uint WS_EX_LAYERED = 524288u;

	private const uint WS_EX_TRANSPARENT = 32u;

	public GlowWindow()
	{
		Create("Melora.BeatGlow", 136839336u, 2147483648u, 0, 0, 1, 1, "Melora Beat Glow");
		SetLayeredWindowAttributes(base.Handle, 0u, byte.MaxValue, 2u);
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		return msg switch
		{
			33u => 3, 
			132u => -1, 
			_ => null, 
		};
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool SetLayeredWindowAttributes(nint h, uint key, byte alpha, uint flags)
	{
		return __PInvoke(h, key, alpha, flags) != 0;
		[DllImport("user32.dll", EntryPoint = "SetLayeredWindowAttributes", ExactSpelling = true)]
		static extern int __PInvoke(nint __h_native, uint __key_native, byte __alpha_native, uint __flags_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static bool Showing(nint h)
	{
		return __PInvoke(h) != 0;
		[DllImport("user32.dll", EntryPoint = "IsWindowVisible", ExactSpelling = true)]
		static extern int __PInvoke(nint __h_native);
	}
}
