using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using Melora.Diagnostics;
using Melora.Media;
using WinRT;
using Windows.AI.MachineLearning;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Melora.Platform;

public sealed class CoverEnlarger : IDisposable
{
	private sealed class HelperProcess : IDisposable
	{
		private sealed class Waitable : WaitHandle
		{
			public Waitable(nint handle)
			{
				base.SafeWaitHandle = new SafeWaitHandle(handle, ownsHandle: true);
			}
		}

		private const uint CreateSuspended = 4u;

		private const uint BelowNormalPriority = 16384u;

		private const uint CreateNoWindow = 134217728u;

		private const int ForceOffFeedback = 128;

		private const uint KillOnJobClose = 8192u;

		private const uint DieOnUnhandledException = 1024u;

		private const int JobObjectExtendedLimitInformation = 9;

		private const uint StillActive = 259u;

		private static readonly Lazy<nint> job = new Lazy<nint>(MakeJob);

		private readonly Waitable process;

		private readonly RegisteredWaitHandle waiting;

		private readonly TaskCompletionSource exited = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

		public Task Exited => exited.Task;

		public uint? ExitCode
		{
			get
			{
				if (!GetExitCodeProcess(process.SafeWaitHandle, out var code) || code == 259)
				{
					return null;
				}
				return code;
			}
		}

		private HelperProcess(nint handle)
		{
			process = new Waitable(handle);
			waiting = ThreadPool.RegisterWaitForSingleObject(process, delegate
			{
				exited.TrySetResult();
			}, null, -1, executeOnlyOnce: true);
		}

		public static HelperProcess? Start(string exe, string[] args)
		{
			StringBuilder stringBuilder = new StringBuilder(Quote(exe));
			foreach (string a in args)
			{
				stringBuilder.Append(' ').Append(Quote(a));
			}
			StartupInfo startupInfo = new StartupInfo
			{
				Size = Marshal.SizeOf<StartupInfo>(),
				Flags = 128
			};
			if (!CreateProcess(exe, stringBuilder, 0, 0, inheritHandles: false, 134234116u, 0, AppContext.BaseDirectory, ref startupInfo, out var processInformation))
			{
				Log.Warn($"cover enlarger: the helper didn't start (error {Marshal.GetLastPInvokeError()})");
				return null;
			}
			try
			{
				if (job.Value != 0 && !AssignProcessToJobObject(job.Value, processInformation.Process))
				{
					Log.Warn($"cover enlarger: the helper not in its job (error {Marshal.GetLastPInvokeError()}); it ends by itself or by Patience");
				}
				ResumeThread(processInformation.Thread);
			}
			finally
			{
				CloseHandle(processInformation.Thread);
			}
			return new HelperProcess(processInformation.Process);
		}

		public async Task EndAsync()
		{
			if (!TerminateProcess(process.SafeWaitHandle, 1u))
			{
				Log.Warn($"cover enlarger: the helper not ended (error {Marshal.GetLastPInvokeError()})");
			}
			try
			{
				await exited.Task.WaitAsync(TimeSpan.FromSeconds(2L));
			}
			catch (TimeoutException)
			{
			}
		}

		public void Dispose()
		{
			waiting.Unregister(null);
			process.Dispose();
		}

		private static nint MakeJob()
		{
			nint num = CreateJobObject(0, null);
			if (num == 0)
			{
				Log.Warn($"cover enlarger: no job for the helpers (error {Marshal.GetLastPInvokeError()})");
				return 0;
			}
			JobLimits info = new JobLimits
			{
				LimitFlags = 9216u
			};
			if (SetInformationJobObject(num, 9, ref info, Marshal.SizeOf<JobLimits>()))
			{
				return num;
			}
			Log.Warn($"cover enlarger: the helpers' job not set (error {Marshal.GetLastPInvokeError()})");
			CloseHandle(num);
			return 0;
		}

		private static string Quote(string a)
		{
			if (a.Length > 0 && a.IndexOfAny(new char[3] { ' ', '\t', '"' }) < 0)
			{
				return a;
			}
			StringBuilder stringBuilder = new StringBuilder("\"");
			int num = 0;
			foreach (char c in a)
			{
				if (c == '\\')
				{
					num++;
					continue;
				}
				stringBuilder.Append('\\', (c == '"') ? (num * 2 + 1) : num).Append(c);
				num = 0;
			}
			return stringBuilder.Append('\\', num * 2).Append('"').ToString();
		}
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct StartupInfo
	{
		public int Size;

		public string? Reserved;

		public string? Desktop;

		public string? Title;

		public int X;

		public int Y;

		public int Width;

		public int Height;

		public int CountCharsX;

		public int CountCharsY;

		public int FillAttribute;

		public int Flags;

		public short ShowWindow;

		public short Reserved2;

		public nint Reserved3;

		public nint StdInput;

		public nint StdOutput;

		public nint StdError;
	}

	private struct ProcessInformation
	{
		public nint Process;

		public nint Thread;

		public int ProcessId;

		public int ThreadId;
	}

	private struct JobLimits
	{
		public long PerProcessUserTimeLimit;

		public long PerJobUserTimeLimit;

		public uint LimitFlags;

		public nuint MinimumWorkingSetSize;

		public nuint MaximumWorkingSetSize;

		public uint ActiveProcessLimit;

		public nuint Affinity;

		public uint PriorityClass;

		public uint SchedulingClass;

		public ulong ReadOperationCount;

		public ulong WriteOperationCount;

		public ulong OtherOperationCount;

		public ulong ReadTransferCount;

		public ulong WriteTransferCount;

		public ulong OtherTransferCount;

		public nuint ProcessMemoryLimit;

		public nuint JobMemoryLimit;

		public nuint PeakProcessMemoryUsed;

		public nuint PeakJobMemoryUsed;
	}

	private struct AdapterDesc1
	{
		public unsafe fixed char Description[128];

		public uint VendorId;

		public uint DeviceId;

		public uint SubSysId;

		public uint Revision;

		public nuint DedicatedVideoMemory;

		public nuint DedicatedSystemMemory;

		public nuint SharedSystemMemory;

		public uint LuidLow;

		public int LuidHigh;

		public uint Flags;
	}

	public static readonly TimeSpan Patience = TimeSpan.FromSeconds(15L);

	public const string HelperFlag = "--enlarge-cover";

	private static readonly Guid ByteAccess = new Guid("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D");

	private static readonly Guid DxgiFactory1 = new Guid("770AAE78-F26F-4DBA-A829-253C83D1B387");

	private static readonly SemaphoreSlim helperTurn = new SemaphoreSlim(1, 1);

	private readonly string modelPath;

	private bool gpu;

	private LearningModel? model;

	private LearningModelSession? session;

	public static string DefaultModel => Path.Combine(AppContext.BaseDirectory, "Assets", "Covers", "realesr-general-x4v3.onnx");

	private static string HelperExe => Path.Combine(AppContext.BaseDirectory, "Melora.exe");

	public string LastRun { get; private set; } = "";

	public int Piece { get; init; } = 200;

	public CoverEnlarger(string? model = null, bool gpu = true)
	{
		modelPath = model ?? DefaultModel;
		this.gpu = gpu;
	}

	public static async Task<byte[]?> EnlargeInHelperAsync(byte[] cover, CancellationToken cancel)
	{
		if (cover.Length == 0 || !File.Exists(HelperExe) || !File.Exists(DefaultModel))
		{
			return null;
		}
		try
		{
			if (!(await helperTurn.WaitAsync(Patience, cancel)))
			{
				return null;
			}
		}
		catch (OperationCanceledException)
		{
			return null;
		}
		string folder = Path.Combine(Path.GetTempPath(), "Melora-x4-" + Guid.NewGuid().ToString("N"));
		try
		{
			Directory.CreateDirectory(folder);
			string input = Path.Combine(folder, "in");
			string output = Path.Combine(folder, "out.jpg");
			string said = Path.Combine(folder, "said.txt");
			await File.WriteAllBytesAsync(input, cover, cancel);
			using HelperProcess helper = HelperProcess.Start(HelperExe, new string[4] { "--enlarge-cover", input, output, said });
			if (helper == null)
			{
				return null;
			}
			try
			{
				await helper.Exited.WaitAsync(Patience, cancel);
			}
			catch (Exception ex2) when (((ex2 is TimeoutException || ex2 is OperationCanceledException) ? 1 : 0) != 0)
			{
				await helper.EndAsync();
				if (!cancel.IsCancellationRequested)
				{
					Log.Warn($"cover enlarger: more than {Patience.TotalSeconds:0} s, stopped; the player's cover stays");
				}
				return null;
			}
			string text = Said(said);
			if (helper.ExitCode == 0 && File.Exists(output))
			{
				Log.Info("cover enlarger: " + text);
				return await File.ReadAllBytesAsync(output, CancellationToken.None);
			}
			Log.Warn("cover enlarger: nothing (exit " + (helper.ExitCode?.ToString(CultureInfo.InvariantCulture) ?? "?") + ")" + ((text.Length > 0) ? (": " + text) : ""));
			return null;
		}
		catch (Exception e)
		{
			Log.Warn("cover enlarger: " + Why(e));
			return null;
		}
		finally
		{
			helperTurn.Release();
			try
			{
				Directory.Delete(folder, recursive: true);
			}
			catch (Exception ex3) when (((ex3 is IOException || ex3 is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}
	}

	private static string Said(string path)
	{
		try
		{
			return string.Join(" / ", File.ReadAllText(path).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return "";
		}
	}

	public static int? Helper(string[] args)
	{
		int at = Array.IndexOf(args, "--enlarge-cover");
		if (at < 0)
		{
			return null;
		}
		if (at + 2 >= args.Length)
		{
			return 2;
		}
		Log.ConsoleOnly = true;
		try
		{
			if (at + 3 < args.Length)
			{
				StreamWriter obj = new StreamWriter(args[at + 3], append: false)
				{
					AutoFlush = true
				};
				Console.SetOut(obj);
				Console.SetError(obj);
			}
			return Task.Run(async delegate
			{
				using CoverEnlarger enlarger = new CoverEnlarger();
				CoverEnlarger coverEnlarger = enlarger;
				byte[] array = await coverEnlarger.EnlargeAsync(await File.ReadAllBytesAsync(args[at + 1]));
				if (array == null)
				{
					return 1;
				}
				await File.WriteAllBytesAsync(args[at + 2], array);
				using Process process = Process.GetCurrentProcess();
				Console.WriteLine($"{enlarger.LastRun}; the helper's peak {process.PeakWorkingSet64 >> 20} MB");
				return 0;
			}).GetAwaiter().GetResult();
		}
		catch (Exception e)
		{
			try
			{
				Console.WriteLine("cover enlarger (helper): " + Why(e));
			}
			catch (Exception)
			{
			}
			return 1;
		}
	}

	public async Task<byte[]?> EnlargeAsync(byte[] cover)
	{
		_ = 1;
		try
		{
			Stopwatch watch = Stopwatch.StartNew();
			bool flag = cover.Length == 0;
			(byte[] Pixels, int W, int H) decodedCover = default((byte[] Pixels, int W, int H));
			if (!flag)
			{
				(byte[], int, int)? tuple = await Decode(cover);
				int num;
				if (tuple.HasValue)
				{
					decodedCover = tuple.GetValueOrDefault();
					num = ((1 == 0) ? 1 : 0);
				}
				else
				{
					num = 1;
				}
				flag = (byte)num != 0;
			}
			if (flag)
			{
				return null;
			}
			(byte[], int, int) tuple2 = decodedCover;
			byte[] item = tuple2.Item1;
			int w = tuple2.Item2;
			int h = tuple2.Item3;
			long decoded = watch.ElapsedMilliseconds;
			bool loaded = session == null;
			LearningModelSession learningModelSession = Session();
			if ((object)learningModelSession == null)
			{
				return null;
			}
			long ready = watch.ElapsedMilliseconds;
			byte[] bgra;
			try
			{
				bgra = Infer(learningModelSession, item, w, h);
			}
			catch (Exception e) when (gpu)
			{
				Log.Warn("cover enlarger: the GPU failed (" + Why(e) + "), the CPU then");
				gpu = false;
				Release();
				LearningModelSession learningModelSession2 = Session();
				if ((object)learningModelSession2 == null)
				{
					return null;
				}
				bgra = Infer(learningModelSession2, item, w, h);
			}
			long inferred = watch.ElapsedMilliseconds;
			byte[] result = await Encode(bgra, w * 4, h * 4);
			LastRun = $"{(gpu ? "GPU" : "CPU")}: {w}×{h} → {w * 4}×{h * 4}, decode {decoded} ms, {(loaded ? "model load" : "model kept")} {ready - decoded} ms, network {inferred - ready} ms, JPEG {watch.ElapsedMilliseconds - inferred} ms";
			return result;
		}
		catch (Exception e2)
		{
			Log.Warn("cover enlarger: " + Why(e2));
			return null;
		}
	}

	public void Release()
	{
		session?.Dispose();
		model?.Dispose();
		session = null;
		model = null;
	}

	public void Dispose()
	{
		Release();
	}

	private LearningModelSession? Session()
	{
		if (session != null)
		{
			return session;
		}
		try
		{
			if ((object)model == null)
			{
				model = LearningModel.LoadFromFilePath(modelPath);
			}
		}
		catch (Exception e)
		{
			Log.Warn("cover enlarger: no model (" + Why(e) + ")");
			return null;
		}
		if (gpu)
		{
			try
			{
				LearningModelDevice learningModelDevice = new LearningModelDevice(LearningModelDeviceKind.DirectXMinPower);
				if (!Software(learningModelDevice.AdapterId))
				{
					session = new LearningModelSession(model, learningModelDevice);
					return session;
				}
				Log.Info("cover enlarger: the only GPU is Microsoft's Basic Render Driver, the CPU then");
				gpu = false;
			}
			catch (Exception e2)
			{
				Log.Info("cover enlarger: no GPU for it (" + Why(e2) + "), the CPU then");
				gpu = false;
			}
		}
		session = new LearningModelSession(model, new LearningModelDevice(LearningModelDeviceKind.Cpu));
		return session;
	}

	private static async Task<(byte[] Pixels, int W, int H)?> Decode(byte[] bytes)
	{
		using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
		await stream.WriteAsync(bytes.AsBuffer());
		stream.Seek(0uL);
		BitmapDecoder bitmapDecoder = await BitmapDecoder.CreateAsync(stream);
		int orientedPixelWidth = (int)bitmapDecoder.OrientedPixelWidth;
		int orientedPixelHeight = (int)bitmapDecoder.OrientedPixelHeight;
		if (!CoverEnlargement.Worth(orientedPixelWidth, orientedPixelHeight))
		{
			return null;
		}
		(int, int) tuple = CoverEnlargement.Input(orientedPixelWidth, orientedPixelHeight);
		int iw = tuple.Item1;
		int ih = tuple.Item2;
		BitmapTransform transform = new BitmapTransform
		{
			ScaledWidth = (uint)iw,
			ScaledHeight = (uint)ih,
			InterpolationMode = BitmapInterpolationMode.Fant
		};
		return ((await bitmapDecoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, transform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.ColorManageToSRgb)).DetachPixelData(), iw, ih);
	}

	private unsafe byte[] Infer(LearningModelSession s, byte[] pixels, int w, int h)
	{
		int num = w * 4;
		byte[] array = new byte[num * h * 4 * 4];
		byte* ptr = default(byte*);
		uint num9 = default(uint);
		foreach (CoverEnlargement.Part item3 in CoverEnlargement.Parts(w, h, Piece))
		{
			int num2 = item3.ReadW * item3.ReadH;
			float[] array2 = new float[3 * num2];
			for (int i = 0; i < item3.ReadH; i++)
			{
				int num3 = ((item3.ReadY + i) * w + item3.ReadX) * 4;
				int num4 = i * item3.ReadW;
				int num5 = 0;
				while (num5 < item3.ReadW)
				{
					array2[num4] = (float)(int)pixels[num3 + 2] / 255f;
					array2[num2 + num4] = (float)(int)pixels[num3 + 1] / 255f;
					array2[2 * num2 + num4] = (float)(int)pixels[num3] / 255f;
					num5++;
					num3 += 4;
					num4++;
				}
			}
			int num6 = item3.ReadW * 4;
			int num7 = item3.ReadH * 4;
			int num8 = num6 * num7;
			using TensorFloat value = TensorFloat.CreateFromShapeArrayAndDataArray(new long[4] { 1L, 3L, item3.ReadH, item3.ReadW }, array2);
			using TensorFloat tensorFloat = TensorFloat.Create(new global::_003C_003Ez__ReadOnlyArray<long>(new long[4] { 1L, 3L, num7, num6 }));
			LearningModelBinding learningModelBinding = new LearningModelBinding(s);
			learningModelBinding.Bind("input", value);
			learningModelBinding.Bind("output", tensorFloat);
			LearningModelEvaluationResult learningModelEvaluationResult = s.Evaluate(learningModelBinding, "");
			if (!learningModelEvaluationResult.Succeeded)
			{
				throw new InvalidOperationException($"evaluation failed (0x{learningModelEvaluationResult.ErrorStatus:X8})");
			}
			nint thisPtr = ((IWinRTObject)tensorFloat.CreateReference()).NativeObject.ThisPtr;
			Guid iid = ByteAccess;
			Marshal.ThrowExceptionForHR(Marshal.QueryInterface(thisPtr, in iid, out var ppv));
			try
			{
				Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, byte**, uint*, int>)(*(IntPtr*)((nint)(*(IntPtr*)ppv) + (nint)3 * (nint)sizeof(void*))))(ppv, &ptr, &num9));
				if (ptr == null || num9 < (long)num8 * 3L * 4)
				{
					throw new InvalidOperationException("short answer");
				}
				float* ptr2 = (float*)ptr;
				(int X, int Y) skip = item3.Skip;
				int item = skip.X;
				int item2 = skip.Y;
				for (int j = 0; j < item3.H * 4; j++)
				{
					int num10 = (item2 + j) * num6 + item;
					int num11 = ((item3.Y * 4 + j) * num + item3.X * 4) * 4;
					int num12 = 0;
					while (num12 < item3.W * 4)
					{
						array[num11] = Byte(ptr2[2 * num8 + num10]);
						array[num11 + 1] = Byte(ptr2[num8 + num10]);
						array[num11 + 2] = Byte(ptr2[num10]);
						array[num11 + 3] = byte.MaxValue;
						num12++;
						num10++;
						num11 += 4;
					}
				}
			}
			finally
			{
				Marshal.Release(ppv);
			}
			learningModelBinding.Clear();
		}
		return array;
	}

	private unsafe static bool Software(DisplayAdapterId id)
	{
		Guid iid = DxgiFactory1;
		if (CreateDXGIFactory1(in iid, out var factory) < 0 || factory == 0)
		{
			return false;
		}
		try
		{
			delegate* unmanaged[Stdcall]<nint, uint, nint*, int> delegate_002A = (delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)(*(IntPtr*)((nint)(*(IntPtr*)factory) + (nint)12 * (nint)sizeof(void*)));
			nint num2 = default(nint);
			AdapterDesc1 adapterDesc = default(AdapterDesc1);
			for (uint num = 0u; delegate_002A(factory, num, &num2) >= 0; num++)
			{
				try
				{
					if (((delegate* unmanaged[Stdcall]<nint, AdapterDesc1*, int>)(*(IntPtr*)((nint)(*(IntPtr*)num2) + (nint)10 * (nint)sizeof(void*))))(num2, &adapterDesc) < 0 || adapterDesc.LuidLow != id.LowPart || adapterDesc.LuidHigh != id.HighPart)
					{
						continue;
					}
					return (adapterDesc.Flags & 2) != 0 || (adapterDesc.VendorId == 5140 && adapterDesc.DeviceId == 140);
				}
				finally
				{
					Marshal.Release(num2);
				}
			}
			return false;
		}
		finally
		{
			Marshal.Release(factory);
		}
	}

	private static string Why(Exception e)
	{
		return $"{e.GetType().Name} 0x{e.HResult:X8}: {e.Message.Trim()}";
	}

	private static byte Byte(float v)
	{
		if (!(v <= 0f))
		{
			if (!(v >= 1f))
			{
				return (byte)(v * 255f + 0.5f);
			}
			return byte.MaxValue;
		}
		return 0;
	}

	public static async Task<byte[]> Encode(byte[] bgra, int w, int h, Guid? encoderId = null)
	{
		using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
		Guid guid = encoderId ?? BitmapEncoder.JpegEncoderId;
		BitmapPropertySet bitmapPropertySet = ((guid == BitmapEncoder.JpegEncoderId) ? new BitmapPropertySet { ["ImageQuality"] = new BitmapTypedValue(0.92f, PropertyType.Single) } : null);
		BitmapEncoder bitmapEncoder = ((!(bitmapPropertySet != null)) ? (await BitmapEncoder.CreateAsync(guid, stream)) : (await BitmapEncoder.CreateAsync(guid, stream, bitmapPropertySet)));
		bitmapEncoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, (uint)w, (uint)h, 96.0, 96.0, bgra);
		await bitmapEncoder.FlushAsync();
		byte[] bytes = new byte[stream.Size];
		stream.Seek(0uL);
		await stream.ReadAsync(bytes.AsBuffer(), (uint)bytes.Length, InputStreamOptions.None);
		return bytes;
	}

	[DllImport("dxgi.dll")]
	private static extern int CreateDXGIFactory1(in Guid iid, out nint factory);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateProcessW", SetLastError = true)]
	private static extern bool CreateProcess(string application, StringBuilder commandLine, nint processAttributes, nint threadAttributes, bool inheritHandles, uint creationFlags, nint environment, string currentDirectory, ref StartupInfo startupInfo, out ProcessInformation processInformation);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateJobObjectW", SetLastError = true)]
	private static extern nint CreateJobObject(nint attributes, string? name);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool SetInformationJobObject(nint job, int infoClass, ref JobLimits info, int length);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool AssignProcessToJobObject(nint job, nint process);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern uint ResumeThread(nint thread);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(nint handle);

	[DllImport("kernel32.dll")]
	private static extern bool GetExitCodeProcess(SafeWaitHandle process, out uint code);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool TerminateProcess(SafeWaitHandle process, uint code);
}
