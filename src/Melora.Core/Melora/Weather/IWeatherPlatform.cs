using System;
using System.Threading;
using System.Threading.Tasks;

namespace Melora.Weather;

public interface IWeatherPlatform
{
	Task<Place?> LocateAsync(CancellationToken cancel);

	Task<Place?> GeocodeAsync(string city, CancellationToken cancel);

	Task<string?> GetAsync(Uri url, string userAgent, CancellationToken cancel);
}
