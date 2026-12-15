using System.ComponentModel;
using System.Text.Json.Serialization;
using ApiAgent.Application.Configurations;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace ApiAgent.Application.Tools;

/// <summary>Currency conversion with ExchangeRate-API's open endpoint (rates are updated once a day).</summary>
public class CurrencyTool : IAgentTool
{
    private readonly IExternalApiClient api;
    private readonly ExternalApisConfigs configs;

    public CurrencyTool(IExternalApiClient api, IOptions<ExternalApisConfigs> options)
    {
        this.api = api;
        configs = options.Value;
    }

    public string ApiName => "ExchangeRate-API";

    public IEnumerable<AIFunction> CreateFunctions()
    {
        yield return AIFunctionFactory.Create(ConvertCurrencyAsync, "convert_currency",
            "Converts an amount of money from one currency to another using today's exchange rate.");
    }

    public async Task<ConversionResult> ConvertCurrencyAsync(
        [Description("The amount of money, for example 250.")] decimal amount,
        [Description("Currency to convert FROM, as a 3-letter code, for example USD, EUR, AED, INR.")] string fromCurrency,
        [Description("Currency to convert TO, as a 3-letter code.")] string toCurrency,
        CancellationToken cancellationToken)
    {
        var from = fromCurrency.Trim().ToUpperInvariant();
        var to = toCurrency.Trim().ToUpperInvariant();

        var url = $"{configs.ExchangeRatesUrl}/{Uri.EscapeDataString(from)}";
        var response = await api.GetJsonAsync<RatesResponse>(url, ApiName, $"Unknown currency code '{from}'.", cancellationToken);

        if (response is null || response.Result != "success")
        {
            throw new ToolException($"Unknown currency code '{from}'. Use a 3-letter code like USD.");
        }

        if (!response.Rates.TryGetValue(to, out var rate))
        {
            throw new ToolException($"Unknown currency code '{to}'. Use a 3-letter code like EUR.");
        }

        return new ConversionResult(amount, from, to, rate, Math.Round(amount * rate, 2), response.LastUpdate);
    }

    // ---- What the AI receives ----

    public record ConversionResult(decimal Amount, string From, string To, decimal Rate, decimal ConvertedAmount, string RatesUpdatedAt);

    // ---- What the API sends ----

    private class RatesResponse
    {
        public string Result { get; set; } = string.Empty;

        [JsonPropertyName("time_last_update_utc")]
        public string LastUpdate { get; set; } = string.Empty;

        public Dictionary<string, decimal> Rates { get; set; } = new();
    }
}
