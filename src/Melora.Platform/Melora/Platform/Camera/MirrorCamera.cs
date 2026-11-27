using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Mirror;
using WinRT;
using Windows.Devices.Enumeration;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.Devices;
using Windows.Media.MediaProperties;

namespace Melora.Platform.Camera;

public sealed class MirrorCamera : IDisposable
{
	private static readonly Guid ByteAccess = new Guid("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D");

	private MediaCapture? capture;

	private MediaFrameReader? reader;

	private readonly object gate = new object();

	private MediaFrameReference? latest;

	private bool told;

	private bool closed;

	private Action? frameReady;

	private Action<MirrorTrouble, string>? lost;

	private (MirrorTrouble Trouble, string Why)? earlyLoss;

	private MirrorCamera()
	{
	}

	public void Begin(Action ready, Action<MirrorTrouble, string> gone)
	{
		bool flag;
		(MirrorTrouble, string)? tuple;
		lock (gate)
		{
			if (closed)
			{
				return;
			}
			frameReady = ready;
			lost = gone;
			flag = latest != null && !told;
			if (flag)
			{
				told = true;
			}
			tuple = earlyLoss;
			earlyLoss = null;
		}
		if (flag)
		{
			ready();
		}
		if (tuple.HasValue)
		{
			(MirrorTrouble, string) valueOrDefault = tuple.GetValueOrDefault();
			gone(valueOrDefault.Item1, valueOrDefault.Item2);
		}
	}

	public void Quiet()
	{
		lock (gate)
		{
			frameReady = null;
			lost = null;
		}
	}

	public static async Task<CameraOpening> OpenAsync(int circlePx)
	{
		(MediaFrameSourceGroup, MediaFrameSourceInfo)? tuple;
		try
		{
			tuple = await FindAsync();
		}
		catch (Exception ex)
		{
			return new CameraOpening(null, CameraErrors.Classify((uint)ex.HResult, starting: true), Describe(ex));
		}
		(MediaFrameSourceGroup Group, MediaFrameSourceInfo Info) f;
		string name;
		MirrorTrouble? trouble;
		string why;
		bool flag;
		if (tuple.HasValue)
		{
			f = tuple.GetValueOrDefault();
			name = f.Info.DeviceInformation?.Name ?? f.Group.DisplayName;
			MirrorCamera exclusive = new MirrorCamera();
			(trouble, why) = await exclusive.TryAsync(f.Group, f.Info, MediaCaptureSharingMode.ExclusiveControl, circlePx);
			if (!trouble.HasValue)
			{
				return new CameraOpening(exclusive, MirrorTrouble.Denied, name + ": " + why);
			}
			await exclusive.CloseAsync();
			if (trouble.HasValue)
			{
				MirrorTrouble valueOrDefault = trouble.GetValueOrDefault();
				if ((uint)valueOrDefault <= 1u)
				{
					flag = true;
					goto IL_026a;
				}
			}
			flag = false;
			goto IL_026a;
		}
		return new CameraOpening(null, MirrorTrouble.NoCamera, "no camera with a colour picture");
		IL_026a:
		if (flag)
		{
			return new CameraOpening(null, trouble.Value, name + ": " + why);
		}
		MirrorCamera shared = new MirrorCamera();
		var (trouble2, why2) = await shared.TryAsync(f.Group, f.Info, MediaCaptureSharingMode.SharedReadOnly, circlePx);
		if (!trouble2.HasValue)
		{
			return new CameraOpening(shared, MirrorTrouble.Denied, $"{name}, shared (exclusive: {why}): {why2}");
		}
		await shared.CloseAsync();
		return new CameraOpening(null, trouble2.Value, $"{name}: {why}; shared: {why2}");
	}

	private static async Task<(MediaFrameSourceGroup, MediaFrameSourceInfo)?> FindAsync()
	{
		(MediaFrameSourceGroup, MediaFrameSourceInfo)? best = null;
		int bestScore = int.MaxValue;
		foreach (MediaFrameSourceGroup item in await MediaFrameSourceGroup.FindAllAsync())
		{
			foreach (MediaFrameSourceInfo sourceInfo in item.SourceInfos)
			{
				if (sourceInfo.SourceKind != MediaFrameSourceKind.Color)
				{
					continue;
				}
				MediaStreamType mediaStreamType = sourceInfo.MediaStreamType;
				if ((uint)mediaStreamType <= 1u)
				{
					int num;
					switch (sourceInfo.DeviceInformation?.EnclosureLocation?.Panel)
					{
					case Panel.Front:
						num = 0;
						break;
					case null:
					case Panel.Unknown:
						num = 1;
						break;
					default:
						num = 2;
						break;
					}
					int num2 = num * 2 + ((sourceInfo.MediaStreamType != MediaStreamType.VideoPreview) ? 1 : 0);
					if (num2 < bestScore)
					{
						num = num2;
						(MediaFrameSourceGroup, MediaFrameSourceInfo)? tuple = (item, sourceInfo);
						best = tuple;
						bestScore = num;
					}
				}
			}
		}
		return best;
	}

	private async Task<(MirrorTrouble? Trouble, string Why)> TryAsync(MediaFrameSourceGroup group, MediaFrameSourceInfo info, MediaCaptureSharingMode mode, int circlePx)
	{
		_ = 3;
		try
		{
			capture = new MediaCapture();
			capture.Failed += CaptureFailed;
			capture.CameraStreamStateChanged += StreamStateChanged;
			await capture.InitializeAsync(new MediaCaptureInitializationSettings
			{
				SourceGroup = group,
				SharingMode = mode,
				StreamingCaptureMode = StreamingCaptureMode.Video,
				MemoryPreference = MediaCaptureMemoryPreference.Cpu
			});
			if (!capture.FrameSources.TryGetValue(info.Id, out var source))
			{
				return (Trouble: MirrorTrouble.NoCamera, Why: "its colour stream is gone");
			}
			if (mode == MediaCaptureSharingMode.ExclusiveControl)
			{
				await PickFormat(source, circlePx);
			}
			MediaFrameFormat currentFormat = source.CurrentFormat;
			int cw = (int)(currentFormat?.VideoFormat?.Width).GetValueOrDefault();
			int ch = (int)(currentFormat?.VideoFormat?.Height).GetValueOrDefault();
			(int, int) tuple = CameraFormats.OutputSize(cw, ch, circlePx);
			int w = tuple.Item1;
			int h = tuple.Item2;
			string format = $"{currentFormat?.Subtype} {cw}×{ch} @ {Fps(currentFormat):0.#} fps";
			MediaFrameReaderStartStatus mediaFrameReaderStartStatus = await StartReader(source, new BitmapSize
			{
				Width = (uint)w,
				Height = (uint)h
			});
			if (mediaFrameReaderStartStatus == MediaFrameReaderStartStatus.OutputFormatNotSupported)
			{
				int num = cw;
				h = ch;
				w = num;
				mediaFrameReaderStartStatus = await StartReader(source, null);
			}
			(MirrorTrouble?, string) result;
			switch (mediaFrameReaderStartStatus)
			{
			case MediaFrameReaderStartStatus.Success:
				result = (null, $"{format} → BGRA {w}×{h}");
				break;
			case MediaFrameReaderStartStatus.DeviceNotAvailable:
			case MediaFrameReaderStartStatus.ExclusiveControlNotAvailable:
				result = (MirrorTrouble.Busy, $"{mediaFrameReaderStartStatus}, {format}");
				break;
			default:
				result = (MirrorTrouble.Failed, $"{mediaFrameReaderStartStatus}, {format}");
				break;
			}
			return result;
		}
		catch (Exception ex)
		{
			return (Trouble: CameraErrors.Classify((uint)ex.HResult, starting: true), Why: Describe(ex));
		}
	}

	private async Task<MediaFrameReaderStartStatus> StartReader(MediaFrameSource source, BitmapSize? size)
	{
		if (reader != null)
		{
			reader.FrameArrived -= Arrived;
			reader.Dispose();
			reader = null;
		}
		MediaFrameReader mediaFrameReader;
		if (size.HasValue)
		{
			BitmapSize valueOrDefault = size.GetValueOrDefault();
			mediaFrameReader = await capture.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Bgra8, valueOrDefault);
		}
		else
		{
			mediaFrameReader = await capture.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Bgra8);
		}
		reader = mediaFrameReader;
		reader.AcquisitionMode = MediaFrameReaderAcquisitionMode.Realtime;
		reader.FrameArrived += Arrived;
		return await reader.StartAsync();
	}

	private static async Task PickFormat(MediaFrameSource source, int circlePx)
	{
		List<MediaFrameFormat> list = source.SupportedFormats.Where((MediaFrameFormat f) => f.VideoFormat != null).ToList();
		int num = CameraFormats.Pick(list.Select((MediaFrameFormat f) => new CameraFormat((int)f.VideoFormat.Width, (int)f.VideoFormat.Height, f.Subtype ?? "", Fps(f))).ToList(), circlePx);
		if (num < 0)
		{
			return;
		}
		try
		{
			await source.SetFormatAsync(list[num]);
		}
		catch (Exception e)
		{
			Log.Info("mirror: the camera kept its format (" + Describe(e) + ")");
		}
	}

	private static double Fps(MediaFrameFormat? f)
	{
		MediaRatio mediaRatio = f?.FrameRate;
		if ((object)mediaRatio == null || mediaRatio.Denominator == 0)
		{
			return 0.0;
		}
		return (double)mediaRatio.Numerator / (double)mediaRatio.Denominator;
	}

	private static string Describe(Exception e)
	{
		return $"{e.GetType().Name} 0x{e.HResult:X8}: {e.Message.Trim()}";
	}

	private void Arrived(MediaFrameReader sender, MediaFrameArrivedEventArgs args)
	{
		MediaFrameReference mediaFrameReference = sender.TryAcquireLatestFrame();
		if (mediaFrameReference == null)
		{
			return;
		}
		Action action = null;
		MediaFrameReference mediaFrameReference2;
		lock (gate)
		{
			if (closed)
			{
				mediaFrameReference2 = mediaFrameReference;
			}
			else
			{
				mediaFrameReference2 = latest;
				latest = mediaFrameReference;
				if (!told && frameReady != null)
				{
					told = true;
					action = frameReady;
				}
			}
		}
		mediaFrameReference2?.Dispose();
		action?.Invoke();
	}

	public unsafe bool TakeFrame(CameraFrameSink sink)
	{
		MediaFrameReference mediaFrameReference;
		lock (gate)
		{
			mediaFrameReference = latest;
			latest = null;
			told = false;
		}
		if (mediaFrameReference == null)
		{
			return false;
		}
		bool result;
		try
		{
			using SoftwareBitmap softwareBitmap = mediaFrameReference.VideoMediaFrame?.SoftwareBitmap;
			if (softwareBitmap == null || softwareBitmap.BitmapPixelFormat != BitmapPixelFormat.Bgra8)
			{
				result = false;
			}
			else
			{
				using BitmapBuffer bitmapBuffer = softwareBitmap.LockBuffer(BitmapBufferAccessMode.Read);
				BitmapPlaneDescription planeDescription = bitmapBuffer.GetPlaneDescription(0);
				using IMemoryBufferReference memoryBufferReference = bitmapBuffer.CreateReference();
				nint thisPtr = ((IWinRTObject)memoryBufferReference).NativeObject.ThisPtr;
				Guid iid = ByteAccess;
				Marshal.ThrowExceptionForHR(Marshal.QueryInterface(thisPtr, in iid, out var ppv));
				try
				{
					byte* ptr = default(byte*);
					uint num = default(uint);
					Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, byte**, uint*, int>)(*(IntPtr*)((nint)(*(IntPtr*)ppv) + (nint)3 * (nint)sizeof(void*))))(ppv, &ptr, &num));
					if (ptr == null || planeDescription.Width <= 0 || planeDescription.Height <= 0 || planeDescription.StartIndex + (long)planeDescription.Stride * (long)planeDescription.Height > num)
					{
						result = false;
					}
					else
					{
						sink((nint)(ptr + planeDescription.StartIndex), planeDescription.Width, planeDescription.Height, planeDescription.Stride);
						result = true;
					}
				}
				finally
				{
					Marshal.Release(ppv);
				}
			}
		}
		finally
		{
			mediaFrameReference.Dispose();
		}
		return result;
	}

	public void DropFrame()
	{
		MediaFrameReference mediaFrameReference;
		lock (gate)
		{
			mediaFrameReference = latest;
			latest = null;
			told = false;
		}
		mediaFrameReference?.Dispose();
	}

	private void CaptureFailed(MediaCapture sender, MediaCaptureFailedEventArgs e)
	{
		Report(CameraErrors.Classify(e.Code, starting: false), $"0x{e.Code:X8} {e.Message?.Trim()}");
	}

	private void StreamStateChanged(MediaCapture sender, object args)
	{
		switch (sender.CameraStreamState)
		{
		case CameraStreamState.BlockedForPrivacy:
			Report(MirrorTrouble.Denied, "blocked for privacy");
			break;
		case CameraStreamState.Shutdown:
			Report(MirrorTrouble.Lost, "the camera shut down");
			break;
		}
	}

	private void Report(MirrorTrouble trouble, string why)
	{
		Action<MirrorTrouble, string> action;
		lock (gate)
		{
			if (closed)
			{
				return;
			}
			action = lost;
			if (action == null)
			{
				(MirrorTrouble, string) valueOrDefault = earlyLoss.GetValueOrDefault();
				if (!earlyLoss.HasValue)
				{
					valueOrDefault = (trouble, why);
					earlyLoss = valueOrDefault;
				}
			}
		}
		action?.Invoke(trouble, why);
	}

	public async Task CloseAsync()
	{
		Shut();
		MediaFrameReader mediaFrameReader = reader;
		if ((object)mediaFrameReader != null)
		{
			try
			{
				await Task.WhenAny(mediaFrameReader.StopAsync().AsTask(), Task.Delay(2000));
			}
			catch (Exception e)
			{
				Log.Info("mirror: the camera's reader didn't stop cleanly (" + Describe(e) + ")");
			}
		}
		Dispose();
	}

	private void Shut()
	{
		MediaFrameReference mediaFrameReference;
		lock (gate)
		{
			closed = true;
			mediaFrameReference = latest;
			latest = null;
			frameReady = null;
			lost = null;
			earlyLoss = null;
		}
		mediaFrameReference?.Dispose();
	}

	public void Dispose()
	{
		Shut();
		MediaFrameReader mediaFrameReader = reader;
		if ((object)mediaFrameReader != null)
		{
			reader = null;
			mediaFrameReader.FrameArrived -= Arrived;
			try
			{
				mediaFrameReader.Dispose();
			}
			catch (Exception e)
			{
				Log.Info("mirror: the camera's reader: " + Describe(e));
			}
		}
		MediaCapture mediaCapture = capture;
		if ((object)mediaCapture != null)
		{
			capture = null;
			mediaCapture.Failed -= CaptureFailed;
			mediaCapture.CameraStreamStateChanged -= StreamStateChanged;
			try
			{
				mediaCapture.Dispose();
			}
			catch (Exception e2)
			{
				Log.Info("mirror: the camera: " + Describe(e2));
			}
		}
	}
}
