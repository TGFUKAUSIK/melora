using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Storage;
using Melora.Weather;
using Windows.Devices.Geolocation;
using Windows.Services.Maps;

namespace Melora.Platform.M9;

public sealed class WeatherPlatform(HttpClient http) : IWeatherPlatform
{
	private static string WeatherIdentity => MeloraIdentity.UserAgent;

	public static string CachePath => MeloraData.WeatherFile;

	public static bool Hour24 => !CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('h');

	public async Task<Place?> LocateAsync(CancellationToken cancel)
	{
		_ = 2;
		try
		{
			if (await Geolocator.RequestAccessAsync() != GeolocationAccessStatus.Allowed)
			{
				Log.Info("weather: Windows Location is off or not allowed");
				return null;
			}
			Geoposition obj = await new Geolocator
			{
				DesiredAccuracyInMeters = 1000u
			}.GetGeopositionAsync(TimeSpan.FromMinutes(30L), TimeSpan.FromSeconds(15L)).AsTask(cancel);
			BasicGeoposition position = obj.Coordinate.Point.Position;
			double latitude = position.Latitude;
			double longitude = position.Longitude;
			return new Place(latitude, longitude, await TownAt(obj.Coordinate.Point, cancel));
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Log.Info("weather: no location (" + ex.Message + ")");
			return null;
		}
	}

	private static async Task<string?> TownAt(Geopoint point, CancellationToken cancel)
	{
		try
		{
			MapLocationFinderResult mapLocationFinderResult = await MapLocationFinder.FindLocationsAtAsync(point).AsTask(cancel);
			return (mapLocationFinderResult.Status != MapLocationFinderStatus.Success) ? null : mapLocationFinderResult.Locations.FirstOrDefault()?.Address?.Town;
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			return null;
		}
	}

	public async Task<Place?> GeocodeAsync(string city, CancellationToken cancel)
	{
		try
		{
			MapLocationFinderResult mapLocationFinderResult = await MapLocationFinder.FindLocationsAsync(city, null, 1u).AsTask(cancel);
			if (mapLocationFinderResult.Status == MapLocationFinderStatus.Success)
			{
				MapLocation mapLocation = mapLocationFinderResult.Locations.FirstOrDefault();
				if ((object)mapLocation != null)
				{
					return new Place(mapLocation.Point.Position.Latitude, mapLocation.Point.Position.Longitude, mapLocation.Address?.Town);
				}
			}
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			Log.Info("weather: Windows' geocoder: " + ex.Message);
		}
		string text = await GetAsync(new Uri("https://geocoding-api.open-meteo.com/v1/search?count=1&language=en&format=json&name=" + Uri.EscapeDataString(city)), WeatherIdentity, cancel);
		if (text == null)
		{
			return null;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(text);
			if (!jsonDocument.RootElement.TryGetProperty("results", out var value) || value.GetArrayLength() == 0)
			{
				return null;
			}
			JsonElement jsonElement = value[0];
			JsonElement value2;
			return new Place(jsonElement.GetProperty("latitude").GetDouble(), jsonElement.GetProperty("longitude").GetDouble(), jsonElement.TryGetProperty("name", out value2) ? value2.GetString() : null);
		}
		catch (Exception ex2) when (((ex2 is JsonException || ex2 is KeyNotFoundException || ex2 is InvalidOperationException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public async Task<string?> GetAsync(Uri url, string userAgent, CancellationToken cancel)
	{
		_ = 1;
		try
		{
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
			request.Headers.UserAgent.Clear();
			request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
			request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
			using HttpResponseMessage response = await http.SendAsync(request, cancel);
			if (!response.IsSuccessStatusCode)
			{
				Log.Info($"weather: {url.Host} said {response.StatusCode}");
				return null;
			}
			return await response.Content.ReadAsStringAsync(cancel);
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is TaskCanceledException) ? true : false) && !cancel.IsCancellationRequested)
		{
			Log.Info($"weather: {url.Host} unreachable ({ex.Message})");
			return null;
		}
	}

	public static Forecast? LoadCache()
	{
		try
		{
			return File.Exists(CachePath) ? Forecast.FromJson(File.ReadAllText(CachePath)) : null;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public static void SaveCache(Forecast f)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(CachePath));
			File.WriteAllText(CachePath, f.ToJson());
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			Log.Info("weather: not kept (" + ex.Message + ")");
		}
	}
}
