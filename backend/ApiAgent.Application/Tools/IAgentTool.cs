using Microsoft.Extensions.AI;

namespace ApiAgent.Application.Tools;

/// <summary>
/// A group of functions the AI may call. To give the agent a new ability:
///   1. write a class that implements this interface (see WeatherTool for an example)
///   2. register it in IServiceCollectionExtensions.AddTools
/// Nothing else changes: the agent and the Tools page pick it up automatically (Open/Closed principle).
/// </summary>
public interface IAgentTool
{
    /// <summary>The external API behind these functions, shown on the Tools page.</summary>
    string ApiName { get; }

    /// <summary>
    /// The functions, described for the AI. AIFunctionFactory reads the method's parameters and
    /// their [Description] attributes and builds the JSON schema the model sees.
    /// </summary>
    IEnumerable<AIFunction> CreateFunctions();
}
