using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.Mathematics;

namespace Melora.Rendering.Live;

public readonly record struct LiveDraw(LiveGpu Gpu, ID3D11DeviceContext Context, float Aspect, int Width, int Height, int Samples, ID3D11RenderTargetView Target, ID3D11DepthStencilView? Depth)
{
	public void Bind()
	{
		Context.OMSetRenderTargets(Target, Depth);
		Context.RSSetViewport(new Viewport(0f, 0f, Width, Height));
		Context.RSSetState(Gpu.CullNone);
		Context.OMSetBlendState(Gpu.Opaque);
		Context.OMSetDepthStencilState(Gpu.DepthOff);
		Context.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
	}
}
