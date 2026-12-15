using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApiAgent.Application.Configurations;

namespace ApiAgent.Application.Tools;

/// <summary>The one place where tools call external HTTP APIs. Turns every kind of failure into a ToolException.</summary>
public interface IExternalApiClient
{
    /// <summary>
    /// GETs the url and reads the JSON into T.
    /// Returns null when the API answers "no content" (204). Throws ToolException with notFoundMessage on 404.
    /// </summary>
    Task<T?> GetJsonAsync<T>(string url, string apiName, string notFoundMessage, CancellationToken cancellationToken);
}

public class ExternalApiClient : IExternalApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory httpClientFactory;
    private readonly ILogger<ExternalApiClient> logger;

    public ExternalApiClient(IHttpClientFactory httpClientFactory, ILogger<ExternalApiClient> logger)
    {
        this.httpClientFactory = httpClientFactory;
        this.logger = logger;
    }

    public async Task<T?> GetJsonAsync<T>(string url, string apiName, string notFoundMessage, CancellationToken cancellationToken)
    {
        var http = httpClientFactory.CreateClient(ExternalApisConfigs.HttpClientName);
        logger.LogInformation("Calling {Api}: GET {Url}", apiName, url);

        try
        {
            using var response = await http.GetAsync(url, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NoContent)
            {
                return default;
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new ToolException(notFoundMessage);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new ToolException($"{apiName} answered with HTTP {(int)response.StatusCode}. Try again later.");
            }

            return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "{Api} is not reachable", apiName);
            throw new ToolException($"{apiName} is not reachable right now.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ToolException($"{apiName} did not answer in time.");
        }
        catch (JsonException)
        {
            throw new ToolException($"{apiName} sent an answer that could not be read.");
        }
    }
}
