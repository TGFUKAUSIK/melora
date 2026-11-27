using System.Runtime.InteropServices;
using Melora.Platform;
using WinRT;
using Windows.System;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.Rendering;

public static class CompositionHost
{
	private static nint queueController;

	public static void EnsureDispatcherQueue()
	{
		if (!(DispatcherQueue.GetForCurrentThread() != null))
		{
			Marshal.ThrowExceptionForHR(Native.CreateDispatcherQueueController(new Native.DispatcherQueueOptions
			{
				dwSize = Marshal.SizeOf<Native.DispatcherQueueOptions>(),
				threadType = 2,
				apartmentType = 2
			}, out queueController));
		}
	}

	public static DesktopWindowTarget Attach(Compositor compositor, nint hwnd, ContainerVisual root)
	{
		CastExtensions.As<ICompositorDesktopInterop>(compositor).CreateDesktopWindowTarget(hwnd, isTopmost: true, out var target);
		DesktopWindowTarget desktopWindowTarget = MarshalInspectable<DesktopWindowTarget>.FromAbi(target);
		Marshal.Release(target);
		desktopWindowTarget.Root = root;
		return desktopWindowTarget;
	}
}
