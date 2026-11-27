using System;
using System.IO;
using Vortice.DXGI;
using Vortice.Direct3D11;
using Vortice.Mathematics;
using Vortice.WIC;

namespace Melora.Rendering.Live;

public sealed class LiveTexture : IDisposable
{
	public ID3D11Texture2D Texture { get; }

	public ID3D11ShaderResourceView View { get; }

	public int Width { get; }

	public int Height { get; }

	private LiveTexture(ID3D11Texture2D texture, ID3D11ShaderResourceView view, int width, int height)
	{
		Texture = texture;
		View = view;
		Width = width;
		Height = height;
	}

	public static LiveTexture FromFile(LiveGpu gpu, string path)
	{
		return FromBytes(gpu, File.ReadAllBytes(path));
	}

	public static LiveTexture FromBytes(LiveGpu gpu, byte[] bytes)
	{
		using IWICImagingFactory iWICImagingFactory = new IWICImagingFactory();
		using MemoryStream stream = new MemoryStream(bytes, writable: false);
		using IWICBitmapDecoder iWICBitmapDecoder = iWICImagingFactory.CreateDecoderFromStream((Stream)stream, DecodeOptions.CacheOnLoad);
		using IWICBitmapFrameDecode iSource = iWICBitmapDecoder.GetFrame(0u);
		using IWICFormatConverter iWICFormatConverter = iWICImagingFactory.CreateFormatConverter();
		iWICFormatConverter.Initialize(iSource, PixelFormat.Format32bppRGBA, BitmapDitherType.None, null, 0.0, BitmapPaletteType.Custom);
		SizeI size = iWICFormatConverter.Size;
		int width = size.Width;
		int height = size.Height;
		byte[] data = new byte[width * height * 4];
		iWICFormatConverter.CopyPixels((uint)(width * 4), data);
		ID3D11Texture2D iD3D11Texture2D = gpu.Device.CreateTexture2D(new Texture2DDescription(Format.R8G8B8A8_UNorm, (uint)width, (uint)height, 1u, 0u, BindFlags.ShaderResource | BindFlags.RenderTarget, ResourceUsage.Default, CpuAccessFlags.None, 1u, 0u, ResourceOptionFlags.GenerateMips));
		gpu.Context.UpdateSubresource(data, iD3D11Texture2D, 0u, (uint)(width * 4));
		ID3D11ShaderResourceView iD3D11ShaderResourceView = gpu.Device.CreateShaderResourceView(iD3D11Texture2D);
		gpu.Context.GenerateMips(iD3D11ShaderResourceView);
		return new LiveTexture(iD3D11Texture2D, iD3D11ShaderResourceView, width, height);
	}

	public void Dispose()
	{
		View.Dispose();
		Texture.Dispose();
	}
}
