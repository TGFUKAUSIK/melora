using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Melora.Rendering;

public static class DisplayClock
{
	public readonly record struct Refresh(double Period, double Hz, long LastVBlank)
	{
		public long NextAfter(long timestamp)
		{
			long num = Math.Max(1L, (long)Math.Round(Period * (double)Stopwatch.Frequency));
			long num2 = timestamp - LastVBlank;
			long num3 = ((num2 >= 0) ? (num2 / num + 1) : (-(-num2 / num)));
			return LastVBlank + num3 * num;
		}
	}

	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	private struct UNSIGNED_RATIO
	{
		public uint Numerator;

		public uint Denominator;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	private struct DWM_TIMING_INFO
	{
		public uint cbSize;

		public UNSIGNED_RATIO rateRefresh;

		public ulong qpcRefreshPeriod;

		public UNSIGNED_RATIO rateCompose;

		public ulong qpcVBlank;

		public ulong cRefresh;

		public uint cDXRefresh;

		public ulong qpcCompose;

		public ulong cFrame;

		public uint cDXPresent;

		public ulong cRefreshFrame;

		public ulong cFrameSubmitted;

		public uint cDXPresentSubmitted;

		public ulong cFrameConfirmed;

		public uint cDXPresentConfirmed;

		public ulong cRefreshConfirmed;

		public uint cDXRefreshConfirmed;

		public ulong cFramesLate;

		public uint cFramesOutstanding;

		public ulong cFrameDisplayed;

		public ulong qpcFrameDisplayed;

		public ulong cRefreshFrameDisplayed;

		public ulong cFrameComplete;

		public ulong qpcFrameComplete;

		public ulong cFramePending;

		public ulong qpcFramePending;

		public ulong cFramesDisplayed;

		public ulong cFramesComplete;

		public ulong cFramesPending;

		public ulong cFramesAvailable;

		public ulong cFramesDropped;

		public ulong cFramesMissed;

		public ulong cRefreshNextDisplayed;

		public ulong cRefreshNextPresented;

		public ulong cRefreshesDisplayed;

		public ulong cRefreshesPresented;

		public ulong cRefreshStarted;

		public ulong cPixelsReceived;

		public ulong cPixelsDrawn;

		public ulong cBuffersEmpty;
	}

	public static Refresh? Read()
	{
		try
		{
			DWM_TIMING_INFO info = new DWM_TIMING_INFO
			{
				cbSize = (uint)Marshal.SizeOf<DWM_TIMING_INFO>()
			};
			if (DwmGetCompositionTimingInfo(0, ref info) < 0 || info.qpcRefreshPeriod == 0L)
			{
				return null;
			}
			double num = (double)info.qpcRefreshPeriod / (double)Stopwatch.Frequency;
			if (!(num > 0.001) || !(num < 0.05))
			{
				return null;
			}
			double hz = ((info.rateRefresh.Denominator != 0) ? ((double)info.rateRefresh.Numerator / (double)info.rateRefresh.Denominator) : (1.0 / num));
			return new Refresh(num, hz, (long)info.qpcVBlank);
		}
		catch (Exception ex) when (((ex is DllNotFoundException || ex is EntryPointNotFoundException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmGetCompositionTimingInfo(nint hwnd, ref DWM_TIMING_INFO info);
}
