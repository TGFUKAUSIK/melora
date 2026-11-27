using System;
using System.Runtime.InteropServices;

namespace Melora.Rendering;

[ComImport]
[Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IGraphicsCaptureItemInterop
{
	nint CreateForWindow(nint window, in Guid iid);

	nint CreateForMonitor(nint monitor, in Guid iid);
}
