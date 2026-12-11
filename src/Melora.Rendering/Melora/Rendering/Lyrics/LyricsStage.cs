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

		private readonly WaitHandle[] waits = new WaitHandle[2];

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
					// Waiting is on the render thread every frame. A fresh array here showed up as
					// steady garbage on the cursor's thread, so the two handles are kept in place.
					waits[0] = poke;
					waits[1] = handle;
					WaitHandle.WaitAny(waits);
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

	private readonly ID3D11RenderTargetView?[] targets = new ID3D11RenderTargetView?[2];

	private IDXGISwapChain3? swapChain3;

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

	private long cursorMovedAt;

	private int rateDivisor = 1;

	private int calmFrames;

	private int overloadStreak;

	private double lastWorkMs;

	private int cursorX;

	private int cursorY;

	private bool cursorKnown;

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

	/// <summary>
	/// Leaves out frames that would be pixel-for-pixel the same, and lets a still scene sleep
	/// until the next word rather than waking the compositor every frame. The desktop layer
	/// keeps this on so a held lyric line costs the cursor nothing.
	/// </summary>
	public bool SkipIdentical { get; set; }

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

	public static void Release(LyricsStage? stage)
	{
		if (stage == null)
		{
			return;
		}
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
		swapChain3 = swapChain.QueryInterfaceOrNull<IDXGISwapChain3>();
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
					DropTargets();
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
				long workDoneAt = timestamp;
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
					double num10 = (valueOrDefault2.Running ? ((double)(num8 - timestamp) / (double)frequency) : 0.0);
					double scenePosition = valueOrDefault2.Scene.Position + num10;
					bool still = Still(valueOrDefault2, scenePosition);
					if (valueOrDefault2.Running && !still)
					{
						time += num9;
					}
					scene = valueOrDefault2.Scene with
					{
						Time = valueOrDefault2.Scene.Time + time,
						Position = scenePosition
					};
					current = Performance.Current;
					state.SkipSame = current.SkipSameFrames || SkipIdentical;
					state.Still = still;
					ID3D11RenderTargetView target = Target();
					engine.Render(scene, state, target, width, height, num9);
					if (state.Skipped)
					{
						Interlocked.Increment(ref skipped);
						goto IL_039c;
					}
					workDoneAt = Stopwatch.GetTimestamp();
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
				// The desktop layer is the only stage that opts into SkipIdentical, and
				// its cap follows the performance stop the person picked (Max at the
				// display's refresh rate, Best at 60, Balanced at 30, Light at 20)
				// rather than one hardcoded rate. At a fixed stop the rate halves
				// while the pointer moves: the desktop compositor is shared by every
				// window, so the frame the cursor is waiting on matters more than the
				// one behind it - except during a line change, which keeps the picked
				// rate so the hand-over stays smooth instead of stepping.
				// Max is exempt from the halving: presenting every refresh is the Max
				// promise, and halving there (compounded by the governor below) is
				// what stepped the words - and, through the shared compositor, the
				// cursor - to 72/36 fps on a 144 Hz display. At Max the governor is
				// the only thing allowed to slow presents, and only on real overload.
				if (SkipIdentical && num11 >= 0.0 && (num11 > 0.0 || current.LyricsAtRefresh))
				{
					int capFps = current.LyricsWordsFps;
					if (capFps > 0)
					{
						double floor = 1.0 / (double)capFps;
						if (!Scrolling(scene) && CursorMoving())
						{
							floor = 2.0 / (double)capFps;
						}
						num11 = Math.Max(num11, floor);
					}
				}
				if (!current.LyricsAtRefresh)
				{
					rateDivisor = 1;
					calmFrames = 0;
					overloadStreak = 0;
				}
				// Adaptive rate governor: Max asks for the full refresh rate, but
				// presenting faster than a frame can be built reads as lag - every
				// other frame misses its deadline. When the last frame's work ate
				// most of its interval, present on every Nth refresh instead (which
				// also re-enables Prepare's glyph warming below); step back up
				// after a calm stretch.
				if (current.LyricsAtRefresh && num11 >= 0.0 && lastWorkMs > 0.0)
				{
					double periodMs = (double)num7 / (double)frequency * 1000.0;
					double effectiveMs = periodMs * rateDivisor;
					if (lastWorkMs > 0.9 * effectiveMs)
					{
						calmFrames = 0;
						if (++overloadStreak >= 3)
						{
							rateDivisor = Math.Min(4, rateDivisor + 1);
							overloadStreak = 0;
						}
					}
					else if (lastWorkMs < 0.45 * effectiveMs)
					{
						overloadStreak = 0;
						if (++calmFrames >= 45)
						{
							rateDivisor = Math.Max(1, rateDivisor - 1);
							calmFrames = 0;
						}
					}
					else
					{
						overloadStreak = 0;
						calmFrames = 0;
					}
					if (rateDivisor > 1)
					{
						// A floor, never a multiplier: the governor's interval replaces
						// the refresh interval; compounding it on top of other floors
						// is what dropped presents to every 4th/8th refresh.
						double governorInterval = periodMs / 1000.0 * rateDivisor;
						num11 = Math.Max(num11, governorInterval);
					}
				}
				long timestamp2 = Stopwatch.GetTimestamp();
				// Load signal is submit time (frame fetch + render), not wall time
				// to here: Present blocks until vsync and would always look like a
				// full interval of "work". Skipped frames measure to timestamp2.
				double workMs = (double)((state.Skipped ? timestamp2 : workDoneAt) - timestamp) * 1000.0 / (double)frequency;
				lastWorkMs = workMs;
				Timing?.Add(timestamp2, workMs, num9, (num11 < 0.0) ? (-1.0) : (num11 * 1000.0), state.Skipped);
				if (state.Skipped && SkipIdentical)
				{
					double until = MotionIn(scene, scene.Position);
					if (until < 0.0)
					{
						num2 = null;
						continue;
					}
					if (until > 0.001)
					{
						// Wake at the event itself. Waking early made the stage skip every
						// few milliseconds until the window opened, which cost more than
						// the frame it was trying to save.
						num2 = timestamp + (long)(until * (double)frequency);
						continue;
					}
				}
				if (num11 < 0.0)
				{
					num2 = null;
					continue;
				}
				int num12 = ((num11 == 0.0) ? 1 : Math.Max(1, (int)Math.Round(num11 * (double)frequency / (double)num7)));
				num2 = (refresh.HasValue ? (num8 + (num12 - 1) * num7 + num7 / 8) : (timestamp + num12 * num7 - frequency / 2000));
				if (num2.HasValue && num2.Value - timestamp2 > frequency * 3 / 1000)
				{
					// Warm upcoming glyphs whenever there's slack, including at full
					// refresh (Max): Prepare stops at its deadline, so a creation
					// landing here costs the slack, not the next frame's deadline.
					engine.Prepare(scene, width, height, num2.Value - frequency * 1 / 1000);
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

	private ID3D11RenderTargetView Target()
	{
		int index = Math.Clamp((int)(swapChain3?.CurrentBackBufferIndex ?? 0u), 0, targets.Length - 1);
		ID3D11RenderTargetView? target = targets[index];
		if (target == null)
		{
			// A flip chain rotates its back buffers. Asking for the one that is actually
			// current and keeping a view for each means the frame loop no longer creates a
			// texture wrapper and a view thirty times a second.
			using ID3D11Texture2D resource = swapChain.GetBuffer<ID3D11Texture2D>((uint)index);
			target = engine.Device.CreateRenderTargetView(resource);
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

	// The scene only needs the compositor while something on it is actually changing.
	// Between word events the art, the cover glass and the shader clock are all holding
	// still, so the stage can leave them be until the next event is due. Metro is the
	// fussy one: each line opens with a train and a camera that settle for about a second
	// and a half, and the next route starts drawing before its first word is sung.
	private bool Still(LyricsFrame current, double position)
	{
		if (!SkipIdentical || !current.Running || state.Previous != null)
		{
			return false;
		}
		if (current.Scene.Status == LyricsStatus.Loading)
		{
			return false;
		}
		return MotionIn(current.Scene, position) != 0.0;
	}

	// -1 means nothing else is scheduled; 0 means something is moving right now; anything
	// else is the time until the next window of movement.
	private static double MotionIn(LyricsScene scene, double position)
	{
		if (scene.Status == LyricsStatus.Loading)
		{
			return 0.0;
		}
		if (scene.Status != LyricsStatus.Synced || scene.Words.Count == 0)
		{
			return -1.0;
		}
		// These breathe on the shader clock, type character by character, or drift on it,
		// so they never hold.
		if (scene.Style == LyricsStyle.Waveform || scene.Style == LyricsStyle.Stars || scene.Style == LyricsStyle.Terminal || scene.Backdrop == LyricsBackdrop.Aura)
		{
			return 0.0;
		}
		bool metro = scene.Style == LyricsStyle.Metro;
		WordClock clock = new WordClock(scene.Words, position);
		int index = clock.Index;
		double next;
		if (index < 0)
		{
			LyricWord first = scene.Words[0];
			next = (metro ? Window(first.Start - 1.1, 1.9, position) : Window(first.Start - 0.45, 1.65, position));
		}
		else
		{
			LyricWord word = scene.Words[index];
			next = Window(word.Start, (metro ? 0.8 : 0.6), position);
			if (metro)
			{
				// The shot for this line is still easing, and the route after it may start
				// its reveal a third of a second into the line.
				int line = clock.LineOf(index).Start;
				next = Math.Min(next, Window(scene.Words[line].Start, 1.8, position));
			}
			if (index + 1 < scene.Words.Count)
			{
				LyricWord after = scene.Words[index + 1];
				bool pause = after.Start - word.End > 1.8;
				if (metro)
				{
					next = Math.Min(next, (after.Line != word.Line) ? Window(after.Start - 1.7, 2.5, position) : Window(after.Start - 0.8, 1.6, position));
				}
				else
				{
					next = Math.Min(next, Window(after.Start - 0.45, 1.05, position));
				}
				if (pause)
				{
					next = Math.Min(next, Window(word.End + 0.7, 0.4, position));
					if (metro)
					{
						next = Math.Min(next, Window(after.Start - 1.05, 0.45, position));
					}
				}
			}
			else
			{
				next = Math.Min(next, Window(word.End + 0.7, 0.4, position));
			}
		}
		if (double.IsPositiveInfinity(next))
		{
			return -1.0;
		}
		return next;
	}

	private static double Window(double start, double length, double position)
	{
		if (position < start)
		{
			return start - position;
		}
		if (position < start + length)
		{
			return 0.0;
		}
		return double.PositiveInfinity;
	}

	// True while a line change is actually shifting (the first word's landing window,
	// which is also where the Lens cross-fades run). Within-line word shifts keep the
	// pointer-moving halving: over the longer landing they are already a glide at the
	// picked rate, and exempting every word made dense passages present at full rate
	// almost non-stop.
	private static bool Scrolling(LyricsScene scene)
	{
		if (scene.Status != LyricsStatus.Synced || scene.Words.Count == 0)
		{
			return false;
		}
		WordClock wordClock = new WordClock(scene.Words, scene.Position);
		int index = wordClock.Index;
		return index >= 0 && wordClock.SinceStart >= 0.0 && wordClock.SinceStart < WordClock.MoveSeconds
			&& (index == 0 || scene.Words[index].Line != scene.Words[index - 1].Line);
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
		if ((wordClock.Index < 0 && scene.Words.Count > 0 && scene.Words[0].Start - scene.Position < 1.0) || (wordClock.Index >= 0 && wordClock.SinceStart < 0.5))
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
		DropTargets();
		state.Dispose();
		if (frameReady != 0)
		{
			CloseHandle(frameReady);
		}
		swapChain3?.Dispose();
		swapChain.Dispose();
		engine.Dispose();
		timer.Dispose();
		poke.Dispose();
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
}
