using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using Melora.Diagnostics;
using SharpGen.Runtime;
using Vortice.DXGI;
using Vortice.Direct3D;
using Vortice.Direct3D11;

namespace Melora.Rendering.Live;

public sealed class LiveGpu : IDisposable
{
	private readonly ID3D11Buffer cubeBuffer;

	private readonly ID3D11Texture2D white;

	private readonly ID3D11Texture2D flat;

	private static readonly ConcurrentDictionary<(string Unit, string Entry, string Target, int Hash), byte[]> compiled = new ConcurrentDictionary<(string, string, string, int), byte[]>();

	private readonly Dictionary<(string, string, string), ID3D11DeviceChild> shaders = new Dictionary<(string, string, string), ID3D11DeviceChild>();

	private readonly Dictionary<string, LiveTexture?> pictures = new Dictionary<string, LiveTexture>();

	private readonly Dictionary<string, LiveModel?> models = new Dictionary<string, LiveModel>();

	public ID3D11Device Device { get; }

	public ID3D11DeviceContext Context { get; }

	public bool Software { get; }

	public string AdapterName { get; } = "";

	public ID3D11RasterizerState CullNone { get; }

	public ID3D11RasterizerState CullBack { get; }

	public ID3D11BlendState Opaque { get; }

	public ID3D11BlendState Additive { get; }

	public ID3D11DepthStencilState DepthOff { get; }

	public ID3D11DepthStencilState DepthLess { get; }

	public ID3D11DepthStencilState DepthReadOnly { get; }

	public ID3D11SamplerState Linear { get; }

	public ID3D11SamplerState Mip { get; }

	public ID3D11SamplerState Wrap { get; }

	public ID3D11ShaderResourceView White { get; }

	public ID3D11ShaderResourceView FlatNormal { get; }

	public ID3D11ShaderResourceView Cube { get; }

	public static string ModelsFolder
	{
		get
		{
			string environmentVariable = Environment.GetEnvironmentVariable("MELORA_RESOURCES");
			if (environmentVariable == null || environmentVariable.Length <= 0)
			{
				return Path.Combine(AppContext.BaseDirectory, "Assets", "Live", "Models");
			}
			return environmentVariable;
		}
	}

	public bool Removed
	{
		get
		{
			try
			{
				return Device.DeviceRemovedReason.Failure;
			}
			catch (SharpGenException)
			{
				return true;
			}
		}
	}

	public LiveGpu()
	{
		D3D11.D3D11CreateDevice(IntPtr.Zero, DriverType.Hardware, DeviceCreationFlags.BgraSupport, new FeatureLevel[2]
		{
			FeatureLevel.Level_11_1,
			FeatureLevel.Level_11_0
		}, out ID3D11Device device, out ID3D11DeviceContext immediateContext).CheckError();
		Device = device;
		Context = immediateContext;
		using (IDXGIDevice iDXGIDevice = Device.QueryInterface<IDXGIDevice>())
		{
			using IDXGIAdapter iDXGIAdapter = iDXGIDevice.GetAdapter();
			using IDXGIAdapter1 iDXGIAdapter2 = iDXGIAdapter.QueryInterfaceOrNull<IDXGIAdapter1>();
			if (iDXGIAdapter2 != null)
			{
				AdapterDescription1 description = iDXGIAdapter2.Description1;
				Software = (description.Flags & AdapterFlags.Software) != AdapterFlags.None || (description.VendorId == 5140 && description.DeviceId == 140);
				AdapterName = description.Description;
			}
		}
		CullNone = Device.CreateRasterizerState(RasterizerDescription.CullNone);
		CullBack = Device.CreateRasterizerState(new RasterizerDescription(CullMode.Back, FillMode.Solid)
		{
			FrontCounterClockwise = true,
			DepthClipEnable = true,
			MultisampleEnable = true
		});
		Opaque = Device.CreateBlendState(BlendDescription.Opaque);
		BlendDescription blendStateDesc = default(BlendDescription);
		blendStateDesc.RenderTarget[0] = new RenderTargetBlendDescription
		{
			BlendEnable = true,
			SourceBlend = Blend.One,
			DestinationBlend = Blend.One,
			BlendOperation = BlendOperation.Add,
			SourceBlendAlpha = Blend.Zero,
			DestinationBlendAlpha = Blend.One,
			BlendOperationAlpha = BlendOperation.Add,
			RenderTargetWriteMask = ColorWriteEnable.All
		};
		Additive = Device.CreateBlendState(blendStateDesc);
		DepthOff = Device.CreateDepthStencilState(DepthStencilDescription.None);
		DepthLess = Device.CreateDepthStencilState(new DepthStencilDescription(depthEnable: true, DepthWriteMask.All, ComparisonFunction.Less));
		DepthReadOnly = Device.CreateDepthStencilState(new DepthStencilDescription(depthEnable: true, DepthWriteMask.Zero, ComparisonFunction.Less));
		Linear = Device.CreateSamplerState(new SamplerDescription(Filter.MinMagLinearMipPoint, TextureAddressMode.Clamp, 0f, 1u, ComparisonFunction.Never, 0f, 0f));
		Mip = Device.CreateSamplerState(new SamplerDescription(Filter.MinMagMipLinear, TextureAddressMode.Clamp, 0f, 1u, ComparisonFunction.Never, 0f));
		Wrap = Device.CreateSamplerState(new SamplerDescription(Filter.MinMagMipLinear, TextureAddressMode.Wrap, 0f, 1u, ComparisonFunction.Never, 0f));
		white = Pixel(new byte[4] { 255, 255, 255, 255 });
		flat = Pixel(new byte[4] { 128, 128, 255, 255 });
		White = Device.CreateShaderResourceView(white);
		FlatNormal = Device.CreateShaderResourceView(flat);
		(cubeBuffer, Cube) = MakeCube();
	}

	private ID3D11Texture2D Pixel(byte[] rgba)
	{
		return Device.CreateTexture2D(rgba, Format.R8G8B8A8_UNorm, 1u, 1u);
	}

	private (ID3D11Buffer, ID3D11ShaderResourceView) MakeCube()
	{
		List<Vector4> list = new List<Vector4>();
		(Vector3, Vector3, Vector3)[] array = new(Vector3, Vector3, Vector3)[6]
		{
			(new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(0f, 1f, 0f)),
			(new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(0f, 1f, 0f)),
			(new Vector3(0f, 1f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f)),
			(new Vector3(0f, -1f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f)),
			(new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f)),
			(new Vector3(0f, 0f, -1f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f))
		};
		for (int i = 0; i < array.Length; i++)
		{
			(Vector3, Vector3, Vector3) tuple = array[i];
			Vector3 item = tuple.Item1;
			Vector3 item2 = tuple.Item2;
			Vector3 item3 = tuple.Item3;
			Vector3 vector = item * 0.5f + new Vector3(0f, 0.5f, 0f);
			Vector3[] array2 = new Vector3[4]
			{
				vector - item2 * 0.5f - item3 * 0.5f,
				vector + item2 * 0.5f - item3 * 0.5f,
				vector + item2 * 0.5f + item3 * 0.5f,
				vector - item2 * 0.5f + item3 * 0.5f
			};
			int[] array3 = new int[6] { 0, 1, 2, 0, 2, 3 };
			foreach (int num in array3)
			{
				list.Add(new Vector4(array2[num], 1f));
				list.Add(new Vector4(item, 0f));
			}
		}
		return StructuredBuffer(list.ToArray(), 32);
	}

	public (ID3D11Buffer Buffer, ID3D11ShaderResourceView View) StructuredBuffer<T>(T[] data, int stride) where T : unmanaged
	{
		int num = data.Length * Marshal.SizeOf<T>();
		ID3D11Buffer iD3D11Buffer = Device.CreateBuffer((ReadOnlySpan<T>)data, new BufferDescription((uint)num, BindFlags.ShaderResource, ResourceUsage.Immutable, CpuAccessFlags.None, ResourceOptionFlags.BufferStructured, (uint)stride));
		ID3D11ShaderResourceView item = Device.CreateShaderResourceView(iD3D11Buffer, new ShaderResourceViewDescription(iD3D11Buffer, Format.Unknown, 0u, (uint)(num / stride)));
		return (Buffer: iD3D11Buffer, View: item);
	}

	public ID3D11Buffer Constants<T>() where T : unmanaged
	{
		return Device.CreateBuffer(new BufferDescription((uint)((Marshal.SizeOf<T>() + 15) / 16 * 16), BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
	}

	public unsafe void Set<T>(ID3D11Buffer buffer, in T value) where T : unmanaged
	{
		*(T*)Context.Map(buffer, MapMode.WriteDiscard).DataPointer = value;
		Context.Unmap(buffer);
	}

	public ID3D11VertexShader Vertex(string unit, string source, string entry)
	{
		return (ID3D11VertexShader)Shader(unit, source, entry, "vs_5_0", (byte[] b) => Device.CreateVertexShader(b));
	}

	public ID3D11PixelShader Pixel(string unit, string source, string entry)
	{
		return (ID3D11PixelShader)Shader(unit, source, entry, "ps_5_0", (byte[] b) => Device.CreatePixelShader(b));
	}

	public ID3D11GeometryShader Geometry(string unit, string source, string entry)
	{
		return (ID3D11GeometryShader)Shader(unit, source, entry, "gs_5_0", (byte[] b) => Device.CreateGeometryShader(b));
	}

	private ID3D11DeviceChild Shader(string unit, string source, string entry, string target, Func<byte[], ID3D11DeviceChild> make)
	{
		lock (shaders)
		{
			if (shaders.TryGetValue((unit, entry, target), out ID3D11DeviceChild value))
			{
				return value;
			}
			byte[] orAdd = compiled.GetOrAdd((unit, entry, target, source.GetHashCode(StringComparison.Ordinal)), ((string Unit, string Entry, string Target, int Hash) _) => Compile(unit, source, entry, target));
			ID3D11DeviceChild iD3D11DeviceChild = make(orAdd);
			shaders[(unit, entry, target)] = iD3D11DeviceChild;
			return iD3D11DeviceChild;
		}
	}

	[DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
	private static extern int D3DCompile(byte[] source, nuint length, string? name, nint defines, nint include, string entry, string target, uint flags1, uint flags2, out nint code, out nint errors);

	public static byte[] Compile(string unit, string source, string entry, string target)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(source);
		nint code;
		nint errors;
		int num = D3DCompile(bytes, (nuint)bytes.Length, unit + ".hlsl", 0, 0, entry, target, 32768u, 0u, out code, out errors);
		try
		{
			if (num < 0)
			{
				string value = ((errors != 0) ? (Marshal.PtrToStringAnsi(BlobPointer(errors), (int)BlobSize(errors)) ?? "") : $"0x{num:X8}");
				throw new InvalidOperationException($"live shader {unit}/{entry} didn't compile: {value}");
			}
			byte[] array = new byte[BlobSize(code)];
			Marshal.Copy(BlobPointer(code), array, 0, array.Length);
			return array;
		}
		finally
		{
			if (code != 0)
			{
				Marshal.Release(code);
			}
			if (errors != 0)
			{
				Marshal.Release(errors);
			}
		}
	}

	private unsafe static nint BlobPointer(nint blob)
	{
		return ((delegate* unmanaged[Stdcall]<nint, nint>)(*(IntPtr*)((nint)(*(IntPtr*)blob) + (nint)3 * (nint)sizeof(nint))))(blob);
	}

	private unsafe static nuint BlobSize(nint blob)
	{
		return ((delegate* unmanaged[Stdcall]<nint, nuint>)(*(IntPtr*)((nint)(*(IntPtr*)blob) + (nint)4 * (nint)sizeof(nint))))(blob);
	}

	public LiveTexture? Picture(string file)
	{
		lock (pictures)
		{
			if (pictures.TryGetValue(file, out LiveTexture value))
			{
				return value;
			}
			LiveTexture liveTexture = null;
			try
			{
				liveTexture = LiveTexture.FromFile(this, Path.Combine(ModelsFolder, file));
			}
			catch (Exception ex)
			{
				Log.Warn("live wallpaper: " + file + ": " + ex.Message);
			}
			pictures[file] = liveTexture;
			return liveTexture;
		}
	}

	public LiveModel? Model(string file)
	{
		lock (models)
		{
			if (models.TryGetValue(file, out LiveModel value))
			{
				return value;
			}
			LiveModel liveModel = null;
			try
			{
				liveModel = LiveModel.Load(this, Path.Combine(ModelsFolder, file));
			}
			catch (Exception ex)
			{
				Log.Warn("live wallpaper: " + file + ": " + ex.Message);
			}
			models[file] = liveModel;
			return liveModel;
		}
	}

	public void Dispose()
	{
		lock (models)
		{
			foreach (LiveModel value in models.Values)
			{
				value?.Dispose();
			}
			models.Clear();
		}
		lock (pictures)
		{
			foreach (LiveTexture value2 in pictures.Values)
			{
				value2?.Dispose();
			}
			pictures.Clear();
		}
		lock (shaders)
		{
			foreach (ID3D11DeviceChild value3 in shaders.Values)
			{
				value3.Dispose();
			}
			shaders.Clear();
		}
		Cube.Dispose();
		cubeBuffer.Dispose();
		White.Dispose();
		FlatNormal.Dispose();
		white.Dispose();
		flat.Dispose();
		IDisposable[] array = new IDisposable[10] { Wrap, Mip, Linear, DepthReadOnly, DepthLess, DepthOff, Additive, Opaque, CullBack, CullNone };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Dispose();
		}
		Context.ClearState();
		Context.Flush();
		Context.Dispose();
		Device.Dispose();
	}
}
