using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGen.Runtime;
using Vortice.DXGI;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.Mathematics;

namespace Melora.Rendering.Live;

public sealed class LiveFilm : IDisposable
{
	private struct FilmBlock
	{
		public Vector4 A;

		public Vector4 B;

		public Vector4 Size;
	}

	private readonly LiveGpu gpu;

	private readonly ID3D11VertexShader fullscreen;

	private readonly ID3D11PixelShader downsample;

	private readonly ID3D11PixelShader composite;

	private readonly ID3D11Buffer texel;

	private readonly ID3D11Buffer film;

	private int width;

	private int height;

	private int samples;

	private bool depthMade;

	private ID3D11Texture2D? msaa;

	private ID3D11Texture2D? depth;

	private ID3D11Texture2D? scene;

	private ID3D11RenderTargetView? msaaTarget;

	private ID3D11RenderTargetView? sceneTarget;

	private ID3D11DepthStencilView? depthView;

	private ID3D11ShaderResourceView? sceneView;

	private readonly ID3D11Texture2D?[] levels = new ID3D11Texture2D[5];

	private readonly ID3D11RenderTargetView?[] levelTargets = new ID3D11RenderTargetView[5];

	private readonly ID3D11ShaderResourceView?[] levelViews = new ID3D11ShaderResourceView[5];

	private const Format Hdr = Format.R16G16B16A16_Float;

	private readonly Dictionary<int, int> supported = new Dictionary<int, int>();

	public long Bytes => (long)width * (long)height * 8 * (1 + ((samples > 1) ? samples : 0)) + (depthMade ? ((long)width * (long)height * 4 * samples) : 0) + (long)width * (long)height * 8 / 3;

	public LiveFilm(LiveGpu gpu)
	{
		this.gpu = gpu;
		fullscreen = gpu.Vertex("film", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nTexture2D src : register(t0);\r\nSamplerState s : register(s0);\r\ncbuffer Texel : register(b0) { float4 texel; };\r\n\r\n// dual-filter halving: the middle and four diagonal neighbours a texel out\r\nfloat4 film_downsample(FilmOut i) : SV_Target {\r\n    float2 o = texel.xy;\r\n    float4 c = src.Sample(s, i.uv) * 4.0;\r\n    c += src.Sample(s, i.uv + float2(-o.x, -o.y));\r\n    c += src.Sample(s, i.uv + float2( o.x, -o.y));\r\n    c += src.Sample(s, i.uv + float2(-o.x,  o.y));\r\n    c += src.Sample(s, i.uv + float2( o.x,  o.y));\r\n    return c / 8.0;\r\n}\r\n\r\nTexture2D l1 : register(t1);\r\nTexture2D l2 : register(t2);\r\nTexture2D l3 : register(t3);\r\nTexture2D l4 : register(t4);\r\nTexture2D l5 : register(t5);\r\ncbuffer Film : register(b1) {\r\n    float4 fa;     // time, glow strength, focus band's centre (0 top … 1 bottom), how soft away from it\r\n    float4 fb;     // vignette, grain, exposure, saturation\r\n    float4 fsize;  // width, height, how far above white glow starts\r\n};\r\n\r\nfloat filmHash(float2 p) {\r\n    p = frac(p * float2(443.897, 441.423));\r\n    p += dot(p, p.yx + 19.19);\r\n    return frac((p.x + p.y) * p.x);\r\n}\r\n\r\nfloat3 aces(float3 x) {\r\n    const float a = 2.51, b = 0.03, c = 2.43, d = 0.59, e = 0.14;\r\n    return saturate((x * (a * x + b)) / (x * (c * x + d) + e));\r\n}\r\n\r\nfloat4 film_composite(FilmOut i) : SV_Target {\r\n    float2 uv = i.uv;\r\n    float3 sharp = src.Sample(s, uv).rgb;\r\n    float3 soft1 = l1.Sample(s, uv).rgb, soft2 = l2.Sample(s, uv).rgb;\r\n    // like a lens focused on the middle band: softer above and below it\r\n    float away = smoothstep(0.1, 0.55, abs(uv.y - fa.z)) * fa.w;\r\n    float3 colour = lerp(sharp, soft1, saturate(away * 2.0));\r\n    colour = lerp(colour, soft2, saturate(away * 2.0 - 1.0));\r\n    // glow: what's brighter than white spills light around it, wide and soft\r\n    // (a bright, pale scene lifts where glow starts, so only its brightest things glow: fsize.z)\r\n    float from = fsize.z;\r\n    float3 glow = max(l2.Sample(s, uv).rgb - 0.9 - from, 0.0) * 0.35\r\n                + max(l3.Sample(s, uv).rgb - 0.8 - from, 0.0) * 0.55\r\n                + max(l4.Sample(s, uv).rgb - 0.7 - from, 0.0) * 0.8\r\n                + max(l5.Sample(s, uv).rgb - 0.6 - from, 0.0) * 1.0;\r\n    colour += glow * fa.y;\r\n    colour = aces(colour * fb.z);\r\n    float luma = dot(colour, float3(0.2126, 0.7152, 0.0722));\r\n    colour = max(lerp(float3(luma, luma, luma), colour, fb.w), 0.0);\r\n    float2 q = uv - 0.5;\r\n    colour *= 1.0 - fb.x * dot(q, q) * 1.8;\r\n    colour += (filmHash(uv * fsize.xy + fa.x * 61.0) - 0.5) * fb.y;\r\n    return float4(colour, 1.0);\r\n}\r\n\r\n// a scene that couldn't be made (or isn't ported yet): a plain dark backdrop, faintly lit in the middle\r\nfloat4 film_backdrop(FilmOut i) : SV_Target {\r\n    float2 q = i.uv - float2(0.5, 0.45);\r\n    float glow = exp(-dot(q, q) * 5.0) * 0.05;\r\n    return float4(float3(0.5, 0.6, 0.8) * glow + 0.006, 1.0);\r\n}", "film_fullscreen");
		downsample = gpu.Pixel("film", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nTexture2D src : register(t0);\r\nSamplerState s : register(s0);\r\ncbuffer Texel : register(b0) { float4 texel; };\r\n\r\n// dual-filter halving: the middle and four diagonal neighbours a texel out\r\nfloat4 film_downsample(FilmOut i) : SV_Target {\r\n    float2 o = texel.xy;\r\n    float4 c = src.Sample(s, i.uv) * 4.0;\r\n    c += src.Sample(s, i.uv + float2(-o.x, -o.y));\r\n    c += src.Sample(s, i.uv + float2( o.x, -o.y));\r\n    c += src.Sample(s, i.uv + float2(-o.x,  o.y));\r\n    c += src.Sample(s, i.uv + float2( o.x,  o.y));\r\n    return c / 8.0;\r\n}\r\n\r\nTexture2D l1 : register(t1);\r\nTexture2D l2 : register(t2);\r\nTexture2D l3 : register(t3);\r\nTexture2D l4 : register(t4);\r\nTexture2D l5 : register(t5);\r\ncbuffer Film : register(b1) {\r\n    float4 fa;     // time, glow strength, focus band's centre (0 top … 1 bottom), how soft away from it\r\n    float4 fb;     // vignette, grain, exposure, saturation\r\n    float4 fsize;  // width, height, how far above white glow starts\r\n};\r\n\r\nfloat filmHash(float2 p) {\r\n    p = frac(p * float2(443.897, 441.423));\r\n    p += dot(p, p.yx + 19.19);\r\n    return frac((p.x + p.y) * p.x);\r\n}\r\n\r\nfloat3 aces(float3 x) {\r\n    const float a = 2.51, b = 0.03, c = 2.43, d = 0.59, e = 0.14;\r\n    return saturate((x * (a * x + b)) / (x * (c * x + d) + e));\r\n}\r\n\r\nfloat4 film_composite(FilmOut i) : SV_Target {\r\n    float2 uv = i.uv;\r\n    float3 sharp = src.Sample(s, uv).rgb;\r\n    float3 soft1 = l1.Sample(s, uv).rgb, soft2 = l2.Sample(s, uv).rgb;\r\n    // like a lens focused on the middle band: softer above and below it\r\n    float away = smoothstep(0.1, 0.55, abs(uv.y - fa.z)) * fa.w;\r\n    float3 colour = lerp(sharp, soft1, saturate(away * 2.0));\r\n    colour = lerp(colour, soft2, saturate(away * 2.0 - 1.0));\r\n    // glow: what's brighter than white spills light around it, wide and soft\r\n    // (a bright, pale scene lifts where glow starts, so only its brightest things glow: fsize.z)\r\n    float from = fsize.z;\r\n    float3 glow = max(l2.Sample(s, uv).rgb - 0.9 - from, 0.0) * 0.35\r\n                + max(l3.Sample(s, uv).rgb - 0.8 - from, 0.0) * 0.55\r\n                + max(l4.Sample(s, uv).rgb - 0.7 - from, 0.0) * 0.8\r\n                + max(l5.Sample(s, uv).rgb - 0.6 - from, 0.0) * 1.0;\r\n    colour += glow * fa.y;\r\n    colour = aces(colour * fb.z);\r\n    float luma = dot(colour, float3(0.2126, 0.7152, 0.0722));\r\n    colour = max(lerp(float3(luma, luma, luma), colour, fb.w), 0.0);\r\n    float2 q = uv - 0.5;\r\n    colour *= 1.0 - fb.x * dot(q, q) * 1.8;\r\n    colour += (filmHash(uv * fsize.xy + fa.x * 61.0) - 0.5) * fb.y;\r\n    return float4(colour, 1.0);\r\n}\r\n\r\n// a scene that couldn't be made (or isn't ported yet): a plain dark backdrop, faintly lit in the middle\r\nfloat4 film_backdrop(FilmOut i) : SV_Target {\r\n    float2 q = i.uv - float2(0.5, 0.45);\r\n    float glow = exp(-dot(q, q) * 5.0) * 0.05;\r\n    return float4(float3(0.5, 0.6, 0.8) * glow + 0.006, 1.0);\r\n}", "film_downsample");
		composite = gpu.Pixel("film", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nTexture2D src : register(t0);\r\nSamplerState s : register(s0);\r\ncbuffer Texel : register(b0) { float4 texel; };\r\n\r\n// dual-filter halving: the middle and four diagonal neighbours a texel out\r\nfloat4 film_downsample(FilmOut i) : SV_Target {\r\n    float2 o = texel.xy;\r\n    float4 c = src.Sample(s, i.uv) * 4.0;\r\n    c += src.Sample(s, i.uv + float2(-o.x, -o.y));\r\n    c += src.Sample(s, i.uv + float2( o.x, -o.y));\r\n    c += src.Sample(s, i.uv + float2(-o.x,  o.y));\r\n    c += src.Sample(s, i.uv + float2( o.x,  o.y));\r\n    return c / 8.0;\r\n}\r\n\r\nTexture2D l1 : register(t1);\r\nTexture2D l2 : register(t2);\r\nTexture2D l3 : register(t3);\r\nTexture2D l4 : register(t4);\r\nTexture2D l5 : register(t5);\r\ncbuffer Film : register(b1) {\r\n    float4 fa;     // time, glow strength, focus band's centre (0 top … 1 bottom), how soft away from it\r\n    float4 fb;     // vignette, grain, exposure, saturation\r\n    float4 fsize;  // width, height, how far above white glow starts\r\n};\r\n\r\nfloat filmHash(float2 p) {\r\n    p = frac(p * float2(443.897, 441.423));\r\n    p += dot(p, p.yx + 19.19);\r\n    return frac((p.x + p.y) * p.x);\r\n}\r\n\r\nfloat3 aces(float3 x) {\r\n    const float a = 2.51, b = 0.03, c = 2.43, d = 0.59, e = 0.14;\r\n    return saturate((x * (a * x + b)) / (x * (c * x + d) + e));\r\n}\r\n\r\nfloat4 film_composite(FilmOut i) : SV_Target {\r\n    float2 uv = i.uv;\r\n    float3 sharp = src.Sample(s, uv).rgb;\r\n    float3 soft1 = l1.Sample(s, uv).rgb, soft2 = l2.Sample(s, uv).rgb;\r\n    // like a lens focused on the middle band: softer above and below it\r\n    float away = smoothstep(0.1, 0.55, abs(uv.y - fa.z)) * fa.w;\r\n    float3 colour = lerp(sharp, soft1, saturate(away * 2.0));\r\n    colour = lerp(colour, soft2, saturate(away * 2.0 - 1.0));\r\n    // glow: what's brighter than white spills light around it, wide and soft\r\n    // (a bright, pale scene lifts where glow starts, so only its brightest things glow: fsize.z)\r\n    float from = fsize.z;\r\n    float3 glow = max(l2.Sample(s, uv).rgb - 0.9 - from, 0.0) * 0.35\r\n                + max(l3.Sample(s, uv).rgb - 0.8 - from, 0.0) * 0.55\r\n                + max(l4.Sample(s, uv).rgb - 0.7 - from, 0.0) * 0.8\r\n                + max(l5.Sample(s, uv).rgb - 0.6 - from, 0.0) * 1.0;\r\n    colour += glow * fa.y;\r\n    colour = aces(colour * fb.z);\r\n    float luma = dot(colour, float3(0.2126, 0.7152, 0.0722));\r\n    colour = max(lerp(float3(luma, luma, luma), colour, fb.w), 0.0);\r\n    float2 q = uv - 0.5;\r\n    colour *= 1.0 - fb.x * dot(q, q) * 1.8;\r\n    colour += (filmHash(uv * fsize.xy + fa.x * 61.0) - 0.5) * fb.y;\r\n    return float4(colour, 1.0);\r\n}\r\n\r\n// a scene that couldn't be made (or isn't ported yet): a plain dark backdrop, faintly lit in the middle\r\nfloat4 film_backdrop(FilmOut i) : SV_Target {\r\n    float2 q = i.uv - float2(0.5, 0.45);\r\n    float glow = exp(-dot(q, q) * 5.0) * 0.05;\r\n    return float4(float3(0.5, 0.6, 0.8) * glow + 0.006, 1.0);\r\n}", "film_composite");
		texel = gpu.Constants<Vector4>();
		film = gpu.Constants<FilmBlock>();
	}

	public int Supported(int wanted)
	{
		wanted = Math.Clamp(wanted, 1, 8);
		if (supported.TryGetValue(wanted, out var value))
		{
			return value;
		}
		int num = 1;
		for (int num2 = wanted; num2 > 1; num2 /= 2)
		{
			try
			{
				if (gpu.Device.CheckMultisampleQualityLevels(Format.R16G16B16A16_Float, (uint)num2) != 0)
				{
					num = num2;
					break;
				}
			}
			catch (SharpGenException)
			{
			}
		}
		supported[wanted] = num;
		return num;
	}

	public void Trim()
	{
		Release();
	}

	private void Prepare(int w, int h, int s, bool wantDepth)
	{
		if (w != width || h != height || s != samples || !(sceneTarget != null) || (wantDepth && !depthMade))
		{
			Release();
			ID3D11Device device = gpu.Device;
			if (s > 1)
			{
				msaa = device.CreateTexture2D(new Texture2DDescription(Format.R16G16B16A16_Float, (uint)w, (uint)h, 1u, 1u, BindFlags.RenderTarget, ResourceUsage.Default, CpuAccessFlags.None, (uint)s));
				msaaTarget = device.CreateRenderTargetView(msaa);
			}
			if (wantDepth)
			{
				depth = device.CreateTexture2D(new Texture2DDescription(Format.D32_Float, (uint)w, (uint)h, 1u, 1u, BindFlags.DepthStencil, ResourceUsage.Default, CpuAccessFlags.None, (uint)s));
				depthView = device.CreateDepthStencilView(depth);
				depthMade = true;
			}
			scene = device.CreateTexture2D(new Texture2DDescription(Format.R16G16B16A16_Float, (uint)w, (uint)h, 1u, 1u, BindFlags.ShaderResource | BindFlags.RenderTarget));
			sceneTarget = device.CreateRenderTargetView(scene);
			sceneView = device.CreateShaderResourceView(scene);
			for (int i = 0; i < 5; i++)
			{
				int num = Math.Max(1, w >> i + 1);
				int num2 = Math.Max(1, h >> i + 1);
				levels[i] = device.CreateTexture2D(new Texture2DDescription(Format.R16G16B16A16_Float, (uint)num, (uint)num2, 1u, 1u, BindFlags.ShaderResource | BindFlags.RenderTarget));
				levelTargets[i] = device.CreateRenderTargetView(levels[i]);
				levelViews[i] = device.CreateShaderResourceView(levels[i]);
			}
			width = w;
			height = h;
			samples = s;
		}
	}

	public void Frame(LiveScene field, ID3D11RenderTargetView target, int targetWidth, int targetHeight, int drawWidth, int drawHeight, int wantedSamples)
	{
		FilmLook look = field.Look;
		int num = ((!field.UsesMultisampling) ? 1 : Supported(wantedSamples));
		Prepare(Math.Max(16, drawWidth), Math.Max(16, drawHeight), num, field.UsesDepth);
		ID3D11DeviceContext context = gpu.Context;
		context.ClearState();
		Common(context);
		ID3D11RenderTargetView iD3D11RenderTargetView = ((num > 1) ? msaaTarget : sceneTarget);
		ID3D11DepthStencilView iD3D11DepthStencilView = (field.UsesDepth ? depthView : null);
		context.OMSetRenderTargets(iD3D11RenderTargetView, iD3D11DepthStencilView);
		context.RSSetViewport(new Viewport(0f, 0f, width, height));
		Vector3 clear = field.Clear;
		context.ClearRenderTargetView(iD3D11RenderTargetView, new Color4(clear.X, clear.Y, clear.Z));
		if (iD3D11DepthStencilView != null)
		{
			context.ClearDepthStencilView(iD3D11DepthStencilView, DepthStencilClearFlags.Depth, 1f, 0);
		}
		field.Draw(new LiveDraw(gpu, context, (float)targetWidth / (float)Math.Max(targetHeight, 1), width, height, num, iD3D11RenderTargetView, iD3D11DepthStencilView));
		context.ClearState();
		if (num > 1)
		{
			context.ResolveSubresource(scene, 0u, msaa, 0u, Format.R16G16B16A16_Float);
		}
		Common(context);
		context.VSSetShader(fullscreen);
		context.PSSetShader(downsample);
		context.PSSetSampler(0u, gpu.Linear);
		ID3D11ShaderResourceView shaderResourceView = sceneView;
		int num2 = width;
		int num3 = height;
		for (int i = 0; i < 5; i++)
		{
			int num4 = Math.Max(1, width >> i + 1);
			int num5 = Math.Max(1, height >> i + 1);
			gpu.Set<Vector4>(texel, new Vector4(1f / (float)num2, 1f / (float)num3, 0f, 0f));
			context.PSSetConstantBuffer(0u, texel);
			context.OMSetRenderTargets(levelTargets[i]);
			context.RSSetViewport(new Viewport(0f, 0f, num4, num5));
			context.PSSetShaderResource(0u, shaderResourceView);
			context.Draw(3u, 0u);
			context.PSSetShaderResource(0u, null);
			shaderResourceView = levelViews[i];
			num2 = num4;
			num3 = num5;
		}
		context.OMSetRenderTargets(target);
		context.RSSetViewport(new Viewport(0f, 0f, targetWidth, targetHeight));
		context.PSSetShader(composite);
		float x = field.Time % 16f;
		gpu.Set<FilmBlock>(film, new FilmBlock
		{
			A = new Vector4(x, look.Glow, look.Focus, look.Softness),
			B = new Vector4(look.Vignette, look.Grain, look.Exposure, look.Saturation),
			Size = new Vector4(targetWidth, targetHeight, look.GlowFrom, 0f)
		});
		context.PSSetConstantBuffer(1u, film);
		context.PSSetShaderResource(0u, sceneView);
		for (int j = 0; j < 5; j++)
		{
			context.PSSetShaderResource((uint)(j + 1), levelViews[j]);
		}
		context.Draw(3u, 0u);
		for (uint num6 = 0u; num6 < 6; num6++)
		{
			context.PSSetShaderResource(num6, null);
		}
		context.OMSetRenderTargets((ID3D11RenderTargetView)null, (ID3D11DepthStencilView?)null);
	}

	private void Common(ID3D11DeviceContext c)
	{
		c.RSSetState(gpu.CullNone);
		c.OMSetBlendState(gpu.Opaque);
		c.OMSetDepthStencilState(gpu.DepthOff);
		c.IASetInputLayout(null);
		c.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
	}

	private void Release()
	{
		IDisposable[] array = new IDisposable[7] { msaaTarget, msaa, depthView, depth, sceneView, sceneTarget, scene };
		for (int i = 0; i < array.Length; i++)
		{
			array[i]?.Dispose();
		}
		msaaTarget = null;
		msaa = null;
		depthView = null;
		depth = null;
		sceneView = null;
		sceneTarget = null;
		scene = null;
		depthMade = false;
		for (int j = 0; j < 5; j++)
		{
			levelViews[j]?.Dispose();
			levelTargets[j]?.Dispose();
			levels[j]?.Dispose();
			levelViews[j] = null;
			levelTargets[j] = null;
			levels[j] = null;
		}
		width = (height = (samples = 0));
	}

	public void Dispose()
	{
		Release();
		texel.Dispose();
		film.Dispose();
	}
}
