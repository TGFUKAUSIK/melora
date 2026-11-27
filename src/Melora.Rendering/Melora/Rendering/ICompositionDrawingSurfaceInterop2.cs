using System;
using System.Runtime.InteropServices;
using Melora.Platform;
using Windows.Graphics;

namespace Melora.Rendering;

[ComImport]
[Guid("41E64AAE-98C0-4239-8E95-A330DD6AA18B")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ICompositionDrawingSurfaceInterop2
{
	void BeginDraw(nint updateRect, ref Guid iid, out nint updateObject, out Native.POINT offset);

	void EndDraw();

	void Resize(SizeInt32 size);

	void Scroll(nint scrollRect, nint clipRect, int offsetX, int offsetY);

	void ResumeDraw();

	void SuspendDraw();

	void CopySurface(nint destination, int x, int y, nint sourceRect);
}
