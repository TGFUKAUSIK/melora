using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using Melora.Diagnostics;
using Melora.Lyrics;
using Melora.Settings;
using SharpGen.Runtime;
using Vortice.DXGI;
using Vortice.Direct3D11;
using WinRT;
using Windows.System;
using Windows.UI.Composition;

namespace Melora.Rendering.Lyrics;

public sealed class LyricsStage : IDisposable
{
	public sealed class FrameTimes
	{
		private readonly object gate = new object();

		private readonly List<(long At, double WorkMs, double Step, double TargetMs, bool Skipped)> frames = new List<(long, double, double, double, bool)>();

		public void Add(long at, double workMs, double step, double targetMs, bool skipped)
		{
			lock (gate)
			{
				frames.Add((at, workMs, step, targetMs, skipped));
			}
		}

		public (long At, double WorkMs, double Step, double TargetMs, bool Skipped)[] Take()
		{
			lock (gate)
			{
				(long At, double WorkMs, double Step, double TargetMs, bool Skipped)[] result = frames.ToArray();
				frames.Clear();
				return result;
			}
		}
	}

	internal sealed class FrameTimer : IDisposable
	{
		private sealed class Handle : WaitHandle
		{
			public Handle(nint h)
			{
				base.SafeWaitHandle = new SafeWaitHandle(h, ownsHandle: true);
			}
		}

		private readonly Handle? handle;

		public FrameTimer()
		{
			nint num = CreateWaitableTimerExW(0, null, 2u, 2031619u);
			if (num == 0)
			{
				num = CreateWaitableTimerExW(0, null, 0u, 2031619u);
			}
			if (num != 0)
			{
				handle = new Handle(num);
			}
		}

		public void Wait(long until, WaitHandle poke)
		{
			long num = until - Stopwatch.GetTimestamp();
			if (num > 0)
			{
				long due = -Math.Max(1L, num * 10000000 / Stopwatch.Frequency);
				if (handle != null && SetWaitableTimer(handle.SafeWaitHandle, ref due, 0, 0, 0, resume: false))
				{
					WaitHandle.WaitAny(new WaitHandle[2] { poke, handle });
				}
				else
				{
					poke.WaitOne(TimeSpan.FromTicks(-due));
				}
			}
		}

		public void Dispose()
		{
			handle?.Dispose();
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
		private static extern nint CreateWaitableTimerExW(nint attributes, string? name, uint flags, uint access);

		[DllImport("kernel32.dll")]
		private static extern bool SetWaitableTimer(SafeHandle timer, ref long due, int period, nint routine, nint arg, bool resume);
	}

	private readonly Func<LyricsFrame?> frame;

	private readonly LyricsEngine engine;

	private readonly IDXGISwapChain1 swapChain;

	private readonly LyricsViewState state = new LyricsViewState();

	private readonly Thread thread;

	private readonly AutoResetEvent poke = new AutoResetEvent(initialState: false);

	private readonly nint frameReady;

	private readonly FrameTimer timer = new FrameTimer();

	private readonly object gate = new object();

	private int width;

	private int height;

	private int wantedWidth;

	private int wantedHeight;

	private bool visible = true;

	private bool closing;

	private float wantedScale = 1f;

	private float scale = 1f;

	private double time;

	private bool lost;

	private bool failing;

	private const SwapChainFlags Flags = SwapChainFlags.FrameLatencyWaitableObject;

	private const int ReadyTimeoutMs = 100;

	private int presented;

	private int skipped;

	public nint SwapChain => swapChain.NativePointer;

	public bool Visible
	{
		get
		{
			lock (gate)
			{
				return visible;
			}
		}
		set
		{
			lock (gate)
			{
				visible = value;
			}
			if (value)
			{
				poke.Set();
			}
		}
	}

	public FrameTimes? Timing { get; set; }

	public (int Presented, int Skipped) Frames => (Presented: Volatile.Read(in presented), Skipped: Volatile.Read(in skipped));

	public event Action? DeviceLost;

	public static LyricsStage? TryCreate(Func<LyricsFrame?> frame, int width, int height, Fonts? fonts = null, bool visible = true)
	{
		LyricsEngine lyricsEngine = LyricsEngine.TryCreate(fonts);
		if (lyricsEngine == null)
		{
			return null;
		}
		try
		{
			return new LyricsStage(lyricsEngine, frame, width, height, visible);
		}
		catch (Exception e)
		{
			Log.Error("lyrics stage", e);
			lyricsEngine.Dispose();
			return null;
		}
	}

	public static void CreateOn(DispatcherQueue queue, Func<LyricsFrame?> frame, int width, int height, Fonts? fonts, bool visible, Action<LyricsStage?> made)
	{
		Task.Run(delegate
		{
			LyricsStage stage = TryCreate(frame, width, height, fonts, visible);
			if (!queue.TryEnqueue(delegate
			{
				try
				{
					made(stage);
				}
				catch (Exception e)
				{
					Log.Error("lyrics stage: made", e);
				}
			}))
			{
				stage?.Dispose();
			}
		});
	}

	public static void Release(LyricsStage stage)
	{
		Task.Run(delegate
		{
			try
			{
				stage.Dispose();
			}
			catch (Exception ex)
			{
				Log.Warn("lyrics stage: let go (" + ex.Message + ")");
			}
		});
	}

	private LyricsStage(LyricsEngine engine, Func<LyricsFrame?> frame, int width, int height, bool visible)
	{
		this.engine = engine;
		this.frame = frame;
		this.visible = visible;
		this.width = (wantedWidth = Math.Max(width, 1));
		this.height = (wantedHeight = Math.Max(height, 1));
		using IDXGIDevice iDXGIDevice = engine.Device.QueryInterface<IDXGIDevice>();
		using IDXGIAdapter iDXGIAdapter = iDXGIDevice.GetAdapter();
		using IDXGIFactory2 iDXGIFactory = iDXGIAdapter.GetParent<IDXGIFactory2>();
		SwapChainDescription1 desc = new SwapChainDescription1((uint)this.width, (uint)this.height, Format.B8G8R8A8_UNorm, stereo: false, Usage.RenderTargetOutput, 2u, Scaling.Stretch, SwapEffect.FlipSequential, AlphaMode.Premultiplied, SwapChainFlags.FrameLatencyWaitableObject);
		swapChain = iDXGIFactory.CreateSwapChainForComposition(engine.Device, desc);
		using (IDXGISwapChain2 iDXGISwapChain = swapChain.QueryInterfaceOrNull<IDXGISwapChain2>())
		{
			if (iDXGISwapChain != null)
			{
				iDXGISwapChain.MaximumFrameLatency = 1u;
				frameReady = iDXGISwapChain.FrameLatencyWaitableObject;
			}
		}
		thread = new Thread(Run)
		{
			IsBackground = true,
			Name = "Melora lyrics"
		};
		thread.Start();
	}

	public CompositionSurfaceBrush Brush(Compositor compositor)
	{
		CastExtensions.As<ICompositorInterop>(compositor).CreateCompositionSurfaceForSwapChain(swapChain.NativePointer, out var surface);
		ICompositionSurface surface2 = MarshalInterface<ICompositionSurface>.FromAbi(surface);
		Marshal.Release(surface);
		CompositionSurfaceBrush compositionSurfaceBrush = compositor.CreateSurfaceBrush(surface2);
		compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
		return compositionSurfaceBrush;
	}

	public void SetScale(float scale)
	{
		if (scale > 0f)
		{
			lock (gate)
			{
				wantedScale = scale;
			}
			poke.Set();
		}
	}

	public void Resize(int w, int h)
	{
		lock (gate)
		{
			wantedWidth = Math.Max(w, 1);
			wantedHeight = Math.Max(h, 1);
		}
		poke.Set();
	}

	public void Poke()
	{
		poke.Set();
	}

	private void Run()
	{
		long frequency = Stopwatch.Frequency;
		long num = 0L;
		long? num2 = 0L;
		DisplayClock.Refresh? refresh = null;
		long num3 = 0L;
		bool flag = false;
		bool flag2 = false;
		while (true)
		{
			try
			{
				if (num2.HasValue)
				{
					long valueOrDefault = num2.GetValueOrDefault();
					if (valueOrDefault > Stopwatch.GetTimestamp())
					{
						timer.Wait(valueOrDefault, poke);
					}
				}
				else
				{
					poke.WaitOne();
				}
			}
			catch (ObjectDisposedException)
			{
				break;
			}
			bool flag3;
			int num4;
			int num5;
			float num6;
			lock (gate)
			{
				if (closing)
				{
					break;
				}
				flag3 = visible;
				num4 = wantedWidth;
				num5 = wantedHeight;
				num6 = wantedScale;
			}
			if (!flag3 || lost)
			{
				num2 = null;
				continue;
			}
			if (!flag || Stopwatch.GetTimestamp() - num3 > frequency)
			{
				refresh = DisplayClock.Read();
				num3 = Stopwatch.GetTimestamp();
				flag = true;
			}
			long num7 = (long)Math.Round((refresh?.Period ?? (1.0 / 60.0)) * (double)frequency);
			try
			{
				if (num4 != width || num5 != height)
				{
					state.Dispose();
					swapChain.ResizeBuffers(2u, (uint)num4, (uint)num5, Format.B8G8R8A8_UNorm, SwapChainFlags.FrameLatencyWaitableObject).CheckError();
					width = num4;
					height = num5;
				}
				if (num6 != scale)
				{
					using IDXGISwapChain2 iDXGISwapChain = swapChain.QueryInterfaceOrNull<IDXGISwapChain2>();
					if (iDXGISwapChain != null)
					{
						iDXGISwapChain.MatrixTransform = Matrix3x2.CreateScale(1f / num6);
					}
					scale = num6;
				}
				if (frameReady != 0 && !flag2)
				{
					flag2 = WaitForSingleObject(frameReady, 100) == 0;
				}
				long timestamp = Stopwatch.GetTimestamp();
				long num8 = refresh?.NextAfter(timestamp) ?? timestamp;
				float num9 = ((num == 0L) ? 0f : ((float)Math.Min((double)(num8 - num) / (double)frequency, 0.1)));
				num = num8;
				LyricsFrame? lyricsFrame = frame();
				LyricsFrame valueOrDefault2;
				LyricsScene scene;
				PerformanceBudget current;
				if (lyricsFrame.HasValue)
				{
					valueOrDefault2 = lyricsFrame.GetValueOrDefault();
					if (valueOrDefault2.Running)
					{
						time += num9;
					}
					double num10 = (valueOrDefault2.Running ? ((double)(num8 - timestamp) / (double)frequency) : 0.0);
					scene = valueOrDefault2.Scene with
					{
						Time = valueOrDefault2.Scene.Time + time,
						Position = valueOrDefault2.Scene.Position + num10
					};
					current = Performance.Current;
					state.SkipSame = current.SkipSameFrames;
					using (ID3D11Texture2D resource = swapChain.GetBuffer<ID3D11Texture2D>(0u))
					{
						using ID3D11RenderTargetView target = engine.Device.CreateRenderTargetView(resource);
						engine.Render(scene, state, target, width, height, num9);
					}
					if (state.Skipped)
					{
						Interlocked.Increment(ref skipped);
						goto IL_039c;
					}
					Result hr = swapChain.Present(1u, PresentFlags.None);
					flag2 = false;
					if (!Lost(hr))
					{
						Interlocked.Increment(ref presented);
						goto IL_039c;
					}
					num2 = null;
				}
				else
				{
					num2 = null;
				}
				goto end_IL_0121;
				IL_039c:
				failing = false;
				double num11 = FrameSeconds(scene, valueOrDefault2.Running, current);
				long timestamp2 = Stopwatch.GetTimestamp();
				Timing?.Add(timestamp2, (double)(timestamp2 - timestamp) * 1000.0 / (double)frequency, num9, (num11 < 0.0) ? (-1.0) : (num11 * 1000.0), state.Skipped);
				if (num11 < 0.0)
				{
					num2 = null;
					continue;
				}
				int num12 = ((num11 == 0.0) ? 1 : Math.Max(1, (int)Math.Round(num11 * (double)frequency / (double)num7)));
				num2 = (refresh.HasValue ? (num8 + (num12 - 1) * num7 + num7 / 8) : (timestamp + num12 * num7 - frequency / 2000));
				if (num12 >= 2 && num2 - timestamp2 > frequency * 8 / 1000)
				{
					engine.Prepare(scene, width, height, num2.Value - frequency * 3 / 1000);
				}
				end_IL_0121:;
			}
			catch (Exception ex2)
			{
				num2 = null;
				if (!Lost((ex2 is SharpGenException ex3) ? ex3.ResultCode : default(Result)))
				{
					if (!failing)
					{
						Log.Error("lyrics frame", ex2);
					}
					failing = true;
				}
			}
		}
	}

	private bool Lost(Result hr)
	{
		if (lost)
		{
			return true;
		}
		Result deviceRemovedReason = engine.Device.DeviceRemovedReason;
		if (hr != Vortice.DXGI.ResultCode.DeviceRemoved && hr != Vortice.DXGI.ResultCode.DeviceReset && !deviceRemovedReason.Failure)
		{
			return false;
		}
		lost = true;
		Log.Warn($"lyrics stage: the graphics device was lost (0x{hr.Code:X8}, reason 0x{deviceRemovedReason.Code:X8}); the stage is made again");
		try
		{
			this.DeviceLost?.Invoke();
		}
		catch (Exception e)
		{
			Log.Error("lyrics stage: device lost", e);
		}
		return true;
	}

	private double FrameSeconds(LyricsScene scene, bool running, PerformanceBudget budget)
	{
		WordClock wordClock = new WordClock(scene.Words, scene.Position);
		bool flag = state.Previous != null;
		if (!running)
		{
			if (!flag)
			{
				if (scene.Status != LyricsStatus.Loading)
				{
					return -1.0;
				}
				return budget.LyricsFrameSeconds(LyricsMotion.Standing);
			}
			return budget.LyricsFrameSeconds(LyricsMotion.Words);
		}
		if (flag)
		{
			return budget.LyricsFrameSeconds(LyricsMotion.Words);
		}
		LyricsBackdrop backdrop = scene.Backdrop;
		bool flag2 = (uint)(backdrop - 2) <= 1u;
		bool flag3 = flag2;
		if (scene.Status != LyricsStatus.Synced)
		{
			if (!flag3)
			{
				if (scene.Status != LyricsStatus.Loading)
				{
					return -1.0;
				}
				return budget.LyricsFrameSeconds(LyricsMotion.Standing);
			}
			return budget.LyricsFrameSeconds(LyricsMotion.Backdrop);
		}
		if ((wordClock.Index < 0 && scene.Words.Count > 0 && scene.Words[0].Start - scene.Position < 1.0) || (wordClock.Index >= 0 && wordClock.SinceStart < 0.4))
		{
			return budget.LyricsFrameSeconds(LyricsMotion.Words);
		}
		return budget.LyricsFrameSeconds(flag3 ? LyricsMotion.Backdrop : LyricsMotion.Standing);
	}

	public void Dispose()
	{
		lock (gate)
		{
			closing = true;
		}
		poke.Set();
		thread.Join(2000);
		state.Dispose();
		if (frameReady != 0)
		{
			CloseHandle(frameReady);
		}
		swapChain.Dispose();
		engine.Dispose();
		timer.Dispose();
		poke.Dispose();
	}

	[DllImport("kernel32.dll")]
	private static extern uint WaitForSingleObject(nint handle, int ms);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(nint handle);
}
