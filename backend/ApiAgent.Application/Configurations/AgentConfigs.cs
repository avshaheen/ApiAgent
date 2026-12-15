using System.ComponentModel.DataAnnotations;

namespace ApiAgent.Application.Configurations;

/// <summary>Settings from the "Agent" section of appsettings.json.</summary>
public class AgentConfigs
{
    public const string SectionName = "Agent";

    /// <summary>
    /// How many times in a row the AI may ask for tools before it must answer.
    /// Stops endless loops (AI calls tool -> reads result -> calls tool -> ...).
    /// </summary>
    [Range(1, 20)]
    public int MaxToolRounds { get; set; } = 5;

    /// <summary>How many earlier messages are sent with the question, so follow-ups make sense.</summary>
    [Range(0, 20)]
    public int HistoryMessages { get; set; } = 6;
}
