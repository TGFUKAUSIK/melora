namespace Melora.Weather;

public static class MeloraIdentity
{
	public const string Contact = "melora@melora.app";

	public static string Version { get; set; } = "1.0.0";

	public static string UserAgent => $"Melora/{Version} (Windows; {"melora@melora.app"})";
}
