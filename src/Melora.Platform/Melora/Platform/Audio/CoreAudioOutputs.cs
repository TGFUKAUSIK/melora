using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Audio;
using Melora.Diagnostics;

namespace Melora.Platform.Audio;

public sealed class CoreAudioOutputs : IAudioOutputs, IDisposable
{
	private readonly record struct Described(OutputDevice Device, bool Virtual);

	private sealed class DeviceSink(CoreAudioOutputs owner) : IMMNotificationClient
	{
		public int OnDeviceStateChanged(string deviceId, uint newState)
		{
			owner.ScheduleRefresh();
			return 0;
		}

		public int OnDeviceAdded(string deviceId)
		{
			owner.ScheduleRefresh();
			return 0;
		}

		public int OnDeviceRemoved(string deviceId)
		{
			owner.ScheduleRefresh();
			return 0;
		}

		public int OnDefaultDeviceChanged(EDataFlow flow, ERole role, string? defaultDeviceId)
		{
			if (flow == EDataFlow.eRender)
			{
				owner.ScheduleRefresh();
			}
			return 0;
		}

		public int OnPropertyValueChanged(string deviceId, PropertyKey key)
		{
			if (key.FormatId == AudioConst.PKEY_Device_FriendlyName.FormatId && key.PropertyId == AudioConst.PKEY_Device_FriendlyName.PropertyId)
			{
				owner.ScheduleRefresh();
			}
			return 0;
		}
	}

	private sealed class VolumeSink(CoreAudioOutputs owner) : IAudioEndpointVolumeCallback
	{
		public unsafe int OnNotify(nint notifyData)
		{
			if (notifyData == 0)
			{
				return 0;
			}
			AudioVolumeNotificationData audioVolumeNotificationData = *(AudioVolumeNotificationData*)notifyData;
			owner.OnVolume(this, Math.Clamp(audioVolumeNotificationData.fMasterVolume, 0f, 1f), audioVolumeNotificationData.bMuted != 0, audioVolumeNotificationData.guidEventContext == MeloraContext);
			return 0;
		}
	}

	internal static readonly Guid MeloraContext = new Guid("5d0c3a71-8e2b-4f0e-9a51-6e65656466c3");

	private readonly AudioThreads threads;

	private readonly object gate = new object();

	private readonly object volumeGate = new object();

	private readonly DeviceSink deviceSink;

	private IMMDeviceEnumerator? enumerator;

	private IAudioEndpointVolume? endpoint;

	private VolumeSink? volumeSink;

	private int refreshQueued;

	private volatile bool disposed;

	private IReadOnlyList<OutputDevice> outputs = Array.Empty<OutputDevice>();

	private string? defaultId;

	private double volume;

	private bool muted;

	private VolumeSink? current;

	public IReadOnlyList<OutputDevice> Outputs => outputs;

	public string? DefaultId => defaultId;

	public double Volume
	{
		get
		{
			lock (volumeGate)
			{
				return volume;
			}
		}
	}

	public bool Muted
	{
		get
		{
			lock (volumeGate)
			{
				return muted;
			}
		}
	}

	public event Action? OutputsChanged;

	public event Action<double, bool, bool>? VolumeChanged;

	public CoreAudioOutputs()
	{
		threads = AudioThreads.ForCurrentThread();
		deviceSink = new DeviceSink(this);
		try
		{
			AudioThreads.Mta(delegate
			{
				lock (gate)
				{
					enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorClass();
					int num = enumerator.RegisterEndpointNotificationCallback(deviceSink);
					if (num != 0)
					{
						Log.Warn($"audio: device notifications 0x{num:X8}");
					}
				}
				Refresh(raise: false);
			});
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException) ? 1 : 0) != 0)
		{
			Log.Error("audio: outputs unavailable", ex);
		}
	}

	public void SetDefault(string id)
	{
		if (disposed)
		{
			return;
		}
		AudioThreads.InTurn(delegate
		{
			if (disposed)
			{
				return;
			}
			object obj = null;
			try
			{
				obj = new PolicyConfigClientClass();
				IPolicyConfig policyConfig = (IPolicyConfig)obj;
				ERole[] array = new ERole[3]
				{
					ERole.eConsole,
					ERole.eMultimedia,
					ERole.eCommunications
				};
				foreach (ERole eRole in array)
				{
					int num = policyConfig.SetDefaultEndpoint(id, eRole);
					if (num != 0)
					{
						Log.Warn($"audio: SetDefaultEndpoint {eRole} 0x{num:X8}");
					}
				}
			}
			catch (Exception ex) when (((ex is COMException || ex is InvalidCastException) ? 1 : 0) != 0)
			{
				Log.Error("audio: IPolicyConfig unavailable", ex);
			}
			finally
			{
				ComUtil.Release(obj);
			}
		});
	}

	public void SetVolume(double level)
	{
		IAudioEndpointVolume audioEndpointVolume = endpoint;
		if (audioEndpointVolume != null && !disposed)
		{
			int num = audioEndpointVolume.SetMasterVolumeLevelScalar((float)Math.Clamp(level, 0.0, 1.0), in MeloraContext);
			if (num != 0)
			{
				Log.Warn($"audio: SetMasterVolumeLevelScalar 0x{num:X8}");
			}
		}
	}

	public void SetMuted(bool value)
	{
		IAudioEndpointVolume audioEndpointVolume = endpoint;
		if (audioEndpointVolume != null && !disposed)
		{
			int num = audioEndpointVolume.SetMute(value ? 1 : 0, in MeloraContext);
			if (num != 0)
			{
				Log.Warn($"audio: SetMute 0x{num:X8}");
			}
		}
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}
		disposed = true;
		try
		{
			AudioThreads.Mta(delegate
			{
				lock (gate)
				{
					if (endpoint != null && volumeSink != null)
					{
						endpoint.UnregisterControlChangeNotify(volumeSink);
					}
					ComUtil.Release(endpoint);
					endpoint = null;
					if (enumerator != null)
					{
						enumerator.UnregisterEndpointNotificationCallback(deviceSink);
					}
					ComUtil.Release(enumerator);
					enumerator = null;
				}
			});
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidComObjectException) ? 1 : 0) != 0)
		{
			Log.Info("audio: dispose " + ex.Message);
		}
	}

	private void ScheduleRefresh()
	{
		if (!disposed && Interlocked.Exchange(ref refreshQueued, 1) != 1)
		{
			AudioThreads.Later(delegate
			{
				Volatile.Write(ref refreshQueued, 0);
				Refresh(raise: true);
			});
		}
	}

	private void Refresh(bool raise)
	{
		bool flag;
		lock (gate)
		{
			if (this.enumerator == null || disposed)
			{
				return;
			}
			string text = ComUtil.DefaultOutputId(this.enumerator);
			List<OutputDevice> list = new List<OutputDevice>();
			foreach (IMMDevice item in ComUtil.ActiveOutputs(this.enumerator))
			{
				try
				{
					Described? described = Describe(item);
					if (described.HasValue)
					{
						Described valueOrDefault = described.GetValueOrDefault();
						if (!valueOrDefault.Virtual || valueOrDefault.Device.Id == text)
						{
							list.Add(valueOrDefault.Device);
						}
					}
				}
				finally
				{
					ComUtil.Release(item);
				}
			}
			flag = text != defaultId || !list.SequenceEqual(outputs);
			outputs = list;
			if (text != defaultId || endpoint == null)
			{
				Follow(text);
			}
			defaultId = text;
		}
		if (flag && raise)
		{
			threads.Post(delegate
			{
				this.OutputsChanged?.Invoke();
			});
		}
	}

	private void Follow(string? id)
	{
		if (endpoint != null && volumeSink != null)
		{
			endpoint.UnregisterControlChangeNotify(volumeSink);
		}
		ComUtil.Release(endpoint);
		endpoint = null;
		volumeSink = null;
		float level = 0f;
		int mute = 0;
		if (id != null && enumerator.GetDevice(id, out IMMDevice device) == 0)
		{
			try
			{
				endpoint = ComUtil.Activate<IAudioEndpointVolume>(device, AudioConst.IID_IAudioEndpointVolume);
				if (endpoint != null)
				{
					endpoint.GetMasterVolumeLevelScalar(out level);
					endpoint.GetMute(out mute);
					volumeSink = new VolumeSink(this);
					endpoint.RegisterControlChangeNotify(volumeSink);
				}
			}
			finally
			{
				ComUtil.Release(device);
			}
		}
		lock (volumeGate)
		{
			current = volumeSink;
			volume = level;
			muted = mute != 0;
		}
	}

	private void OnVolume(VolumeSink sink, double level, bool isMuted, bool byMelora)
	{
		lock (volumeGate)
		{
			if (sink != current || disposed || (Math.Abs(level - volume) < 0.0005 && isMuted == muted))
			{
				return;
			}
			volume = level;
			muted = isMuted;
		}
		threads.Post(delegate
		{
			this.VolumeChanged?.Invoke(level, isMuted, byMelora);
		});
	}

	private static Described? Describe(IMMDevice device)
	{
		string text = ComUtil.Id(device);
		if (text == null || device.OpenPropertyStore(0u, out IPropertyStore properties) != 0)
		{
			return null;
		}
		try
		{
			string name = ComUtil.ReadString(properties, AudioConst.PKEY_Device_FriendlyName) ?? text;
			string bus = ComUtil.ReadString(properties, AudioConst.PKEY_Device_EnumeratorName);
			uint? formFactor = ComUtil.ReadUInt(properties, AudioConst.PKEY_AudioEndpoint_FormFactor);
			string jackSubType = ComUtil.ReadString(properties, AudioConst.PKEY_AudioEndpoint_JackSubType);
			return new Described(new OutputDevice(text, name, KindOf(bus, formFactor, jackSubType)), IsVirtual(bus));
		}
		finally
		{
			ComUtil.Release(properties);
		}
	}

	internal static OutputKind KindOf(string? bus, uint? formFactor, string? jackSubType)
	{
		string text = bus?.ToUpperInvariant() ?? "";
		if (text.StartsWith("BTH", StringComparison.Ordinal))
		{
			return OutputKind.Bluetooth;
		}
		EndpointFormFactor? endpointFormFactor = (EndpointFormFactor?)formFactor;
		if (endpointFormFactor == EndpointFormFactor.DigitalAudioDisplayDevice)
		{
			if (!Guid.TryParse(jackSubType, out var result) || !(result == AudioConst.KSNODETYPE_DISPLAYPORT_INTERFACE))
			{
				return OutputKind.Hdmi;
			}
			return OutputKind.DisplayPort;
		}
		bool flag;
		switch (endpointFormFactor)
		{
		case EndpointFormFactor.Headphones:
		case EndpointFormFactor.Headset:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return OutputKind.Headphones;
		}
		if (text == "USB")
		{
			return OutputKind.Usb;
		}
		if (endpointFormFactor.HasValue)
		{
			EndpointFormFactor valueOrDefault = endpointFormFactor.GetValueOrDefault();
			if ((uint)(valueOrDefault - 1) <= 1u)
			{
				flag = true;
				goto IL_00ca;
			}
		}
		flag = false;
		goto IL_00ca;
		IL_00ca:
		if (flag)
		{
			return OutputKind.Speakers;
		}
		return OutputKind.Other;
	}

	internal static bool IsVirtual(string? bus)
	{
		return string.Equals(bus, "ROOT", StringComparison.OrdinalIgnoreCase);
	}
}
