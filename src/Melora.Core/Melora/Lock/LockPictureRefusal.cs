using System;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Melora.Lock;

public sealed class LockPictureRefusal
{
	public const string Key = "lockScreenPictureRefused";

	public const string TookKey = "lockScreenPictureTook";

	public const int Limit = 2;

	private int saidNo;

	private bool took;

	public static string Here => ValueFor(Environment.OSVersion.Version.Build, MeloraIdentity.Version);

	public bool SaidNo(bool tookHere = false)
	{
		if (took || tookHere)
		{
			return false;
		}
		return ++saidNo == 2;
	}

	public void Took()
	{
		took = true;
		saidNo = 0;
	}

	public static string ValueFor(int build, string Melora)
	{
		IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
		DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(1, 2, invariantCulture);
		handler.AppendFormatted(build);
		handler.AppendLiteral("/");
		handler.AppendFormatted(Melora);
		return string.Create(invariantCulture, ref handler);
	}

	public static bool Holds(string? kept, string here)
	{
		if (kept != null)
		{
			return kept == here;
		}
		return false;
	}

	public static bool IsRefusal(int hresult)
	{
		if (hresult == -2147024891 || hresult == -2147009196)
		{
			return true;
		}
		return false;
	}
}
