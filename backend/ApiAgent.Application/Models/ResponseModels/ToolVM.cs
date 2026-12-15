using System.Text.Json;

namespace ApiAgent.Application.Models.ResponseModels;

/// <summary>A function the AI can call, exactly as the AI sees it. Shown on the Tools page.</summary>
public class ToolVM
{
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>The external API behind it.</summary>
    public string ApiName { get; set; } = string.Empty;

    /// <summary>The JSON schema of the parameters, made by AIFunctionFactory from the C# method.</summary>
    public JsonElement Parameters { get; set; }
}
