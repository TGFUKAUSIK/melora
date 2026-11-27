using System;
using System.Reflection;

namespace Melora;

public static class MeloraIdentity
{
	public const string Contact = "melora@melora.app";

	public static string Version
	{
		get
		{
			Version version = Assembly.GetEntryAssembly()?.GetName().Version;
			if (!(version == null))
			{
				return $"{version.Major}.{version.Minor}.{version.Build}";
			}
			return "0.1";
		}
	}

	public static string UserAgent => $"Melora/{Version} ({"melora@melora.app"})";
}
