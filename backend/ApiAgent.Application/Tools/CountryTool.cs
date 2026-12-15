using System.ComponentModel;
using ApiAgent.Application.Configurations;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace ApiAgent.Application.Tools;

/// <summary>Facts about a country from REST Countries.</summary>
public class CountryTool : IAgentTool
{
    private const string Fields = "name,cca2,capital,region,subregion,population,area,currencies,languages,timezones";

    private readonly IExternalApiClient api;
    private readonly ExternalApisConfigs configs;

    public CountryTool(IExternalApiClient api, IOptions<ExternalApisConfigs> options)
    {
        this.api = api;
        configs = options.Value;
    }

    public string ApiName => "REST Countries";

    public IEnumerable<AIFunction> CreateFunctions()
    {
        yield return AIFunctionFactory.Create(GetCountryInfoAsync, "get_country_info",
            "Gets facts about a country: capital, population, area, region, currencies (with codes), languages, " +
            "time zones and its 2-letter country code.");
    }

    public async Task<CountryResult> GetCountryInfoAsync(
        [Description("Country name in English, for example \"Japan\" or \"United Arab Emirates\".")] string country,
        CancellationToken cancellationToken)
    {
        var url = $"{configs.CountriesUrl}/{Uri.EscapeDataString(country.Trim())}?fields={Fields}";
        var matches = await api.GetJsonAsync<List<CountryResponse>>(url, ApiName, $"Country '{country}' was not found.", cancellationToken);

        if (matches is null || matches.Count == 0)
        {
            throw new ToolException($"Country '{country}' was not found.");
        }

        // "India" also matches "British Indian Ocean Territory": prefer an exact name match.
        var match = matches.FirstOrDefault(c => c.Name.Common.Equals(country.Trim(), StringComparison.OrdinalIgnoreCase))
                    ?? matches[0];

        return new CountryResult(
            match.Name.Common,
            match.Name.Official,
            match.Cca2,
            match.Capital,
            match.Region,
            match.Subregion ?? string.Empty,
            match.Population,
            match.Area,
            match.Currencies.Select(c => $"{c.Key} ({c.Value.Name}, {c.Value.Symbol})").ToList(),
            match.Languages.Values.ToList(),
            match.Timezones);
    }

    // ---- What the AI receives ----

    public record CountryResult(
        string Name, string OfficialName, string CountryCode, List<string> Capital, string Region, string Subregion,
        long Population, double AreaKm2, List<string> Currencies, List<string> Languages, List<string> TimeZones);

    // ---- What REST Countries sends ----

    private class CountryResponse
    {
        public CountryName Name { get; set; } = new();

        public string Cca2 { get; set; } = string.Empty;

        public List<string> Capital { get; set; } = [];

        public string Region { get; set; } = string.Empty;

        public string? Subregion { get; set; }

        public long Population { get; set; }

        public double Area { get; set; }

        public Dictionary<string, CurrencyInfo> Currencies { get; set; } = new();

        public Dictionary<string, string> Languages { get; set; } = new();

        public List<string> Timezones { get; set; } = [];
    }

    private class CountryName
    {
        public string Common { get; set; } = string.Empty;

        public string Official { get; set; } = string.Empty;
    }

    private class CurrencyInfo
    {
        public string Name { get; set; } = string.Empty;

        public string Symbol { get; set; } = string.Empty;
    }
}
