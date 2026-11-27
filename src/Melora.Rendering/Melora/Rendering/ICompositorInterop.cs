using System.Runtime.InteropServices;

namespace Melora.Rendering;

[ComImport]
[Guid("25297D5C-3AD4-4C9C-B5CF-E36A38512330")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ICompositorInterop
{
	void CreateCompositionSurfaceForHandle(nint handle, out nint surface);

	void CreateCompositionSurfaceForSwapChain(nint swapChain, out nint surface);

	void CreateGraphicsDevice(nint renderingDevice, out nint device);
}
