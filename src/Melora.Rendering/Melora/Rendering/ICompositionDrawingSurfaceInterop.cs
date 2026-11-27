using System;
using System.Runtime.InteropServices;
using Melora.Platform;
using Windows.Graphics;

namespace Melora.Rendering;

[ComImport]
[Guid("FD04E6E3-FE0C-4C3C-AB19-A07601A576EE")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ICompositionDrawingSurfaceInterop
{
	void BeginDraw(nint updateRect, ref Guid iid, out nint updateObject, out Native.POINT offset);

	void EndDraw();

	void Resize(SizeInt32 size);

	void Scroll(nint scrollRect, nint clipRect, int offsetX, int offsetY);

	void ResumeDraw();

	void SuspendDraw();
}
