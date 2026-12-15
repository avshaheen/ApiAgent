using System.ComponentModel.DataAnnotations;

namespace ApiAgent.Application.Configurations;

/// <summary>Settings from the "ExternalApis" section: the free public APIs the tools call (no API keys needed).</summary>
public class ExternalApisConfigs
{
    public const string SectionName = "ExternalApis";
    public const string HttpClientName = "external-apis";

    /// <summary>If an API doesn't answer in time, the tool reports an error to the AI instead of hanging.</summary>
    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 15;

    /// <summary>Open-Meteo: city name -> latitude/longitude.</summary>
    [Required]
    public string GeocodingUrl { get; set; } = string.Empty;

    /// <summary>Open-Meteo: weather for a latitude/longitude.</summary>
    [Required]
    public string WeatherUrl { get; set; } = string.Empty;

    /// <summary>ExchangeRate-API open access (rates once a day).</summary>
    [Required]
    public string ExchangeRatesUrl { get; set; } = string.Empty;

    /// <summary>REST Countries.</summary>
    [Required]
    public string CountriesUrl { get; set; } = string.Empty;

    /// <summary>Nager.Date public holidays.</summary>
    [Required]
    public string HolidaysUrl { get; set; } = string.Empty;
}
