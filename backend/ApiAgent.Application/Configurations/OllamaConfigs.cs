using System.ComponentModel.DataAnnotations;

namespace ApiAgent.Application.Configurations;

/// <summary>Settings from the "Ollama" section of appsettings.json.</summary>
public class OllamaConfigs
{
    public const string SectionName = "Ollama";
    public const string HttpClientName = "ollama";

    [Required]
    public string BaseUrl { get; set; } = "http://localhost:11434";

    /// <summary>
    /// The model must support tool calling. llama3.2 does; bigger models such as
    /// "qwen2.5:7b" or "llama3.1:8b" choose tools more reliably (ollama pull ... first).
    /// </summary>
    [Required]
    public string ChatModel { get; set; } = "llama3.2";

    [Range(10, 3600)]
    public int TimeoutSeconds { get; set; } = 300;
}
