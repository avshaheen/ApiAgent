namespace ApiAgent.Domain.Entities;

/// <summary>One chat with the agent.</summary>
public class Conversation
{
    public Guid Id { get; set; }

    public string Title { get; set; } = "New chat";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<Message> Messages { get; set; } = [];
}
