using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Threading;
using Melora.Diagnostics;
using Melora.Hardware;

namespace Melora.Platform.Hardware;

public sealed partial class HardwareSampler : IDisposable
{
	private sealed partial class Session
	{
		private readonly Action<HardwareSnapshot, SampleCost> sampled;

		private readonly AutoResetEvent wake = new AutoResetEvent(initialState: false);

		private volatile bool ended;

		private nint query;

		private nint gpuCounter;

		private nint diskCounter;

		private CpuTimes? lastCpu;

		private readonly NetMeter net = new NetMeter();

		private readonly Dictionary<(uint, uint), uint> adapters = new Dictionary<(uint, uint), uint>();

		private readonly HashSet<(uint, uint, int)> noTemperature = new HashSet<(uint, uint, int)>();

		private byte[] gpuBuffer = new byte[65536];

		private int samples;

		private double wallSum;

		private double cycleSum;

		private int gpuInstances;

		public Session(Action<HardwareSnapshot, SampleCost> sampled)
		{
			this.sampled = sampled;
			Thread thread = new Thread(Run);
			thread.IsBackground = true;
			thread.Name = "Melora hardware";
			thread.Priority = ThreadPriority.BelowNormal;
			thread.Start();
		}

		public void End()
		{
			ended = true;
			wake.Set();
		}

		private void Run()
		{
			try
			{
				Open();
				Read(prime: true);
				TimeSpan timeout = PrimeDelay;
				while (!ended && !wake.WaitOne(timeout) && !ended)
				{
					long timestamp = Stopwatch.GetTimestamp();
					ulong num = ThreadCycles();
					HardwareSnapshot arg = Read(prime: false);
					double totalMilliseconds = Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds;
					double mcycles = (double)(ThreadCycles() - num) / 1000000.0;
					if (!ended)
					{
						Measure(totalMilliseconds, mcycles);
						sampled(arg, new SampleCost(totalMilliseconds, mcycles, gpuInstances));
						timeout = Interval - TimeSpan.FromMilliseconds(Math.Min(totalMilliseconds, 900.0));
						continue;
					}
					break;
				}
			}
			catch (Exception e)
			{
				Log.Error("hardware: sampling stopped", e);
			}
			finally
			{
				Close();
			}
		}

		private void Measure(double wallMs, double mcycles)
		{
			samples++;
			wallSum += wallMs;
			cycleSum += mcycles;
			if (samples == 10)
			{
				Log.Info($"hardware: a sample takes {wallSum / (double)samples:0.00} ms ({cycleSum / (double)samples:0.0} million CPU cycles) on average, {gpuInstances} GPU engine instances");
			}
		}

		private void Open()
		{
			if (PdhOpenQueryW(null, 0, out query) != 0)
			{
				query = 0;
				return;
			}
			if (PdhAddEnglishCounterW(query, "\\GPU Engine(*)\\Utilization Percentage", 0, out gpuCounter) != 0)
			{
				gpuCounter = 0;
			}
			if (PdhAddEnglishCounterW(query, "\\PhysicalDisk(_Total)\\% Idle Time", 0, out diskCounter) != 0)
			{
				diskCounter = 0;
			}
		}

		private void Close()
		{
			if (query != 0)
			{
				PdhCloseQuery(query);
			}
			query = 0;
			foreach (uint value in adapters.Values)
			{
				D3DKMT_CLOSEADAPTER close = new D3DKMT_CLOSEADAPTER
				{
					hAdapter = value
				};
				D3DKMTCloseAdapter(ref close);
			}
			adapters.Clear();
		}

		private HardwareSnapshot Read(bool prime)
		{
			double? cpu = null;
			if (GetSystemTimes(out var idle, out var kernel, out var user))
			{
				CpuTimes cpuTimes = new CpuTimes((ulong)idle, (ulong)kernel, (ulong)user);
				CpuTimes? cpuTimes2 = lastCpu;
				if (cpuTimes2.HasValue)
				{
					CpuTimes valueOrDefault = cpuTimes2.GetValueOrDefault();
					cpu = CpuLoad.Percent(valueOrDefault, cpuTimes);
				}
				lastCpu = cpuTimes;
			}
			MEMORYSTATUSEX m = new MEMORYSTATUSEX
			{
				dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>()
			};
			bool flag = GlobalMemoryStatusEx(ref m) && m.ullTotalPhys != 0;
			ulong num = (flag ? (m.ullTotalPhys - Math.Min(m.ullAvailPhys, m.ullTotalPhys)) : 0);
			(double, double)? tuple = net.Sample(NetRows(), Environment.TickCount64);
			double? disk = null;
			double? gpu = null;
			double? gpuTemperature = null;
			if (query != 0 && PdhCollectQueryData(query) == 0 && !prime)
			{
				if (diskCounter != 0 && PdhGetFormattedCounterValue(diskCounter, 33280u, out var _, out var value) == 0 && value.CStatus <= 1)
				{
					disk = Math.Clamp(100.0 - value.Value, 0.0, 100.0);
				}
				if (gpuCounter != 0)
				{
					(GpuAdapter, double)? tuple2 = GpuSamples();
					if (tuple2.HasValue)
					{
						(GpuAdapter, double) valueOrDefault2 = tuple2.GetValueOrDefault();
						gpu = Math.Clamp(valueOrDefault2.Item2, 0.0, 100.0);
						gpuTemperature = Temperature(valueOrDefault2.Item1);
					}
				}
			}
			return new HardwareSnapshot
			{
				Cpu = cpu,
				Ram = (flag ? new double?(100.0 * (double)num / (double)m.ullTotalPhys) : ((double?)null)),
				RamUsed = num,
				RamTotal = (flag ? m.ullTotalPhys : 0),
				Gpu = gpu,
				GpuTemperature = gpuTemperature,
				Disk = disk,
				Down = tuple?.Item1,
				Up = tuple?.Item2
			};
		}

		private unsafe (GpuAdapter Adapter, double Percent)? GpuSamples()
		{
			uint size = (uint)gpuBuffer.Length;
			uint num;
			uint count;
			fixed (byte* buffer = gpuBuffer)
			{
				num = PdhGetFormattedCounterArrayW(gpuCounter, 33280u, ref size, out count, (nint)buffer);
			}
			if (num == 2147485650u)
			{
				gpuBuffer = new byte[size + 4096];
				size = (uint)gpuBuffer.Length;
				fixed (byte* buffer2 = gpuBuffer)
				{
					num = PdhGetFormattedCounterArrayW(gpuCounter, 33280u, ref size, out count, (nint)buffer2);
				}
			}
			if (num != 0)
			{
				gpuInstances = 0;
				return null;
			}
			gpuInstances = (int)count;
			List<(string, double)> list = new List<(string, double)>((int)count);
			fixed (byte* ptr = gpuBuffer)
			{
				PDH_FMT_COUNTERVALUE_ITEM_W* ptr2 = (PDH_FMT_COUNTERVALUE_ITEM_W*)ptr;
				for (int i = 0; i < count; i++)
				{
					if (ptr2[i].FmtValue.CStatus <= 1 && ptr2[i].szName != 0)
					{
						list.Add((Marshal.PtrToStringUni(ptr2[i].szName) ?? "", ptr2[i].FmtValue.Value));
					}
				}
			}
			return GpuEngines.Busiest(list);
		}

		private unsafe double? Temperature(GpuAdapter a)
		{
			if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041) || noTemperature.Contains((a.LuidHigh, a.LuidLow, a.Phys)))
			{
				return null;
			}
			if (!adapters.TryGetValue((a.LuidHigh, a.LuidLow), out var value))
			{
				D3DKMT_OPENADAPTERFROMLUID open = new D3DKMT_OPENADAPTERFROMLUID
				{
					LuidLow = a.LuidLow,
					LuidHigh = (int)a.LuidHigh
				};
				if (D3DKMTOpenAdapterFromLuid(ref open) != 0)
				{
					noTemperature.Add((a.LuidHigh, a.LuidLow, a.Phys));
					return null;
				}
				value = (adapters[(a.LuidHigh, a.LuidLow)] = open.hAdapter);
			}
			D3DKMT_ADAPTER_PERFDATA d3DKMT_ADAPTER_PERFDATA = new D3DKMT_ADAPTER_PERFDATA
			{
				PhysicalAdapterIndex = (uint)a.Phys
			};
			D3DKMT_QUERYADAPTERINFO d3DKMT_QUERYADAPTERINFO = new D3DKMT_QUERYADAPTERINFO
			{
				hAdapter = value,
				Type = 62,
				pPrivateDriverData = (nint)(&d3DKMT_ADAPTER_PERFDATA),
				PrivateDriverDataSize = (uint)sizeof(D3DKMT_ADAPTER_PERFDATA)
			};
			if (D3DKMTQueryAdapterInfo(ref d3DKMT_QUERYADAPTERINFO) != 0)
			{
				noTemperature.Add((a.LuidHigh, a.LuidLow, a.Phys));
				return null;
			}
			if (d3DKMT_ADAPTER_PERFDATA.Temperature == 0)
			{
				return null;
			}
			return (double)d3DKMT_ADAPTER_PERFDATA.Temperature / 10.0;
		}

		private static ulong ThreadCycles()
		{
			if (!QueryThreadCycleTime(GetCurrentThread(), out var cycles))
			{
				return 0uL;
			}
			return cycles;
		}
	}

	private struct MEMORYSTATUSEX
	{
		public uint dwLength;

		public uint dwMemoryLoad;

		public ulong ullTotalPhys;

		public ulong ullAvailPhys;

		public ulong ullTotalPageFile;

		public ulong ullAvailPageFile;

		public ulong ullTotalVirtual;

		public ulong ullAvailVirtual;

		public ulong ullAvailExtendedVirtual;
	}

	private struct PDH_FMT_COUNTERVALUE
	{
		public uint CStatus;

		public double Value;
	}

	private struct PDH_FMT_COUNTERVALUE_ITEM_W
	{
		public nint szName;

		public PDH_FMT_COUNTERVALUE FmtValue;
	}

	private struct D3DKMT_OPENADAPTERFROMLUID
	{
		public uint LuidLow;

		public int LuidHigh;

		public uint hAdapter;
	}

	private struct D3DKMT_CLOSEADAPTER
	{
		public uint hAdapter;
	}

	private struct D3DKMT_QUERYADAPTERINFO
	{
		public uint hAdapter;

		public int Type;

		public nint pPrivateDriverData;

		public uint PrivateDriverDataSize;
	}

	private struct D3DKMT_ADAPTER_PERFDATA
	{
		public uint PhysicalAdapterIndex;

		public ulong MemoryFrequency;

		public ulong MaxMemoryFrequency;

		public ulong MaxMemoryFrequencyOC;

		public ulong MemoryBandwidth;

		public ulong PCIEBandwidth;

		public uint FanRPM;

		public uint Power;

		public uint Temperature;

		public byte PowerStateOverride;
	}

	public static readonly TimeSpan PrimeDelay = TimeSpan.FromMilliseconds(350L);

	public static readonly TimeSpan Interval = TimeSpan.FromSeconds(1L);

	private Session? session;

	private const int RowSize = 1352;

	private const int TypeAt = 1128;

	private const int FlagsAt = 1152;

	private const int OperAt = 1156;

	private const int InAt = 1208;

	private const int OutAt = 1280;

	private const uint PDH_FMT_DOUBLE = 512u;

	private const uint PDH_FMT_NOCAP100 = 32768u;

	private const uint PDH_MORE_DATA = 2147485650u;

	private const int KMTQAITYPE_ADAPTERPERFDATA = 62;

	public bool Running => session != null;

	public void Start(Action<HardwareSnapshot, SampleCost> sampled)
	{
		if (session == null)
		{
			session = new Session(sampled);
		}
	}

	public void Stop()
	{
		session?.End();
		session = null;
	}

	public void Dispose()
	{
		Stop();
	}

	public unsafe static List<NetRow> NetRows()
	{
		List<NetRow> list = new List<NetRow>();
		if (GetIfTable2(out var table) != 0 || table == 0)
		{
			return list;
		}
		try
		{
			uint num = *(uint*)table;
			byte* ptr = (byte*)(table + 8);
			uint num2 = 0u;
			while (num2 < num)
			{
				byte b = ptr[1152];
				list.Add(new NetRow(*(ulong*)ptr, ((uint*)ptr)[282], ((uint*)ptr)[289] == 1, (b & 1) != 0, (b & 2) != 0, ((ulong*)ptr)[151], ((ulong*)ptr)[160]));
				num2++;
				ptr += 1352;
			}
			return list;
		}
		finally
		{
			FreeMibTable(table);
		}
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool GetSystemTimes(out long idle, out long kernel, out long user)
	{
		idle = 0L;
		kernel = 0L;
		user = 0L;
		int num;
		fixed (long* _user_native = &user)
		{
			fixed (long* _kernel_native = &kernel)
			{
				fixed (long* _idle_native = &idle)
				{
					num = __PInvoke(_idle_native, _kernel_native, _user_native);
				}
			}
		}
		return num != 0;
		[DllImport("kernel32.dll", EntryPoint = "GetSystemTimes", ExactSpelling = true)]
		static extern unsafe int __PInvoke(long* __idle_native, long* __kernel_native, long* __user_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m)
	{
		int num;
		fixed (MEMORYSTATUSEX* _m_native = &m)
		{
			num = __PInvoke(_m_native);
		}
		return num != 0;
		[DllImport("kernel32.dll", EntryPoint = "GlobalMemoryStatusEx", ExactSpelling = true)]
		static extern unsafe int __PInvoke(MEMORYSTATUSEX* __m_native);
	}

	[DllImport("kernel32.dll", ExactSpelling = true)]
	private static extern nint GetCurrentThread();

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool QueryThreadCycleTime(nint thread, out ulong cycles)
	{
		cycles = 0uL;
		int num;
		fixed (ulong* _cycles_native = &cycles)
		{
			num = __PInvoke(thread, _cycles_native);
		}
		return num != 0;
		[DllImport("kernel32.dll", EntryPoint = "QueryThreadCycleTime", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __thread_native, ulong* __cycles_native);
	}

	[SkipLocalsInit]
	private static unsafe uint PdhOpenQueryW(string? source, nint user, out nint query)
	{
		query = 0;
		uint result;
		fixed (nint* _query_native = &query)
		{
			fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(source))
			{
				void* _source_native = ptr;
				result = __PInvoke((ushort*)_source_native, user, _query_native);
			}
		}
		return result;
		[DllImport("pdh.dll", EntryPoint = "PdhOpenQueryW", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(ushort* __source_native, nint __user_native, nint* __query_native);
	}

	[SkipLocalsInit]
	private static unsafe uint PdhAddEnglishCounterW(nint query, string path, nint user, out nint counter)
	{
		counter = 0;
		uint result;
		fixed (nint* _counter_native = &counter)
		{
			fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(path))
			{
				void* _path_native = ptr;
				result = __PInvoke(query, (ushort*)_path_native, user, _counter_native);
			}
		}
		return result;
		[DllImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(nint __query_native, ushort* __path_native, nint __user_native, nint* __counter_native);
	}

	[DllImport("pdh.dll", ExactSpelling = true)]
	private static extern uint PdhCollectQueryData(nint query);

	[SkipLocalsInit]
	private static unsafe uint PdhGetFormattedCounterValue(nint counter, uint format, out uint type, out PDH_FMT_COUNTERVALUE value)
	{
		type = 0u;
		value = default(PDH_FMT_COUNTERVALUE);
		uint result;
		fixed (PDH_FMT_COUNTERVALUE* _value_native = &value)
		{
			fixed (uint* _type_native = &type)
			{
				result = __PInvoke(counter, format, _type_native, _value_native);
			}
		}
		return result;
		[DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterValue", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(nint __counter_native, uint __format_native, uint* __type_native, PDH_FMT_COUNTERVALUE* __value_native);
	}

	[SkipLocalsInit]
	private static unsafe uint PdhGetFormattedCounterArrayW(nint counter, uint format, ref uint size, out uint count, nint buffer)
	{
		count = 0u;
		uint result;
		fixed (uint* _count_native = &count)
		{
			fixed (uint* _size_native = &size)
			{
				result = __PInvoke(counter, format, _size_native, _count_native, buffer);
			}
		}
		return result;
		[DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(nint __counter_native, uint __format_native, uint* __size_native, uint* __count_native, nint __buffer_native);
	}

	[DllImport("pdh.dll", ExactSpelling = true)]
	private static extern uint PdhCloseQuery(nint query);

	[SkipLocalsInit]
	private static unsafe uint GetIfTable2(out nint table)
	{
		table = 0;
		uint result;
		fixed (nint* _table_native = &table)
		{
			result = __PInvoke(_table_native);
		}
		return result;
		[DllImport("iphlpapi.dll", EntryPoint = "GetIfTable2", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(nint* __table_native);
	}

	[DllImport("iphlpapi.dll", ExactSpelling = true)]
	private static extern void FreeMibTable(nint table);

	[SkipLocalsInit]
	private static unsafe int D3DKMTOpenAdapterFromLuid(ref D3DKMT_OPENADAPTERFROMLUID open)
	{
		int result;
		fixed (D3DKMT_OPENADAPTERFROMLUID* _open_native = &open)
		{
			result = __PInvoke(_open_native);
		}
		return result;
		[DllImport("gdi32.dll", EntryPoint = "D3DKMTOpenAdapterFromLuid", ExactSpelling = true)]
		static extern unsafe int __PInvoke(D3DKMT_OPENADAPTERFROMLUID* __open_native);
	}

	[SkipLocalsInit]
	private static unsafe int D3DKMTQueryAdapterInfo(ref D3DKMT_QUERYADAPTERINFO query)
	{
		int result;
		fixed (D3DKMT_QUERYADAPTERINFO* _query_native = &query)
		{
			result = __PInvoke(_query_native);
		}
		return result;
		[DllImport("gdi32.dll", EntryPoint = "D3DKMTQueryAdapterInfo", ExactSpelling = true)]
		static extern unsafe int __PInvoke(D3DKMT_QUERYADAPTERINFO* __query_native);
	}

	[SkipLocalsInit]
	private static unsafe int D3DKMTCloseAdapter(ref D3DKMT_CLOSEADAPTER close)
	{
		int result;
		fixed (D3DKMT_CLOSEADAPTER* _close_native = &close)
		{
			result = __PInvoke(_close_native);
		}
		return result;
		[DllImport("gdi32.dll", EntryPoint = "D3DKMTCloseAdapter", ExactSpelling = true)]
		static extern unsafe int __PInvoke(D3DKMT_CLOSEADAPTER* __close_native);
	}
}
