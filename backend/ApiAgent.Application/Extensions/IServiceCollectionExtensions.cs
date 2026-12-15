using ApiAgent.Application.Configurations;
using ApiAgent.Application.Services;
using ApiAgent.Application.Tools;
using ApiAgent.DataAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ApiAgent.Application.Extensions;

/// <summary>All dependency-injection registrations, grouped so Program.cs stays short.</summary>
public static class IServiceCollectionExtensions
{
    /// <summary>Reads the Ollama, Agent and ExternalApis sections of appsettings.json (and checks them at startup).</summary>
    public static IServiceCollection AddConfigs(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OllamaConfigs>()
            .Bind(configuration.GetSection(OllamaConfigs.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AgentConfigs>()
            .Bind(configuration.GetSection(AgentConfigs.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ExternalApisConfigs>()
            .Bind(configuration.GetSection(ExternalApisConfigs.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    /// <summary>PostgreSQL through EF Core.</summary>
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is missing in appsettings.Development.json.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        return services;
    }

    /// <summary>Our own services. Each interface is mapped to the class that implements it.</summary>
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        // HttpClient used to talk to Ollama
        services.AddHttpClient(OllamaConfigs.HttpClientName, (serviceProvider, client) =>
        {
            var configs = serviceProvider.GetRequiredService<IOptions<OllamaConfigs>>().Value;
            client.BaseAddress = new Uri(configs.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(configs.TimeoutSeconds);
        });

        services.AddScoped<IToolService, ToolService>();
        services.AddScoped<IAgentService, AgentService>();
        services.AddScoped<IConversationService, ConversationService>();

        return services;
    }

    /// <summary>
    /// The agent's tools. Every class registered as IAgentTool is given to the AI automatically.
    /// To add a new ability, write a new IAgentTool class and add one line here.
    /// </summary>
    public static IServiceCollection AddTools(this IServiceCollection services)
    {
        // One HttpClient for all external APIs (short timeout, a User-Agent so the APIs know who calls)
        services.AddHttpClient(ExternalApisConfigs.HttpClientName, (serviceProvider, client) =>
        {
            var configs = serviceProvider.GetRequiredService<IOptions<ExternalApisConfigs>>().Value;
            client.Timeout = TimeSpan.FromSeconds(configs.TimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ApiAgent-learning-project/1.0");
        });
        services.AddScoped<IExternalApiClient, ExternalApiClient>();

        services.AddScoped<IAgentTool, WeatherTool>();
        services.AddScoped<IAgentTool, CurrencyTool>();
        services.AddScoped<IAgentTool, CountryTool>();
        services.AddScoped<IAgentTool, HolidayTool>();
        services.AddScoped<IAgentTool, DateTimeTool>();

        return services;
    }
}
