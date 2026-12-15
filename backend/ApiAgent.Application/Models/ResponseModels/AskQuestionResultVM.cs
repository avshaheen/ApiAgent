namespace ApiAgent.Application.Models.ResponseModels;

/// <summary>Returned by POST api/conversations/{id}/messages.</summary>
public class AskQuestionResultVM
{
    public MessageVM UserMessage { get; set; } = null!;

    public MessageVM AssistantMessage { get; set; } = null!;

    public string ConversationTitle { get; set; } = string.Empty;
}
