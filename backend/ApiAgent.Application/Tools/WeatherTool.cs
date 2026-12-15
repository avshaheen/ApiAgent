using System.ComponentModel;
using System.Globalization;
using System.Text.Json.Serialization;
using ApiAgent.Application.Configurations;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace ApiAgent.Application.Tools;

/// <summary>
/// Weather from Open-Meteo. Two API calls per question:
///   1. geocoding: "Dubai" -> latitude 25.07, longitude 55.17
///   2. forecast:  latitude/longitude -> temperatures, rain, wind
/// </summary>
public class WeatherTool : IAgentTool
{
    private readonly IExternalApiClient api;
    private readonly ExternalApisConfigs configs;

    public WeatherTool(IExternalApiClient api, IOptions<ExternalApisConfigs> options)
    {
        this.api = api;
        configs = options.Value;
    }

    public string ApiName => "Open-Meteo";

    public IEnumerable<AIFunction> CreateFunctions()
    {
        yield return AIFunctionFactory.Create(GetCurrentWeatherAsync, "get_current_weather",
            "Gets the weather right now in a city: temperature, feels-like, humidity, wind and conditions.");

        yield return AIFunctionFactory.Create(GetForecastAsync, "get_weather_forecast",
            "Gets the daily weather forecast for a city for the next 1 to 7 days (today is day 1).");
    }

    public async Task<CurrentWeatherResult> GetCurrentWeatherAsync(
        [Description("City name in English, for example \"Dubai\" or \"London\".")] string city,
        CancellationToken cancellationToken)
    {
        var place = await FindPlaceAsync(city, cancellationToken);

        var url = $"{configs.WeatherUrl}?latitude={Format(place.Latitude)}&longitude={Format(place.Longitude)}" +
                  "&current=temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,weather_code&timezone=auto";
        var forecast = await api.GetJsonAsync<ForecastResponse>(url, ApiName, "No weather for this place.", cancellationToken);
        var current = forecast?.Current ?? throw new ToolException("Open-Meteo returned no current weather.");

        return new CurrentWeatherResult(
            place.Name,
            place.Country ?? string.Empty,
            current.Temperature,
            current.FeelsLike,
            current.Humidity,
            current.WindSpeed,
            DescribeWeatherCode(current.WeatherCode),
            current.Time);
    }

    public async Task<ForecastResult> GetForecastAsync(
        [Description("City name in English, for example \"Dubai\".")] string city,
        [Description("Number of days, 1 to 7. Use 2 for \"tomorrow\" (today + tomorrow).")] int days,
        CancellationToken cancellationToken)
    {
        days = Math.Clamp(days, 1, 7);
        var place = await FindPlaceAsync(city, cancellationToken);

        var url = $"{configs.WeatherUrl}?latitude={Format(place.Latitude)}&longitude={Format(place.Longitude)}" +
                  "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max" +
                  $"&timezone=auto&forecast_days={days}";
        var forecast = await api.GetJsonAsync<ForecastResponse>(url, ApiName, "No forecast for this place.", cancellationToken);
        var daily = forecast?.Daily ?? throw new ToolException("Open-Meteo returned no forecast.");

        var forecastDays = daily.Dates.Select((date, i) => new ForecastDay(
            date,
            DescribeWeatherCode(daily.WeatherCodes.ElementAtOrDefault(i)),
            daily.MinTemperatures.ElementAtOrDefault(i),
            daily.MaxTemperatures.ElementAtOrDefault(i),
            daily.RainChances.ElementAtOrDefault(i))).ToList();

        return new ForecastResult(place.Name, place.Country ?? string.Empty, forecastDays);
    }

    /// <summary>City name -> coordinates (Open-Meteo geocoding).</summary>
    private async Task<GeoPlace> FindPlaceAsync(string city, CancellationToken cancellationToken)
    {
        var url = $"{configs.GeocodingUrl}?name={Uri.EscapeDataString(city.Trim())}&count=1&language=en";
        var response = await api.GetJsonAsync<GeocodingResponse>(url, ApiName, $"City '{city}' was not found.", cancellationToken);

        return response?.Results?.FirstOrDefault()
            ?? throw new ToolException($"City '{city}' was not found. Check the spelling or try a bigger city nearby.");
    }

    /// <summary>Always "25.07", never "25,07" (some Windows cultures use a comma).</summary>
    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Open-Meteo sends WMO weather codes (numbers). This turns them into words for the AI.</summary>
    private static string DescribeWeatherCode(int code) => code switch
    {
        0 => "clear sky",
        1 => "mainly clear",
        2 => "partly cloudy",
        3 => "overcast",
        45 or 48 => "fog",
        51 or 53 or 55 => "drizzle",
        56 or 57 => "freezing drizzle",
        61 => "light rain",
        63 => "rain",
        65 => "heavy rain",
        66 or 67 => "freezing rain",
        71 or 73 or 75 or 77 => "snow",
        80 or 81 or 82 => "rain showers",
        85 or 86 => "snow showers",
        95 => "thunderstorm",
        96 or 99 => "thunderstorm with hail",
        _ => $"weather code {code}",
    };

    // ---- What the AI receives (serialized to JSON) ----

    public record CurrentWeatherResult(
        string City, string Country, double TemperatureC, double FeelsLikeC, double HumidityPercent,
        double WindKmh, string Conditions, string LocalTime);

    public record ForecastDay(string Date, string Conditions, double MinC, double MaxC, double? RainChancePercent);

    public record ForecastResult(string City, string Country, List<ForecastDay> Days);

    // ---- What Open-Meteo sends (only the fields we use) ----

    private class GeocodingResponse
    {
        public List<GeoPlace>? Results { get; set; }
    }

    private class GeoPlace
    {
        public string Name { get; set; } = string.Empty;

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        public string? Country { get; set; }
    }

    private class ForecastResponse
    {
        public CurrentBlock? Current { get; set; }

        public DailyBlock? Daily { get; set; }
    }

    private class CurrentBlock
    {
        public string Time { get; set; } = string.Empty;

        [JsonPropertyName("temperature_2m")]
        public double Temperature { get; set; }

        [JsonPropertyName("apparent_temperature")]
        public double FeelsLike { get; set; }

        [JsonPropertyName("relative_humidity_2m")]
        public double Humidity { get; set; }

        [JsonPropertyName("wind_speed_10m")]
        public double WindSpeed { get; set; }

        [JsonPropertyName("weather_code")]
        public int WeatherCode { get; set; }
    }

    private class DailyBlock
    {
        [JsonPropertyName("time")]
        public List<string> Dates { get; set; } = [];

        [JsonPropertyName("weather_code")]
        public List<int> WeatherCodes { get; set; } = [];

        [JsonPropertyName("temperature_2m_min")]
        public List<double> MinTemperatures { get; set; } = [];

        [JsonPropertyName("temperature_2m_max")]
        public List<double> MaxTemperatures { get; set; } = [];

        [JsonPropertyName("precipitation_probability_max")]
        public List<double?> RainChances { get; set; } = [];
    }
}
