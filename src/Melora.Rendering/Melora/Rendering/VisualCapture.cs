using System;
using System.CodeDom.Compiler;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Platform;
using Vortice.DXGI;
using Vortice.Direct3D11;
using WinRT;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.Rendering;

public static class VisualCapture
{
	private sealed class Stage : NativeWindow
	{
		public Stage(int w, int h)
		{
			Create("Melora.RenderStage", 136315016u, 2147483648u, 0, 0, w, h);
		}

		protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
		{
			return null;
		}
	}

	public sealed class QueueContext(DispatcherQueue queue) : SynchronizationContext()
	{
		public override void Post(SendOrPostCallback d, object? state)
		{
			queue.TryEnqueue(delegate
			{
				long start = UiStalls.Begin();
				try
				{
					d(state);
				}
				catch (Exception ex)
				{
					Log.Error("ui: an async step failed (carried on): " + ex.StackTrace?.Split('\n').FirstOrDefault()?.Trim(), ex);
				}
				finally
				{
					UiStalls.End(start, UiStalls.StepName, state);
				}
			});
		}

		public override SynchronizationContext CreateCopy()
		{
			return this;
		}
	}

	private const int Border = 4;

	private static readonly (byte b, byte g, byte r) Sentinel = (b: 240, g: 8, r: 232);

	[SkipLocalsInit]
	private unsafe static int CreateDirect3D11DeviceFromDXGIDevice(nint dxgiDevice, out nint graphicsDevice)
	{
		graphicsDevice = 0;
		int result;
		fixed (nint* _graphicsDevice_native = &graphicsDevice)
		{
			result = __PInvoke(dxgiDevice, _graphicsDevice_native);
		}
		return result;
		[DllImport("d3d11.dll", EntryPoint = "CreateDirect3D11DeviceFromDXGIDevice", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __dxgiDevice_native, nint* __graphicsDevice_native);
	}

	public static async Task SavePngAsync(Graphics g, Visual visual, int width, int height, string path)
	{
		MonitorInfo monitorInfo = Monitors.Primary();
		if (width + 8 > monitorInfo.Bounds.Width || height + 8 > monitorInfo.Bounds.Height)
		{
			throw new ArgumentException($"a {width}×{height} picture doesn't fit on the primary monitor");
		}
		using Stage stage = new Stage(width + 8, height + 8);
		ContainerVisual containerVisual = g.Compositor.CreateContainerVisual();
		containerVisual.Size = new Vector2(width + 8, height + 8);
		SpriteVisual spriteVisual = g.Compositor.CreateSpriteVisual();
		spriteVisual.Size = containerVisual.Size;
		spriteVisual.Brush = g.Compositor.CreateColorBrush(Color.FromArgb(byte.MaxValue, Sentinel.r, Sentinel.g, Sentinel.b));
		containerVisual.Children.InsertAtTop(spriteVisual);
		ContainerVisual containerVisual2 = g.Compositor.CreateContainerVisual();
		containerVisual2.Size = new Vector2(width, height);
		containerVisual2.Offset = new Vector3(4f, 4f, 0f);
		containerVisual2.Clip = g.Compositor.CreateInsetClip();
		containerVisual2.Children.InsertAtTop(visual);
		containerVisual.Children.InsertAtTop(containerVisual2);
		DesktopWindowTarget target = CompositionHost.Attach(g.Compositor, stage.Handle, containerVisual);
		Native.ShowWindow(stage.Handle, 4);
		Native.SetWindowPos(stage.Handle, Native.HWND_TOPMOST, monitorInfo.Bounds.Left, monitorInfo.Bounds.Top, 0, 0, 17u);
		nint num = ActivationFactory.Get("Windows.Graphics.Capture.GraphicsCaptureItem").AsInterface<IGraphicsCaptureItemInterop>().CreateForMonitor(Native.MonitorFromPoint(default(Native.POINT), 1u), new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760"));
		GraphicsCaptureItem graphicsCaptureItem = MarshalInspectable<GraphicsCaptureItem>.FromAbi(num);
		Marshal.Release(num);
		using IDXGIDevice dxgi = g.D3D.QueryInterface<IDXGIDevice>();
		Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi.NativePointer, out var graphicsDevice));
		IDirect3DDevice device = MarshalInspectable<IDirect3DDevice>.FromAbi(graphicsDevice);
		Marshal.Release(graphicsDevice);
		using Direct3D11CaptureFramePool pool = Direct3D11CaptureFramePool.CreateFreeThreaded(device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, graphicsCaptureItem.Size);
		using GraphicsCaptureSession session = pool.CreateCaptureSession(graphicsCaptureItem);
		try
		{
			session.IsCursorCaptureEnabled = false;
		}
		catch (Exception)
		{
		}
		TaskCompletionSource<byte[]> got = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
		pool.FrameArrived += delegate(Direct3D11CaptureFramePool p, object _)
		{
			using Direct3D11CaptureFrame direct3D11CaptureFrame = p.TryGetNextFrame();
			if (direct3D11CaptureFrame == null || got.Task.IsCompleted)
			{
				return;
			}
			try
			{
				byte[] array = Read(g, direct3D11CaptureFrame, width, height);
				if (array != null)
				{
					got.TrySetResult(array);
				}
			}
			catch (Exception exception)
			{
				got.TrySetException(exception);
			}
		};
		session.StartCapture();
		if (await Task.WhenAny(got.Task, Task.Delay(4000)) != got.Task)
		{
			throw new TimeoutException("the picture never showed on screen in one piece; nothing was saved");
		}
		GC.KeepAlive(target);
		await WritePngAsync(await got.Task, width, height, path);
	}

	private unsafe static byte[]? Read(Graphics g, Direct3D11CaptureFrame frame, int width, int height)
	{
		using ID3D11Texture2D iD3D11Texture2D = new ID3D11Texture2D(frame.Surface.As<IDirect3DDxgiInterfaceAccess>().GetInterface(typeof(ID3D11Texture2D).GUID));
		Texture2DDescription description = iD3D11Texture2D.Description;
		description.Usage = ResourceUsage.Staging;
		description.BindFlags = BindFlags.None;
		description.CPUAccessFlags = CpuAccessFlags.Read;
		description.MiscFlags = ResourceOptionFlags.None;
		using ID3D11Texture2D iD3D11Texture2D2 = g.D3D.CreateTexture2D(in description);
		ID3D11DeviceContext immediateContext = g.D3D.ImmediateContext;
		immediateContext.CopyResource(iD3D11Texture2D2, iD3D11Texture2D);
		MappedSubresource map = immediateContext.Map(iD3D11Texture2D2, 0u);
		try
		{
			if (description.Width < width + 8 || description.Height < height + 8)
			{
				return null;
			}
			byte* basePtr = (byte*)map.DataPointer;
			int num = width + 8 - 1;
			int num2 = height + 8 - 1;
			int num3 = 2;
			for (int i = 0; i <= num; i++)
			{
				if (!IsSentinel(i, num3) || !IsSentinel(i, num2 - num3))
				{
					return null;
				}
			}
			for (int j = 0; j <= num2; j++)
			{
				if (!IsSentinel(num3, j) || !IsSentinel(num - num3, j))
				{
					return null;
				}
			}
			byte[] array = new byte[width * height * 4];
			for (int k = 0; k < height; k++)
			{
				Marshal.Copy(map.DataPointer + (nint)((k + 4) * map.RowPitch + 16), array, k * width * 4, width * 4);
			}
			return array;
			unsafe bool IsSentinel(int x, int y)
			{
				byte* ptr = basePtr + y * map.RowPitch + x * 4;
				if (Math.Abs(*ptr - Sentinel.b) < 6 && Math.Abs(ptr[1] - Sentinel.g) < 6)
				{
					return Math.Abs(ptr[2] - Sentinel.r) < 6;
				}
				return false;
			}
		}
		finally
		{
			immediateContext.Unmap(iD3D11Texture2D2, 0u);
		}
	}

	public static async Task WritePngAsync(byte[] bgraPremultiplied, int width, int height, string path)
	{
		using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
		BitmapEncoder obj = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
		obj.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, (uint)width, (uint)height, 96.0, 96.0, bgraPremultiplied);
		await obj.FlushAsync();
		stream.Seek(0uL);
		byte[] bytes = new byte[stream.Size];
		using (DataReader reader = new DataReader(stream))
		{
			await reader.LoadAsync((uint)stream.Size);
			reader.ReadBytes(bytes);
		}
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
		await File.WriteAllBytesAsync(path, bytes);
	}
}
