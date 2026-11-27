using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using Melora.Audio;
using Melora.Diagnostics;
using Melora.Localization;

namespace Melora.Platform.Audio;

public sealed class CoreAudioMixer : IAppMixer, IDisposable
{
	private sealed class Session
	{
		public required string InstanceId;

		public required object Com;

		public required IAudioSessionControl2 Control;

		public required ISimpleAudioVolume Volume;

		public required IAudioMeterInformation? Meter;

		public required uint ProcessId;

		public required AppIdentity Identity;

		public SessionSink? Sink;
	}

	private sealed class Device
	{
		public required string Id;

		public required IAudioSessionManager2 Manager;

		public required SessionNotificationSink Sink;

		public readonly Dictionary<string, Session> Sessions = new Dictionary<string, Session>(StringComparer.Ordinal);
	}

	private sealed class DeviceSink(CoreAudioMixer owner) : IMMNotificationClient
	{
		public int OnDeviceStateChanged(string deviceId, uint newState)
		{
			owner.DevicesChanged();
			return 0;
		}

		public int OnDeviceAdded(string deviceId)
		{
			owner.DevicesChanged();
			return 0;
		}

		public int OnDeviceRemoved(string deviceId)
		{
			owner.DevicesChanged();
			return 0;
		}

		public int OnDefaultDeviceChanged(EDataFlow flow, ERole role, string? defaultDeviceId)
		{
			if (flow == EDataFlow.eRender)
			{
				owner.DevicesChanged();
			}
			return 0;
		}

		public int OnPropertyValueChanged(string deviceId, PropertyKey key)
		{
			return 0;
		}
	}

	private sealed class SessionNotificationSink(CoreAudioMixer owner, string deviceId) : IAudioSessionNotification
	{
		public int OnSessionCreated(object newSession)
		{
			ComUtil.Release(newSession);
			owner.SessionsChanged(deviceId);
			return 0;
		}
	}

	private sealed class SessionSink(CoreAudioMixer owner, string deviceId) : IAudioSessionEvents
	{
		public int OnDisplayNameChanged(string name, nint eventContext)
		{
			return 0;
		}

		public int OnIconPathChanged(string path, nint eventContext)
		{
			return 0;
		}

		public int OnSimpleVolumeChanged(float level, int muted, nint eventContext)
		{
			owner.Schedule();
			return 0;
		}

		public int OnChannelVolumeChanged(uint channelCount, nint channelVolumes, uint changedChannel, nint eventContext)
		{
			return 0;
		}

		public int OnGroupingParamChanged(nint grouping, nint eventContext)
		{
			return 0;
		}

		public int OnStateChanged(int state)
		{
			owner.SessionsChanged(deviceId);
			return 0;
		}

		public int OnSessionDisconnected(int reason)
		{
			owner.SessionsChanged(deviceId);
			return 0;
		}
	}

	private readonly AudioThreads threads;

	private readonly object gate = new object();

	private readonly DeviceSink deviceSink;

	private IMMDeviceEnumerator? enumerator;

	private AppOutputPolicy? policy;

	private readonly Dictionary<string, Device> devices = new Dictionary<string, Device>(StringComparer.Ordinal);

	private readonly Dictionary<uint, (RegisteredWaitHandle Wait, ManualResetEvent Handle)> exitWaits = new Dictionary<uint, (RegisteredWaitHandle, ManualResetEvent)>();

	private readonly Dictionary<string, long> order = new Dictionary<string, long>(StringComparer.Ordinal);

	private long nextOrder;

	private IAudioMeterInformation? masterMeter;

	private string? masterId;

	private int workQueued;

	private volatile bool devicesDirty;

	private volatile bool allSessionsDirty;

	private readonly ConcurrentDictionary<string, byte> sessionsDirty = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

	private readonly ConcurrentDictionary<uint, byte> exited = new ConcurrentDictionary<uint, byte>();

	private volatile bool disposed;

	private IReadOnlyList<AppAudio> apps = Array.Empty<AppAudio>();

	private IReadOnlyDictionary<string, Session[]> groups = new Dictionary<string, Session[]>();

	private readonly ManualResetEventSlim ready = new ManualResetEventSlim();

	public IReadOnlyList<AppAudio> Apps => apps;

	public bool PerAppOutputSupported => policy?.Works ?? false;

	public event Action? AppsChanged;

	public CoreAudioMixer()
	{
		threads = AudioThreads.ForCurrentThread();
		deviceSink = new DeviceSink(this);
		AudioThreads.Later(delegate
		{
			try
			{
				lock (gate)
				{
					if (!disposed)
					{
						enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorClass();
						int num = enumerator.RegisterEndpointNotificationCallback(deviceSink);
						if (num != 0)
						{
							Log.Warn($"audio: mixer device notifications 0x{num:X8}");
						}
						policy = AppOutputPolicy.Create();
						SyncDevices();
						BuildApps(raise: true);
					}
				}
			}
			catch (Exception ex) when (((ex is COMException || ex is InvalidCastException) ? 1 : 0) != 0)
			{
				Log.Error("audio: mixer unavailable", ex);
			}
			finally
			{
				ready.Set();
			}
		});
	}

	public bool WaitReady(TimeSpan wait)
	{
		return ready.Wait(wait);
	}

	public void SetVolume(string key, double level)
	{
		if (disposed || !groups.TryGetValue(key, out Session[] value))
		{
			return;
		}
		float v = (float)Math.Clamp(level, 0.0, 1.0);
		Session[] array = value;
		foreach (Session s in array)
		{
			Try(() => s.Volume.SetMasterVolume(v, in CoreAudioOutputs.MeloraContext));
		}
	}

	public void SetMuted(string key, bool muted)
	{
		if (disposed || !groups.TryGetValue(key, out Session[] value))
		{
			return;
		}
		Session[] array = value;
		foreach (Session s in array)
		{
			Try(() => s.Volume.SetMute(muted ? 1 : 0, in CoreAudioOutputs.MeloraContext));
		}
	}

	public void SetOutput(string key, string? outputId)
	{
		if (disposed || !PerAppOutputSupported || !groups.TryGetValue(key, out Session[] value))
		{
			return;
		}
		uint[] pids = (from s in value
			select s.ProcessId into p
			where p != 0
			select p).Distinct().ToArray();
		AudioThreads.InTurn(delegate
		{
			lock (gate)
			{
				if (disposed)
				{
					return;
				}
				uint[] array = pids;
				foreach (uint processId in array)
				{
					policy?.Set(processId, outputId);
				}
			}
			devicesDirty = true;
			allSessionsDirty = true;
			Schedule();
		});
	}

	public string? KeyForProcess(int processId)
	{
		if (processId <= 0)
		{
			return null;
		}
		IReadOnlyDictionary<string, Session[]> readOnlyDictionary = groups;
		foreach (var (result, source) in readOnlyDictionary)
		{
			if (source.Any((Session s) => s.ProcessId == (uint)processId))
			{
				return result;
			}
		}
		string text2 = AppIdentity.KeyOf((uint)processId);
		if (text2 == null || !readOnlyDictionary.ContainsKey(text2))
		{
			return null;
		}
		return text2;
	}

	public IReadOnlyDictionary<string, double> ReadPeaks()
	{
		Dictionary<string, double> dictionary = new Dictionary<string, double>(StringComparer.Ordinal);
		if (disposed)
		{
			return dictionary;
		}
		foreach (KeyValuePair<string, Session[]> group in groups)
		{
			group.Deconstruct(out var key, out var value);
			string key2 = key;
			Session[] array = value;
			float num = 0f;
			value = array;
			foreach (Session session in value)
			{
				try
				{
					IAudioMeterInformation meter = session.Meter;
					if (meter != null && meter.GetPeakValue(out var peak) == 0 && peak > num)
					{
						num = peak;
					}
				}
				catch (Exception ex) when (((ex is COMException || ex is InvalidComObjectException) ? 1 : 0) != 0)
				{
				}
			}
			dictionary[key2] = Math.Clamp(num, 0f, 1f);
		}
		return dictionary;
	}

	public double ReadMasterPeak()
	{
		IAudioMeterInformation audioMeterInformation = masterMeter;
		try
		{
			float peak;
			return (audioMeterInformation != null && !disposed && audioMeterInformation.GetPeakValue(out peak) == 0) ? Math.Clamp(peak, 0f, 1f) : 0f;
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidComObjectException) ? 1 : 0) != 0)
		{
			return 0.0;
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
					foreach (Device value in devices.Values)
					{
						Drop(value);
					}
					devices.Clear();
					foreach (var value2 in exitWaits.Values)
					{
						value2.Wait.Unregister(null);
						value2.Handle.Dispose();
					}
					exitWaits.Clear();
					ComUtil.Release(masterMeter);
					masterMeter = null;
					if (this.enumerator != null)
					{
						this.enumerator.UnregisterEndpointNotificationCallback(deviceSink);
					}
					ComUtil.Release(this.enumerator);
					this.enumerator = null;
					policy?.Dispose();
					policy = null;
					groups = new Dictionary<string, Session[]>();
				}
			});
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidComObjectException) ? 1 : 0) != 0)
		{
			Log.Info("audio: mixer dispose " + ex.Message);
		}
	}

	private static void Try(Func<int> call)
	{
		try
		{
			int num = call();
			if (num != 0)
			{
				Log.Info($"audio: session call 0x{num:X8}");
			}
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidComObjectException) ? 1 : 0) != 0)
		{
		}
	}

	private void Schedule()
	{
		if (!disposed && Interlocked.Exchange(ref workQueued, 1) != 1)
		{
			AudioThreads.Later(Work);
		}
	}

	private void Work()
	{
		Volatile.Write(ref workQueued, 0);
		lock (gate)
		{
			if (disposed || this.enumerator == null)
			{
				return;
			}
			if (devicesDirty)
			{
				devicesDirty = false;
				SyncDevices();
			}
			if (allSessionsDirty)
			{
				allSessionsDirty = false;
				foreach (string key2 in devices.Keys)
				{
					sessionsDirty[key2] = 0;
				}
			}
			uint[] array = exited.Keys.ToArray();
			byte value;
			foreach (uint pid in array)
			{
				exited.TryRemove(pid, out value);
				if (exitWaits.Remove(pid, out (RegisteredWaitHandle, ManualResetEvent) value2))
				{
					value2.Item1.Unregister(null);
					value2.Item2.Dispose();
				}
				foreach (Device value4 in devices.Values)
				{
					Session[] array2 = value4.Sessions.Values.Where((Session session) => session.ProcessId == pid).ToArray();
					foreach (Session s in array2)
					{
						Forget(value4, s);
					}
				}
			}
			string[] array3 = sessionsDirty.Keys.ToArray();
			foreach (string key in array3)
			{
				sessionsDirty.TryRemove(key, out value);
				if (devices.TryGetValue(key, out Device value3))
				{
					SyncSessions(value3);
				}
			}
			BuildApps(raise: true);
		}
	}

	private void SyncDevices()
	{
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (IMMDevice item in ComUtil.ActiveOutputs(this.enumerator))
		{
			try
			{
				string text = ComUtil.Id(item);
				if (text == null)
				{
					continue;
				}
				seen.Add(text);
				if (devices.ContainsKey(text))
				{
					continue;
				}
				IAudioSessionManager2 audioSessionManager = ComUtil.Activate<IAudioSessionManager2>(item, AudioConst.IID_IAudioSessionManager2);
				if (audioSessionManager != null)
				{
					Device device = new Device
					{
						Id = text,
						Manager = audioSessionManager,
						Sink = new SessionNotificationSink(this, text)
					};
					devices[text] = device;
					SyncSessions(device);
					int num = audioSessionManager.RegisterSessionNotification(device.Sink);
					if (num != 0)
					{
						Log.Warn($"audio: session notifications 0x{num:X8}");
					}
				}
			}
			finally
			{
				ComUtil.Release(item);
			}
		}
		string[] array = devices.Keys.Where((string k) => !seen.Contains(k)).ToArray();
		foreach (string key in array)
		{
			Drop(devices[key]);
			devices.Remove(key);
		}
		string text2 = ComUtil.DefaultOutputId(this.enumerator);
		if (!(text2 != masterId))
		{
			return;
		}
		ComUtil.Release(masterMeter);
		masterMeter = null;
		masterId = text2;
		if (text2 != null && this.enumerator.GetDevice(text2, out IMMDevice device2) == 0)
		{
			try
			{
				masterMeter = ComUtil.Activate<IAudioMeterInformation>(device2, AudioConst.IID_IAudioMeterInformation);
			}
			finally
			{
				ComUtil.Release(device2);
			}
		}
	}

	private void SyncSessions(Device d)
	{
		if (d.Manager.GetSessionEnumerator(out IAudioSessionEnumerator sessions) != 0)
		{
			return;
		}
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		try
		{
			sessions.GetCount(out var count);
			for (int i = 0; i < count; i++)
			{
				if (sessions.GetSession(i, out object session) != 0)
				{
					continue;
				}
				bool flag = false;
				try
				{
					if (!(session is IAudioSessionControl2 audioSessionControl) || audioSessionControl.GetSessionInstanceIdentifier(out string id) != 0 || audioSessionControl.GetState(out var state) != 0 || state == 2)
					{
						continue;
					}
					seen.Add(id);
					if (!d.Sessions.ContainsKey(id))
					{
						Session session2 = Watch(d, id, session, audioSessionControl);
						if (session2 != null)
						{
							d.Sessions[id] = session2;
							flag = true;
						}
					}
				}
				finally
				{
					if (!flag)
					{
						ComUtil.Release(session);
					}
				}
			}
		}
		finally
		{
			ComUtil.Release(sessions);
		}
		Session[] array = d.Sessions.Values.Where((Session session3) => !seen.Contains(session3.InstanceId)).ToArray();
		foreach (Session s in array)
		{
			Forget(d, s);
		}
	}

	private Session? Watch(Device d, string instance, object com, IAudioSessionControl2 control)
	{
		if (!(com is ISimpleAudioVolume volume))
		{
			return null;
		}
		control.GetProcessId(out var pid);
		AppIdentity appIdentity;
		if (control.IsSystemSoundsSession() == 0)
		{
			appIdentity = new AppIdentity("system", Strings.Get("Mixer.SystemSounds"), null, Own: false);
		}
		else
		{
			if (exited.ContainsKey(pid))
			{
				return null;
			}
			control.GetDisplayName(out string name);
			appIdentity = AppIdentity.Of(pid, name);
			if (appIdentity == null)
			{
				return null;
			}
			if (pid != 0 && !exitWaits.ContainsKey(pid))
			{
				SafeWaitHandle safeWaitHandle = AppIdentity.ExitHandle(pid);
				if (safeWaitHandle == null)
				{
					return null;
				}
				ManualResetEvent manualResetEvent = new ManualResetEvent(initialState: false)
				{
					SafeWaitHandle = safeWaitHandle
				};
				RegisteredWaitHandle item = ThreadPool.RegisterWaitForSingleObject(manualResetEvent, delegate
				{
					exited[pid] = 0;
					Schedule();
				}, null, -1, executeOnlyOnce: true);
				exitWaits[pid] = (item, manualResetEvent);
			}
		}
		Session session = new Session
		{
			InstanceId = instance,
			Com = com,
			Control = control,
			Volume = volume,
			Meter = (com as IAudioMeterInformation),
			ProcessId = pid,
			Identity = appIdentity
		};
		if (!appIdentity.Own)
		{
			session.Sink = new SessionSink(this, d.Id);
			int num = control.RegisterAudioSessionNotification(session.Sink);
			if (num != 0)
			{
				Log.Info($"audio: session events 0x{num:X8}");
			}
		}
		return session;
	}

	private static void Forget(Device d, Session s)
	{
		d.Sessions.Remove(s.InstanceId);
		if (s.Sink != null)
		{
			Try(() => s.Control.UnregisterAudioSessionNotification(s.Sink));
		}
		ComUtil.Release(s.Com);
	}

	private void Drop(Device d)
	{
		Session[] array = d.Sessions.Values.ToArray();
		foreach (Session s in array)
		{
			Forget(d, s);
		}
		Try(() => d.Manager.UnregisterSessionNotification(d.Sink));
		ComUtil.Release(d.Manager);
	}

	private void BuildApps(bool raise)
	{
		Dictionary<string, List<Session>> dictionary = new Dictionary<string, List<Session>>(StringComparer.Ordinal);
		foreach (Device value3 in devices.Values)
		{
			foreach (Session value4 in value3.Sessions.Values)
			{
				if (!value4.Identity.Own)
				{
					if (!dictionary.TryGetValue(value4.Identity.Key, out var value))
					{
						value = (dictionary[value4.Identity.Key] = new List<Session>());
					}
					value.Add(value4);
				}
			}
		}
		List<(long Order, AppAudio App)> list2 = new List<(long Order, AppAudio App)>();
		foreach (var (text2, list4) in dictionary)
		{
			if (!order.TryGetValue(text2, out var value2))
			{
				value2 = (order[text2] = nextOrder++);
			}
			float num2 = 0f;
			bool flag = true;
			bool flag2 = false;
			foreach (Session item in list4)
			{
				try
				{
					if (item.Volume.GetMasterVolume(out var level) == 0)
					{
						num2 = Math.Max(num2, level);
					}
					flag &= item.Volume.GetMute(out var mute) == 0 && mute != 0;
					flag2 |= item.Control.GetState(out var state) == 0 && state == 1;
				}
				catch (Exception ex) when (((ex is COMException || ex is InvalidComObjectException) ? 1 : 0) != 0)
				{
				}
			}
			Session session = list4[0];
			string outputId = ((text2 != "system" && session.ProcessId != 0) ? policy?.Get(session.ProcessId) : null);
			list2.Add((Order: value2, App: new AppAudio(text2, session.Identity.Name, session.Identity.IconPath, Math.Clamp(num2, 0f, 1f), flag, outputId, flag2)));
		}
		List<AppAudio> first = (from b in list2
			orderby b.Order
			select b.App).ToList();
		groups = dictionary.ToDictionary<KeyValuePair<string, List<Session>>, string, Session[]>((KeyValuePair<string, List<Session>> kv) => kv.Key, (KeyValuePair<string, List<Session>> kv) => kv.Value.ToArray(), StringComparer.Ordinal);
		bool num3 = !first.SequenceEqual(apps);
		apps = first;
		if (num3 && raise)
		{
			threads.Post(delegate
			{
				this.AppsChanged?.Invoke();
			});
		}
	}

	private void DevicesChanged()
	{
		devicesDirty = true;
		Schedule();
	}

	private void SessionsChanged(string deviceId)
	{
		sessionsDirty[deviceId] = 0;
		Schedule();
	}
}
