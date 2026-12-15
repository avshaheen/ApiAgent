using ApiAgent.Domain.Enums;

namespace ApiAgent.Domain.Entities;

/// <summary>One message: a question from the user or an answer from the agent.</summary>
public class Message
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public Conversation Conversation { get; set; } = null!;

    public MessageRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    /// <summary>The tools (external APIs) the agent called to write this answer (saved as JSON).</summary>
    public List<ToolCall> ToolCalls { get; set; } = [];

    public DateTime CreatedAt { get; set; }
}

/// <summary>One tool call: which tool, with which arguments, and what came back.</summary>
public class ToolCall
{
    public string ToolName { get; set; } = string.Empty;

    /// <summary>The arguments the AI chose, as JSON, e.g. {"city":"Dubai"}.</summary>
    public string Arguments { get; set; } = string.Empty;

    /// <summary>What the tool returned, as JSON (shortened), or the error message.</summary>
    public string Result { get; set; } = string.Empty;

    public bool Failed { get; set; }
}
