namespace Melora.Weather;

public static class WeatherNames
{
	public const string NoLocation = "noLocation";

	public static string Of(WeatherStatus s)
	{
		return s switch
		{
			WeatherStatus.Locating => "locating", 
			WeatherStatus.NoLocation => "noLocation", 
			WeatherStatus.Loading => "loading", 
			WeatherStatus.Ready => "ready", 
			WeatherStatus.Failed => "failed", 
			_ => "idle", 
		};
	}
}
