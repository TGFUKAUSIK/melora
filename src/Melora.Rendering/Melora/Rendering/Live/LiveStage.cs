using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;
using Melora.Live;
using Melora.Rendering.Lyrics;
using Melora.Settings;
using SharpGen.Runtime;
using Vortice.DXGI;
using Vortice.Direct3D11;
using WinRT;
using Windows.UI.Composition;

namespace Melora.Rendering.Live;

public sealed class LiveStage : IDisposable
{
	private readonly Func<LiveLevels> levels;

	private readonly Action<LiveStage> ready;

	private readonly Action<LiveStage, LiveStageEnd> ended;

	private readonly Action<LiveStage>? pictured;

	private readonly string? name;

	private readonly Thread thread;

	private readonly AutoResetEvent poke = new AutoResetEvent(initialState: false);

	private readonly LyricsStage.FrameTimer timer = new LyricsStage.FrameTimer();

	private readonly object gate = new object();

	private int wantedWidth;

	private int wantedHeight;

	private int monitorWidth;

	private int monitorHeight;

	private bool visible;

	private bool closing;

	private bool lowPower;

	private bool paletteNew;

	private bool coverNew;

	private LiveSceneKind wantedKind;

	private readonly long startedAt = Stopwatch.GetTimestamp();

	private long switchedAt;

	private float reaction = 1f;

	private float speed = 1f;

	private long cursorMovedAt;

	private int cursorX;

	private int cursorY;

	private bool cursorKnown;

	private LivePalette palette = LivePalette.Plain;

	private Artwork? cover;

	private bool coverSameSong;

	private bool gone;

	private bool adaptersChanged;

	private LiveGpu? gpu;

	private LiveFilm? film;

	private IDXGISwapChain1? swapChain;

	private IDXGISwapChain3? swapChain3;

	private readonly ID3D11RenderTargetView?[] targets = new ID3D11RenderTargetView?[2];

	private nint frameReady;

	private IDXGIFactory7? adapterFactory;

	private int adapterCookie;

	private AutoResetEvent? adapterEvent;

	private RegisteredWaitHandle? adapterWait;

	private int width;

	private int height;

	private LiveScene? scene;

	private LiveSceneKind kind;

	private bool failing;

	private bool trimmed = true;

	private bool software;

	private bool madeOne;

	private LiveSwitchTiming? timing;

	private (string Scene, bool First, long Asked)? making;

	private int presented;

	private long cpuTicks;

	private const SwapChainFlags Flags = SwapChainFlags.FrameLatencyWaitableObject;

	private const int ReadyTimeoutMs = 100;

	private static readonly Guid CompositorIid = new Guid("B403CA50-7F8C-4E83-985F-CC45060036D8");

	public bool Software => Volatile.Read(in software);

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
				Poke();
			}
		}
	}

	public bool LowPower
	{
		set
		{
			lock (gate)
			{
				lowPower = value;
			}
		}
	}

	public int Presented => Volatile.Read(in presented);

	public TimeSpan Cpu => TimeSpan.FromTicks(Volatile.Read(in cpuTicks));

	private bool Closing
	{
		get
		{
			lock (gate)
			{
				return closing;
			}
		}
	}

	public LiveStage(Func<LiveLevels> levels, int monitorWidth, int monitorHeight, Action<LiveStage> ready, Action<LiveStage, LiveStageEnd> ended, Action<LiveStage>? pictured = null, string? name = null)
	{
		this.levels = levels;
		this.ready = ready;
		this.ended = ended;
		this.pictured = pictured;
		this.name = name;
		this.monitorWidth = Math.Max(monitorWidth, 1);
		this.monitorHeight = Math.Max(monitorHeight, 1);
		(int, int) tuple = Performance.Current.LiveStageSize(this.monitorWidth, this.monitorHeight);
		wantedWidth = tuple.Item1;
		wantedHeight = tuple.Item2;
		thread = new Thread(Run)
		{
			IsBackground = true,
			Name = "Melora live wallpaper"
		};
		thread.Start();
	}

	public CompositionSurfaceBrush? Brush(Compositor compositor)
	{
		nint surface;
		lock (gate)
		{
			if (gone || closing || swapChain == null)
			{
				return null;
			}
			CastExtensions.As<ICompositorInterop>(compositor).CreateCompositionSurfaceForSwapChain(swapChain.NativePointer, out surface);
		}
		try
		{
			CompositionSurfaceBrush compositionSurfaceBrush = SurfaceBrush(compositor, surface);
			compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
			return compositionSurfaceBrush;
		}
		finally
		{
			Marshal.Release(surface);
		}
	}

	public static void Drop(CompositionSurfaceBrush? brush)
	{
		if (brush == null)
		{
			return;
		}
		try
		{
			brush.Surface = null;
		}
		catch (Exception ex) when (((ex is ObjectDisposedException || ex is COMException) ? 1 : 0) != 0)
		{
		}
		try
		{
			brush.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
	}

	private unsafe static CompositionSurfaceBrush SurfaceBrush(Compositor compositor, nint surface)
	{
		Marshal.ThrowExceptionForHR(Marshal.QueryInterface(((IWinRTObject)compositor).NativeObject.ThisPtr, in CompositorIid, out var ppv));
		try
		{
			nint num = default(nint);
			Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)(*(IntPtr*)((nint)(*(IntPtr*)ppv) + (nint)24 * (nint)sizeof(nint))))(ppv, surface, &num));
			try
			{
				return CompositionSurfaceBrush.FromAbi(num);
			}
			finally
			{
				Marshal.Release(num);
			}
		}
		finally
		{
			Marshal.Release(ppv);
		}
	}

	public void Resize(int monitorWidth, int monitorHeight)
	{
		var (num, num2) = Performance.Current.LiveStageSize(Math.Max(monitorWidth, 1), Math.Max(monitorHeight, 1));
		lock (gate)
		{
			this.monitorWidth = Math.Max(monitorWidth, 1);
			this.monitorHeight = Math.Max(monitorHeight, 1);
			wantedWidth = num;
			wantedHeight = num2;
			Poke();
		}
	}

	public void Set(LiveSceneKind kind, double reaction, double speed)
	{
		lock (gate)
		{
			if (kind != wantedKind)
			{
				switchedAt = Stopwatch.GetTimestamp();
			}
			wantedKind = kind;
			this.reaction = (float)LiveCatalog.Reaction(reaction);
			this.speed = (float)LiveCatalog.Speed(speed);
			Poke();
		}
	}

	public void SetPalette(LivePalette p)
	{
		lock (gate)
		{
			palette = p;
			paletteNew = true;
		}
	}

	public void SetCover(Artwork? art, bool sameSong = false)
	{
		lock (gate)
		{
			if (cover != art)
			{
				coverSameSong = LiveCoverSong.Merged(coverNew, coverSameSong, sameSong);
				cover = art;
				coverNew = true;
			}
		}
	}

	private void Poke()
	{
		if (!gone)
		{
			poke.Set();
		}
	}

	private void Run()
	{
		LiveStageEnd? liveStageEnd;
		try
		{
			liveStageEnd = Make();
			if (!liveStageEnd.HasValue && !Closing)
			{
				liveStageEnd = Frames();
			}
		}
		catch (Exception e)
		{
			Log.Error("live wallpaper: the stage stopped", e);
			liveStageEnd = LiveStageEnd.Failed;
		}
		finally
		{
			Release();
		}
		if (!liveStageEnd.HasValue)
		{
			return;
		}
		LiveStageEnd valueOrDefault = liveStageEnd.GetValueOrDefault();
		if (!Closing)
		{
			try
			{
				ended(this, valueOrDefault);
			}
			catch (Exception e2)
			{
				Log.Error("live wallpaper: stopped", e2);
			}
		}
	}

	private LiveStageEnd? Make()
	{
		try
		{
			gpu = new LiveGpu();
		}
		catch (SharpGenException ex) when (ex.ResultCode == Vortice.DXGI.ResultCode.Unsupported)
		{
			Log.Warn("live wallpaper: the graphics chip can't do Direct3D 11 (feature level 11); no live wallpaper here");
			return LiveStageEnd.Unsupported;
		}
		catch (Exception e)
		{
			Log.Error("live wallpaper: no graphics device", e);
			return LiveStageEnd.Failed;
		}
		try
		{
			Volatile.Write(ref software, gpu.Software);
			film = new LiveFilm(gpu);
			lock (gate)
			{
				int num = wantedWidth;
				int num2 = wantedHeight;
				width = num;
				height = num2;
			}
			using IDXGIDevice iDXGIDevice = gpu.Device.QueryInterface<IDXGIDevice>();
			using IDXGIAdapter iDXGIAdapter = iDXGIDevice.GetAdapter();
			using IDXGIFactory2 iDXGIFactory = iDXGIAdapter.GetParent<IDXGIFactory2>();
			SwapChainDescription1 desc = new SwapChainDescription1((uint)width, (uint)height, Format.B8G8R8A8_UNorm, stereo: false, Usage.RenderTargetOutput, 2u, Scaling.Stretch, SwapEffect.FlipSequential, AlphaMode.Premultiplied, SwapChainFlags.FrameLatencyWaitableObject);
			swapChain = iDXGIFactory.CreateSwapChainForComposition(gpu.Device, desc);
			swapChain3 = swapChain.QueryInterfaceOrNull<IDXGISwapChain3>();
			using (IDXGISwapChain2 iDXGISwapChain = swapChain.QueryInterfaceOrNull<IDXGISwapChain2>())
			{
				if (iDXGISwapChain != null)
				{
					iDXGISwapChain.MaximumFrameLatency = 1u;
					frameReady = iDXGISwapChain.FrameLatencyWaitableObject;
				}
			}
			if (gpu.Software)
			{
				Log.Warn("live wallpaper: drawn by the processor (" + gpu.AdapterName + "): 15 frames a second, half the pixels");
				WatchAdapters(iDXGIFactory);
			}
		}
		catch (Exception e2)
		{
			Log.Error("live wallpaper: the stage couldn't be made", e2);
			return LiveStageEnd.Failed;
		}
		if (Closing)
		{
			return null;
		}
		try
		{
			ready(this);
		}
		catch (Exception e3)
		{
			Log.Error("live wallpaper: ready", e3);
		}
		return null;
	}

	private void WatchAdapters(IDXGIFactory2 factory)
	{
		adapterFactory = factory.QueryInterfaceOrNull<IDXGIFactory7>();
		if (adapterFactory == null)
		{
			return;
		}
		try
		{
			adapterEvent = new AutoResetEvent(initialState: false);
			adapterCookie = adapterFactory.RegisterAdaptersChangedEvent(adapterEvent.SafeWaitHandle.DangerousGetHandle());
			adapterWait = ThreadPool.RegisterWaitForSingleObject(adapterEvent, delegate
			{
				lock (gate)
				{
					adaptersChanged = true;
					Poke();
				}
			}, null, -1, executeOnlyOnce: true);
		}
		catch (Exception ex)
		{
			Log.Warn("live wallpaper: adapter changes not watched (" + ex.Message + ")");
			adapterFactory.Dispose();
			adapterFactory = null;
		}
	}

	private LiveStageEnd? Frames()
	{
		LiveGpu liveGpu = gpu;
		LiveFilm liveFilm = film;
		IDXGISwapChain1 iDXGISwapChain = swapChain;
		long frequency = Stopwatch.Frequency;
		long num = 0L;
		long ideal = 0L;
		long? num2 = null;
		DisplayClock.Refresh? refresh = null;
		long num3 = 0L;
		bool flag = false;
		bool flag2 = false;
		while (true)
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
			LivePalette? livePalette = null;
			bool flag3 = false;
			bool sameSong = false;
			Artwork artwork = null;
			bool flag4;
			bool onBattery;
			int num4;
			int num5;
			LiveSceneKind liveSceneKind;
			long num6;
			float num7;
			float num8;
			bool flag5;
			lock (gate)
			{
				if (closing)
				{
					return null;
				}
				if (adaptersChanged)
				{
					return LiveStageEnd.AdaptersChanged;
				}
				flag4 = visible;
				onBattery = lowPower;
				PerformanceBudget stageBudget = (software ? Performance.LiveSoftware : Performance.Current);
				(int, int) stageSize = stageBudget.LiveStageSize(monitorWidth, monitorHeight);
				num4 = stageSize.Item1;
				num5 = stageSize.Item2;
				liveSceneKind = wantedKind;
				num6 = switchedAt;
				num7 = reaction;
				num8 = speed;
				int num9;
				if (num2.HasValue)
				{
					long valueOrDefault2 = num2.GetValueOrDefault();
					num9 = ((Stopwatch.GetTimestamp() < valueOrDefault2 - frequency / 2000) ? 1 : 0);
				}
				else
				{
					num9 = 0;
				}
				flag5 = (byte)num9 != 0;
				if (flag4 && !flag5)
				{
					if (paletteNew)
					{
						livePalette = palette;
						paletteNew = false;
					}
					if (coverNew)
					{
						artwork = cover;
						sameSong = coverSameSong;
						flag3 = true;
						coverNew = false;
					}
				}
			}
			if (!flag4)
			{
				if (!trimmed)
				{
					liveFilm.Trim();
					liveGpu.Context.ClearState();
					liveGpu.Context.Flush();
					trimmed = true;
				}
				num = 0L;
				ideal = 0L;
				num2 = null;
			}
			else
			{
				if (flag5)
				{
					continue;
				}
				if (!flag || Stopwatch.GetTimestamp() - num3 > frequency)
				{
					refresh = DisplayClock.Read();
					num3 = Stopwatch.GetTimestamp();
					flag = true;
				}
				long num10 = (long)Math.Round((refresh?.Period ?? (1.0 / 60.0)) * (double)frequency);
				try
				{
					if (num4 != width || num5 != height)
					{
						DropTargets();
						iDXGISwapChain.ResizeBuffers(2u, (uint)num4, (uint)num5, Format.B8G8R8A8_UNorm, SwapChainFlags.FrameLatencyWaitableObject).CheckError();
						width = num4;
						height = num5;
					}
					if (scene == null || liveSceneKind != kind)
					{
						long timestamp = Stopwatch.GetTimestamp();
						long shaderTicks = liveGpu.ShaderTicks;
						timing = null;
						making = (LiveCatalog.Raw(liveSceneKind), !madeOne, madeOne ? num6 : startedAt);
						scene?.Dispose();
						scene = null;
						LiveScene liveScene = LiveScenes.Make(liveSceneKind, liveGpu);
						making = null;
						scene = liveScene;
						kind = liveSceneKind;
						if (Closing)
						{
							return null;
						}
						liveScene.SetPalette(livePalette ?? CurrentPalette());
						liveScene.SetCover(flag3 ? artwork : CurrentCover());
						livePalette = null;
						flag3 = false;
						timing = new LiveSwitchTiming(LiveCatalog.Raw(liveSceneKind), name, !madeOne, madeOne ? num6 : startedAt, timestamp, Stopwatch.GetTimestamp(), liveGpu.ShaderTicks - shaderTicks);
						madeOne = true;
					}
					if (livePalette.HasValue)
					{
						LivePalette valueOrDefault3 = livePalette.GetValueOrDefault();
						scene.SetPalette(valueOrDefault3);
					}
					if (flag3)
					{
						scene.SetCover(artwork, sameSong);
					}
					PerformanceBudget performanceBudget = (software ? Performance.LiveSoftware : Performance.Current);
					int num11 = performanceBudget.LiveFrameRate(onBattery);
					// A live wallpaper is soft, moving light behind the person's work. While the
					// pointer is moving, the compositor frame the cursor is waiting on matters
					// more: ease the wallpaper back to 15 a second (its step still uses the real
					// elapsed time, so nothing slows down, it just presents less often), and let
					// it return to full rate the moment the pointer settles. Max is exempt, as
					// on the lyrics stage: easing to 15 a second there is what made the cursor
					// itself step at a fraction of the display rate.
					if (performanceBudget.Stop != PerformanceStop.Max && CursorMoving())
					{
						num11 = Math.Min(num11, 15);
					}
					if (frameReady != 0 && !flag2)
					{
						flag2 = WaitForSingleObject(frameReady, 100) == 0;
					}
					long timestamp2 = Stopwatch.GetTimestamp();
					long num12 = refresh?.NextAfter(timestamp2) ?? timestamp2;
					float dt = ((num == 0L) ? (1f / (float)num11) : ((float)Math.Clamp((double)(num12 - num) / (double)frequency, 0.0, 0.1)));
					num = num12;
					scene.Reaction = num7;
					scene.Speed = num8;
					scene.Step(levels(), dt);
					var (drawWidth, drawHeight) = performanceBudget.LiveDrawSize(width, height, scene.Look.RenderScale);
					ID3D11RenderTargetView target = Target();
					liveFilm.Frame(scene, target, width, height, drawWidth, drawHeight, performanceBudget.LiveSamples);
					trimmed = false;
					if (Closing)
					{
						return null;
					}
					Result hr = iDXGISwapChain.Present(1u, PresentFlags.None);
					long num13 = (timing.HasValue ? Stopwatch.GetTimestamp() : 0);
					flag2 = false;
					LiveSwitchTiming? liveSwitchTiming;
					if (Lost(hr))
					{
						liveSwitchTiming = timing;
						if (liveSwitchTiming.HasValue)
						{
							Log.Info(liveSwitchTiming.GetValueOrDefault().Line(num13, frequency, lost: true));
						}
						return LiveStageEnd.Lost;
					}
					if (Interlocked.Increment(ref presented) == 1 && pictured != null)
					{
						try
						{
							pictured(this);
						}
						catch (Exception e)
						{
							Log.Error("live wallpaper: pictured", e);
						}
					}
					liveSwitchTiming = timing;
					if (liveSwitchTiming.HasValue)
					{
						LiveSwitchTiming valueOrDefault4 = liveSwitchTiming.GetValueOrDefault();
						timing = null;
						Log.Info(valueOrDefault4.Line(num13, frequency));
					}
					if (GetThreadTimes(GetCurrentThread(), out var _, out var _, out var kernel, out var user))
					{
						Volatile.Write(ref cpuTicks, kernel + user);
					}
					failing = false;
					long num14 = frequency / num11;
					if (refresh.HasValue)
					{
						(long Refreshes, long NextIdeal) tuple2 = LivePacing.Next(num12, ideal, num10, num14);
						long item = tuple2.Refreshes;
						ideal = tuple2.NextIdeal;
						num2 = num12 + (item - 1) * num10 + num10 / 8;
					}
					else
					{
						num2 = timestamp2 + num14;
					}
				}
				catch (Exception ex)
				{
					num2 = null;
					long lost = ((timing.HasValue || making.HasValue) ? Stopwatch.GetTimestamp() : 0);
					(string, bool, long)? tuple3 = making;
					making = null;
					if (Lost((ex is SharpGenException ex2) ? ex2.ResultCode : default(Result)))
					{
						LiveSwitchTiming? liveSwitchTiming = timing;
						if (liveSwitchTiming.HasValue)
						{
							Log.Info(liveSwitchTiming.GetValueOrDefault().LostLine(lost, frequency));
						}
						else if (tuple3.HasValue)
						{
							(string, bool, long) valueOrDefault5 = tuple3.GetValueOrDefault();
							Log.Info(LiveSwitchTiming.LostMaking(valueOrDefault5.Item1, name, valueOrDefault5.Item2, valueOrDefault5.Item3, lost, frequency));
						}
						return LiveStageEnd.Lost;
					}
					if (!failing)
					{
						Log.Error("live wallpaper frame", ex);
					}
					failing = true;
				}
			}
		}
	}

	private LivePalette CurrentPalette()
	{
		lock (gate)
		{
			return palette;
		}
	}

	private Artwork? CurrentCover()
	{
		lock (gate)
		{
			return cover;
		}
	}

	private ID3D11RenderTargetView Target()
	{
		int index = Math.Clamp((int)(swapChain3?.CurrentBackBufferIndex ?? 0u), 0, targets.Length - 1);
		ID3D11RenderTargetView? target = targets[index];
		if (target == null)
		{
			// The flip chain alternates two buffers. Keep one view for each so a live
			// wallpaper frame is a draw, not a new wrapper and view every time.
			using ID3D11Texture2D resource = swapChain.GetBuffer<ID3D11Texture2D>((uint)index);
			target = gpu.Device.CreateRenderTargetView(resource);
			targets[index] = target;
		}
		return target;
	}

	private void DropTargets()
	{
		for (int i = 0; i < targets.Length; i++)
		{
			targets[i]?.Dispose();
			targets[i] = null;
		}
	}

	private bool CursorMoving()
	{
		if (!GetCursorPos(out CursorPoint point))
		{
			return false;
		}
		long now = Stopwatch.GetTimestamp();
		bool moved = !cursorKnown || point.X != cursorX || point.Y != cursorY;
		cursorKnown = true;
		cursorX = point.X;
		cursorY = point.Y;
		if (moved)
		{
			cursorMovedAt = now;
		}
		return (double)(now - cursorMovedAt) / (double)Stopwatch.Frequency < 0.3;
	}

	private bool Lost(Result hr)
	{
		if (hr != Vortice.DXGI.ResultCode.DeviceRemoved && hr != Vortice.DXGI.ResultCode.DeviceReset && !gpu.Removed)
		{
			return false;
		}
		Log.Warn($"live wallpaper: the graphics device was lost (0x{hr.Code:X8})");
		return true;
	}

	private void Release()
	{
		lock (gate)
		{
			gone = true;
		}
		Quietly(delegate
		{
			adapterWait?.Unregister(null);
		});
		Quietly(delegate
		{
			if (adapterFactory != null && adapterCookie != 0)
			{
				adapterFactory.UnregisterAdaptersChangedEvent(adapterCookie);
			}
		});
		Quietly(delegate
		{
			adapterFactory?.Dispose();
		});
		Quietly(delegate
		{
			adapterEvent?.Dispose();
		});
		Quietly(delegate
		{
			scene?.Dispose();
		});
		Quietly(DropTargets);
		Quietly(delegate
		{
			film?.Dispose();
		});
		Quietly(delegate
		{
			if (frameReady != 0)
			{
				CloseHandle(frameReady);
			}
		});
		Quietly(delegate
		{
			swapChain?.Dispose();
		});
		Quietly(delegate
		{
			swapChain3?.Dispose();
		});
		Quietly(delegate
		{
			gpu?.Dispose();
		});
		Quietly(timer.Dispose);
		Quietly(poke.Dispose);
		scene = null;
		film = null;
		swapChain = null;
		swapChain3 = null;
		gpu = null;
		frameReady = 0;
	}

	private static void Quietly(Action a)
	{
		try
		{
			a();
		}
		catch (Exception ex)
		{
			Log.Warn("live wallpaper: letting go: " + ex.Message);
		}
	}

	public void Dispose()
	{
		lock (gate)
		{
			if (!closing)
			{
				closing = true;
				Poke();
			}
		}
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct CursorPoint
	{
		public int X;

		public int Y;
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern bool GetCursorPos(out CursorPoint point);

	[DllImport("kernel32.dll")]
	private static extern uint WaitForSingleObject(nint handle, int ms);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(nint handle);

	[DllImport("kernel32.dll")]
	private static extern nint GetCurrentThread();

	[DllImport("kernel32.dll")]
	private static extern bool GetThreadTimes(nint thread, out long creation, out long exit, out long kernel, out long user);
}
