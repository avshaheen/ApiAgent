using ApiAgent.Domain.Entities;
using ApiAgent.Domain.Enums;

namespace ApiAgent.Application.Models.ResponseModels;

public class MessageVM
{
    public Guid Id { get; set; }

    public MessageRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    /// <summary>The "thinking steps": every external API the agent called for this answer.</summary>
    public List<ToolCallVM> ToolCalls { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public static MessageVM FromEntity(Message message) => new()
    {
        Id = message.Id,
        Role = message.Role,
        Content = message.Content,
        ToolCalls = message.ToolCalls.Select(t => new ToolCallVM
        {
            ToolName = t.ToolName,
            Arguments = t.Arguments,
            Result = t.Result,
            Failed = t.Failed,
        }).ToList(),
        CreatedAt = message.CreatedAt,
    };
}

public class ToolCallVM
{
    public string ToolName { get; set; } = string.Empty;

    public string Arguments { get; set; } = string.Empty;

    public string Result { get; set; } = string.Empty;

    public bool Failed { get; set; }
}
