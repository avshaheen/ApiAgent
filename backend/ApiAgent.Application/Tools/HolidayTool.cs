using System.ComponentModel;
using ApiAgent.Application.Configurations;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace ApiAgent.Application.Tools;

/// <summary>Public holidays from Nager.Date (covers about 120 countries, not all).</summary>
public class HolidayTool : IAgentTool
{
    private readonly IExternalApiClient api;
    private readonly ExternalApisConfigs configs;

    public HolidayTool(IExternalApiClient api, IOptions<ExternalApisConfigs> options)
    {
        this.api = api;
        configs = options.Value;
    }

    public string ApiName => "Nager.Date";

    public IEnumerable<AIFunction> CreateFunctions()
    {
        yield return AIFunctionFactory.Create(GetPublicHolidaysAsync, "get_public_holidays",
            "Lists the official public holidays of a country in a year. Needs the 2-letter country code " +
            "(use get_country_info first if you don't know it).");
    }

    public async Task<HolidaysResult> GetPublicHolidaysAsync(
        [Description("2-letter ISO country code, for example DE, US, GB, FR.")] string countryCode,
        [Description("The year, for example 2026.")] int year,
        CancellationToken cancellationToken)
    {
        var code = countryCode.Trim().ToUpperInvariant();
        var url = $"{configs.HolidaysUrl}/{year}/{Uri.EscapeDataString(code)}";
        var holidays = await api.GetJsonAsync<List<HolidayResponse>>(url, ApiName,
            $"Nager.Date has no holiday data for country code '{code}'.", cancellationToken);

        if (holidays is null || holidays.Count == 0)
        {
            throw new ToolException($"Nager.Date has no holiday data for country code '{code}' in {year}.");
        }

        return new HolidaysResult(code, year, holidays.Select(h => new Holiday(h.Date, h.Name, h.LocalName)).ToList());
    }

    // ---- What the AI receives ----

    public record Holiday(string Date, string Name, string LocalName);

    public record HolidaysResult(string CountryCode, int Year, List<Holiday> Holidays);

    // ---- What Nager.Date sends ----

    private class HolidayResponse
    {
        public string Date { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string LocalName { get; set; } = string.Empty;
    }
}
