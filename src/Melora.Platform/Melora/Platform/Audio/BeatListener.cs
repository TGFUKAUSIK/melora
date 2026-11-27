using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;
using Melora.Glow;
using Melora.Live;

namespace Melora.Platform.Audio;

public sealed class BeatListener : IDisposable
{
	private sealed class StopFlag : IDisposable
	{
		private readonly ManualResetEvent signal = new ManualResetEvent(initialState: false);

		private readonly object sync = new object();

		private bool disposed;

		public volatile bool Set;

		public WaitHandle Handle => signal;

		public void Raise()
		{
			lock (sync)
			{
				Set = true;
				if (!disposed)
				{
					signal.Set();
				}
			}
		}

		public void Dispose()
		{
			lock (sync)
			{
				disposed = true;
				signal.Dispose();
			}
		}
	}

	private sealed class Session(StopFlag stop)
	{
		public readonly StopFlag stop = stop;

		public readonly AutoResetEvent Ready = new AutoResetEvent(initialState: false);

		public volatile bool Reopen;

		public volatile bool WholeOutput;

		public IMMDeviceEnumerator? Enumerator;

		public DefaultOutputSink? Sink;

		public WaitHandle[] Waits => new WaitHandle[2] { Ready, stop.Handle };
	}

	private enum Ended
	{
		Stopped,
		Failed,
		Reopen
	}

	private sealed class DefaultOutputSink(Session s) : IMMNotificationClient
	{
		public int OnDeviceStateChanged(string deviceId, uint newState)
		{
			return 0;
		}

		public int OnDeviceAdded(string deviceId)
		{
			return 0;
		}

		public int OnDeviceRemoved(string deviceId)
		{
			return 0;
		}

		public int OnDefaultDeviceChanged(EDataFlow flow, ERole role, string? defaultDeviceId)
		{
			if (flow == EDataFlow.eRender && role == ERole.eMultimedia && s.WholeOutput)
			{
				s.Reopen = true;
				try
				{
					s.Ready.Set();
				}
				catch (ObjectDisposedException)
				{
				}
			}
			return 0;
		}

		public int OnPropertyValueChanged(string deviceId, PropertyKey key)
		{
			return 0;
		}
	}

	private readonly record struct Format(int Rate, int Channels, int Bits, bool Float);

	private struct ActivationParams
	{
		public int Type;

		public uint TargetProcessId;

		public int Mode;
	}

	[StructLayout(LayoutKind.Explicit, Size = 24)]
	private struct PropVariantBlob
	{
		[FieldOffset(0)]
		public ushort vt;

		[FieldOffset(8)]
		public uint cbSize;

		[FieldOffset(16)]
		public nint pBlobData;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 2)]
	private struct WaveFormatEx
	{
		public ushort wFormatTag;

		public ushort nChannels;

		public uint nSamplesPerSec;

		public uint nAvgBytesPerSec;

		public ushort nBlockAlign;

		public ushort wBitsPerSample;

		public ushort cbSize;
	}

	[ClassInterface(ClassInterfaceType.None)]
	private sealed class Completion : IActivateAudioInterfaceCompletionHandler, IAgileObject
	{
		public readonly ManualResetEventSlim Finished = new ManualResetEventSlim();

		public int ActivateCompleted(IActivateAudioInterfaceAsyncOperation operation)
		{
			Finished.Set();
			return 0;
		}
	}

	private Thread? thread;

	private StopFlag? flag;

	private volatile bool reportedDeaf;

	private readonly System.Threading.Lock gate = new System.Threading.Lock();

	private readonly object levelsGate = new object();

	private LiveLevels heard;

	private const uint LOOPBACK = 131072u;

	private const uint EVENTCALLBACK = 262144u;

	private const uint AUTOCONVERTPCM = 2147483648u;

	public static bool ProcessLoopbackSupported { get; } = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 20348);

	public bool Running => thread != null;

	public string Listening { get; private set; } = "";

	public LiveLevels Levels
	{
		get
		{
			lock (levelsGate)
			{
				return heard;
			}
		}
	}

	public event Action<double>? Beat;

	public event Action<bool>? DeafChanged;

	private void Publish(LiveLevels levels)
	{
		lock (levelsGate)
		{
			heard = levels;
		}
	}

	public void Start(string? aumid, string? app)
	{
		using (gate.EnterScope())
		{
			if (thread == null)
			{
				uint pid = ((ProcessLoopbackSupported && (aumid != null || app != null)) ? PlayerProcess.Find(aumid, app) : 0u);
				StopFlag f = (flag = new StopFlag());
				thread = new Thread((ThreadStart)delegate
				{
					Run(pid, app, f);
				})
				{
					IsBackground = true,
					Name = "Melora beat"
				};
				thread.SetApartmentState(ApartmentState.MTA);
				thread.Start();
			}
		}
	}

	public void Stop()
	{
		Thread thread;
		using (gate.EnterScope())
		{
			thread = this.thread;
			this.thread = null;
			flag?.Raise();
			flag = null;
		}
		thread?.Join(2000);
		Publish(default(LiveLevels));
		if (reportedDeaf)
		{
			reportedDeaf = false;
			this.DeafChanged?.Invoke(obj: false);
		}
	}

	public void Dispose()
	{
		Stop();
	}

	private void Run(uint pid, string? app, StopFlag f)
	{
		Session session = new Session(f);
		try
		{
			int num = 0;
			while (!f.Set)
			{
				session.Reopen = false;
				var (ended, flag) = Capture(pid, app, session);
				if (ended == Ended.Stopped || f.Set)
				{
					break;
				}
				if (reportedDeaf)
				{
					reportedDeaf = false;
					this.DeafChanged?.Invoke(obj: false);
				}
				if (flag || ended == Ended.Reopen)
				{
					num = 0;
				}
				if (ended == Ended.Failed)
				{
					if (++num >= 5)
					{
						Log.Warn("beat: the sound could not be opened again after 5 tries; not listening");
						break;
					}
					f.Handle.WaitOne(1000);
				}
			}
		}
		catch (Exception e)
		{
			Log.Error("beat: the capture thread stopped", e);
		}
		finally
		{
			if (session.Sink != null && session.Enumerator != null)
			{
				try
				{
					session.Enumerator.UnregisterEndpointNotificationCallback(session.Sink);
				}
				catch (Exception)
				{
				}
			}
			ComUtil.Release(session.Enumerator);
			session.Ready.Dispose();
			f.Dispose();
		}
	}

	private (Ended ended, bool heard) Capture(uint pid, string? app, Session s)
	{
		IAudioClient client = null;
		IAudioCaptureClient audioCaptureClient = null;
		bool item = false;
		StopFlag stop = s.stop;
		try
		{
			s.WholeOutput = false;
			if (pid != 0 && OpenProcessLoopback(pid, out client, out Format format))
			{
				Listening = $"{app}, process {pid} and its children";
			}
			else
			{
				WatchDefaultOutput(s);
				if (!OpenWholeOutput(out client, out format))
				{
					Log.Warn("beat: no sound to listen to");
					return (ended: Ended.Failed, heard: false);
				}
				Listening = "the whole output";
				s.WholeOutput = true;
			}
			if (stop.Set)
			{
				return (ended: Ended.Stopped, heard: false);
			}
			Log.Info($"beat: listening to {Listening} ({format.Rate} Hz, {format.Channels} ch, {(format.Float ? "float" : $"{format.Bits}-bit")})");
			Check(client.SetEventHandle(s.Ready.SafeWaitHandle.DangerousGetHandle()), "SetEventHandle");
			Check(client.GetService(typeof(IAudioCaptureClient).GUID, out object service), "GetService");
			audioCaptureClient = (IAudioCaptureClient)service;
			BeatDetector beatDetector = new BeatDetector(format.Rate);
			Stopwatch stopwatch = Stopwatch.StartNew();
			float[] array = new float[4096];
			WaitHandle[] waits = s.Waits;
			Check(client.Start(), "Start");
			try
			{
				while (!stop.Set)
				{
					WaitHandle.WaitAny(waits, 500);
					if (stop.Set)
					{
						break;
					}
					double totalSeconds = stopwatch.Elapsed.TotalSeconds;
					int num;
					uint frames;
					while ((num = audioCaptureClient.GetNextPacketSize(out frames)) >= 0 && frames != 0)
					{
						num = audioCaptureClient.GetBuffer(out var data, out var frames2, out var flags, out var _, out var _);
						if (num < 0)
						{
							break;
						}
						item = true;
						int num2 = (int)frames2 * format.Channels;
						if (array.Length < num2)
						{
							array = new float[num2];
						}
						if ((flags & 2) != 0 || data == 0)
						{
							Array.Clear(array, 0, num2);
						}
						else
						{
							Convert(data, num2, format, array);
						}
						audioCaptureClient.ReleaseBuffer(frames2);
						double? num3 = beatDetector.Process(array.AsSpan(0, num2), format.Channels, totalSeconds);
						if (num3.HasValue)
						{
							double valueOrDefault = num3.GetValueOrDefault();
							this.Beat?.Invoke(valueOrDefault);
						}
						Publish(beatDetector.Levels);
					}
					if (num < 0)
					{
						Log.Warn($"beat: the sound stream ended (0x{num:X8}); opening it again");
						return (ended: Ended.Failed, heard: item);
					}
					if (s.Reopen)
					{
						Log.Info("beat: the default output changed; listening to the new one");
						return (ended: Ended.Reopen, heard: item);
					}
					(string, bool?)? tuple = beatDetector.Note(totalSeconds);
					if (!tuple.HasValue)
					{
						continue;
					}
					(string, bool?) valueOrDefault2 = tuple.GetValueOrDefault();
					bool? item2 = valueOrDefault2.Item2;
					if (item2.HasValue)
					{
						bool valueOrDefault3 = item2 == true;
						if (!stop.Set)
						{
							reportedDeaf = valueOrDefault3;
							Log.Info("beat: " + valueOrDefault2.Item1);
							this.DeafChanged?.Invoke(valueOrDefault3);
						}
					}
				}
			}
			finally
			{
				client.Stop();
			}
			return (ended: Ended.Stopped, heard: item);
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			Log.Warn("beat: listening stopped: " + ex.Message);
			return (ended: Ended.Failed, heard: item);
		}
		finally
		{
			if (audioCaptureClient != null)
			{
				Marshal.ReleaseComObject(audioCaptureClient);
			}
			if (client != null)
			{
				Marshal.ReleaseComObject(client);
			}
		}
	}

	private static void WatchDefaultOutput(Session s)
	{
		if (s.Sink != null)
		{
			return;
		}
		try
		{
			if (s.Enumerator == null)
			{
				s.Enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorClass();
			}
			DefaultOutputSink defaultOutputSink = new DefaultOutputSink(s);
			int num = s.Enumerator.RegisterEndpointNotificationCallback(defaultOutputSink);
			if (num < 0)
			{
				Log.Warn($"beat: no word of output changes (0x{num:X8})");
			}
			else
			{
				s.Sink = defaultOutputSink;
			}
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException) ? 1 : 0) != 0)
		{
			Log.Warn("beat: no word of output changes: " + ex.Message);
		}
	}

	private unsafe static void Convert(nint data, int count, Format f, float[] into)
	{
		if (f.Float && f.Bits == 32)
		{
			Marshal.Copy(data, into, 0, count);
		}
		else if (f.Bits == 16)
		{
			for (int i = 0; i < count; i++)
			{
				into[i] = (float)(*(short*)(data + (nint)i * (nint)2)) / 32768f;
			}
		}
		else if (f.Bits == 32)
		{
			for (int j = 0; j < count; j++)
			{
				into[j] = (float)(*(int*)(data + (nint)j * (nint)4)) / 2.1474836E+09f;
			}
		}
		else if (f.Bits == 24)
		{
			for (int k = 0; k < count; k++)
			{
				into[k] = (float)((*(byte*)(data + k * 3) << 8) | (*(byte*)(data + (k * 3 + 1)) << 16) | (*(byte*)(data + (k * 3 + 2)) << 24)) / 2.1474836E+09f;
			}
		}
		else
		{
			Array.Clear(into, 0, count);
		}
	}

	private static void Check(int hr, string what)
	{
		if (hr < 0)
		{
			throw new COMException($"{what} failed (0x{hr:X8})", hr);
		}
	}

	private static bool OpenWholeOutput(out IAudioClient client, out Format format)
	{
		client = null;
		format = default(Format);
		IMMDeviceEnumerator iMMDeviceEnumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorClass();
		try
		{
			if (iMMDeviceEnumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out IMMDevice device) < 0)
			{
				return false;
			}
			try
			{
				if (device.Activate(typeof(IAudioClient).GUID, 23u, 0, out object instance) < 0)
				{
					return false;
				}
				client = (IAudioClient)instance;
				Check(client.GetMixFormat(out var format2), "GetMixFormat");
				try
				{
					format = Read(format2);
					Check(client.Initialize(0, 393216u, 200000L, 0L, format2, 0), "Initialize");
				}
				finally
				{
					Marshal.FreeCoTaskMem(format2);
				}
				return true;
			}
			finally
			{
				ComUtil.Release(device);
			}
		}
		catch (COMException ex)
		{
			Log.Warn("beat: whole output: " + ex.Message);
			return false;
		}
		finally
		{
			ComUtil.Release(iMMDeviceEnumerator);
		}
	}

	private unsafe static Format Read(nint waveFormat)
	{
		bool flag = ((WaveFormatEx*)waveFormat)->wFormatTag == 3;
		if (((WaveFormatEx*)waveFormat)->wFormatTag == 65534 && ((WaveFormatEx*)waveFormat)->cbSize >= 22)
		{
			flag = *(Guid*)(waveFormat + 24) == new Guid("00000003-0000-0010-8000-00aa00389b71");
		}
		return new Format((int)((WaveFormatEx*)waveFormat)->nSamplesPerSec, ((WaveFormatEx*)waveFormat)->nChannels, ((WaveFormatEx*)waveFormat)->wBitsPerSample, flag);
	}

	private unsafe static bool OpenProcessLoopback(uint pid, out IAudioClient client, out Format format)
	{
		client = null;
		format = new Format(48000, 2, 32, Float: true);
		ActivationParams activationParams = new ActivationParams
		{
			Type = 1,
			TargetProcessId = pid,
			Mode = 0
		};
		PropVariantBlob propVariantBlob = new PropVariantBlob
		{
			vt = 65,
			cbSize = (uint)sizeof(ActivationParams),
			pBlobData = (nint)(&activationParams)
		};
		Completion completion = new Completion();
		try
		{
			int num = ActivateAudioInterfaceAsync("VAD\\Process_Loopback", typeof(IAudioClient).GUID, (nint)(&propVariantBlob), completion, out IActivateAudioInterfaceAsyncOperation operation);
			if (num < 0)
			{
				Log.Warn($"beat: process loopback refused (0x{num:X8})");
				return false;
			}
			if (!completion.Finished.Wait(3000))
			{
				Log.Warn("beat: process loopback never answered");
				return false;
			}
			Check(operation.GetActivateResult(out int result, out object activated), "GetActivateResult");
			Check(result, "process loopback");
			client = (IAudioClient)activated;
			WaveFormatEx waveFormatEx = new WaveFormatEx
			{
				wFormatTag = 3,
				nChannels = 2,
				nSamplesPerSec = 48000u,
				wBitsPerSample = 32,
				nBlockAlign = 8,
				nAvgBytesPerSec = 384000u
			};
			num = client.Initialize(0, 2147876864u, 200000L, 0L, (nint)(&waveFormatEx), 0);
			if (num < 0)
			{
				waveFormatEx = new WaveFormatEx
				{
					wFormatTag = 1,
					nChannels = 2,
					nSamplesPerSec = 44100u,
					wBitsPerSample = 16,
					nBlockAlign = 4,
					nAvgBytesPerSec = 176400u
				};
				Check(client.Initialize(0, 2147876864u, 200000L, 0L, (nint)(&waveFormatEx), 0), "Initialize");
				format = new Format(44100, 2, 16, Float: false);
			}
			return true;
		}
		catch (COMException ex)
		{
			Log.Warn("beat: process loopback: " + ex.Message);
			if (client != null)
			{
				Marshal.ReleaseComObject(client);
			}
			client = null;
			return false;
		}
	}

	[DllImport("Mmdevapi.dll", ExactSpelling = true)]
	private static extern int ActivateAudioInterfaceAsync([MarshalAs(UnmanagedType.LPWStr)] string deviceInterfacePath, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, nint activationParams, IActivateAudioInterfaceCompletionHandler completionHandler, out IActivateAudioInterfaceAsyncOperation operation);
}
