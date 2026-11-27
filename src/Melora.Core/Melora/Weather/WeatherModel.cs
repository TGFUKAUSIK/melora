using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Melora.Weather;

public sealed class WeatherModel(IWeatherPlatform platform, Func<DateTimeOffset> now)
{
	public static readonly TimeSpan Fresh = TimeSpan.FromMinutes(30L);

	public static readonly TimeSpan Every = TimeSpan.FromMinutes(10L);

	private int round;

	public Forecast? Forecast { get; private set; }

	public WeatherStatus Status { get; private set; }

	public string City { get; set; } = "";

	public string UserAgent { get; set; } = MeloraIdentity.UserAgent;

	public Action<Forecast>? Save { get; set; }

	public event Action? Changed;

	public void Restore(Forecast? kept)
	{
		if (!(kept == null))
		{
			Forecast = kept;
			this.Changed?.Invoke();
		}
	}

	public Task CityChanged(string city)
	{
		City = city;
		Status = WeatherStatus.Idle;
		round++;
		return Refresh(force: true);
	}

	public async Task Refresh(bool force = false, CancellationToken cancel = default(CancellationToken))
	{
		if (!force)
		{
			Forecast forecast = Forecast;
			if ((object)forecast != null && now() - forecast.Fetched < Fresh)
			{
				return;
			}
		}
		WeatherStatus status = Status;
		if ((status == WeatherStatus.Locating || status == WeatherStatus.Loading) ? true : false)
		{
			return;
		}
		int mine = round;
		string typed = City.Trim();
		Set(WeatherStatus.Locating);
		try
		{
			Place place2;
			try
			{
				Place place = ((typed.Length != 0) ? (await platform.GeocodeAsync(typed, cancel)) : (await platform.LocateAsync(cancel)));
				place2 = place;
			}
			catch (Exception ex) when (!(ex is OperationCanceledException))
			{
				place2 = null;
			}
			if (mine == round)
			{
				if (place2 == null)
				{
					Set((typed.Length == 0 && Forecast != null) ? WeatherStatus.Ready : WeatherStatus.NoLocation);
					return;
				}
				string name = ((typed.Length > 0) ? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(typed.ToLowerInvariant()) : place2.Name);
				await Fetch(place2, name, mine, cancel);
			}
		}
		finally
		{
			bool flag = mine == round;
			if (flag)
			{
				status = Status;
				bool flag2 = ((status == WeatherStatus.Locating || status == WeatherStatus.Loading) ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				Set((Forecast == null) ? WeatherStatus.Failed : WeatherStatus.Ready);
			}
		}
	}

	public static Uri Url(double lat, double lon)
	{
		IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
		DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(68, 2, invariantCulture);
		handler.AppendLiteral("https://api.met.no/weatherapi/locationforecast/2.0/compact?lat=");
		handler.AppendFormatted(lat, "0.00");
		handler.AppendLiteral("&lon=");
		handler.AppendFormatted(lon, "0.00");
		return new Uri(string.Create(invariantCulture, ref handler));
	}

	private async Task Fetch(Place place, string? name, int mine, CancellationToken cancel)
	{
		Set(WeatherStatus.Loading);
		string text;
		try
		{
			text = await platform.GetAsync(Url(place.Latitude, place.Longitude), UserAgent, cancel);
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			text = null;
		}
		if (mine != round)
		{
			return;
		}
		Forecast forecast = ((text == null) ? null : Melora.Weather.Forecast.Parse(text, name, now()));
		if (forecast == null)
		{
			Set((Forecast == null) ? WeatherStatus.Failed : WeatherStatus.Ready);
			return;
		}
		Forecast = forecast;
		try
		{
			Save?.Invoke(forecast);
		}
		catch (Exception)
		{
		}
		Set(WeatherStatus.Ready);
	}

	private void Set(WeatherStatus s)
	{
		Status = s;
		this.Changed?.Invoke();
	}
}
