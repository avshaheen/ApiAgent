using ApiAgent.Application.Models.RequestModels;
using ApiAgent.Application.Models.ResponseModels;
using ApiAgent.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace ApiAgent.Application.Controllers;

/// <summary>Chats with the agent. Used by the "Chat" page.</summary>
[Route("api/[controller]")]
[ApiController]
public class ConversationsController : ControllerBase
{
    private readonly IConversationService conversationService;
    private readonly IAgentService agentService;

    public ConversationsController(IConversationService conversationService, IAgentService agentService)
    {
        this.conversationService = conversationService;
        this.agentService = agentService;
    }

    // GET api/conversations
    [HttpGet]
    public Task<List<ConversationVM>> GetAll(CancellationToken cancellationToken)
        => conversationService.GetAllAsync(cancellationToken);

    // GET api/conversations/{id}
    [HttpGet("{id:guid}")]
    public Task<ConversationDetailVM> GetById(Guid id, CancellationToken cancellationToken)
        => conversationService.GetByIdAsync(id, cancellationToken);

    // POST api/conversations
    [HttpPost]
    public Task<ConversationVM> Create(CancellationToken cancellationToken)
        => conversationService.CreateAsync(cancellationToken);

    // DELETE api/conversations/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await conversationService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    // POST api/conversations/{id}/messages   { "content": "What's the weather in Dubai?" }
    [HttpPost("{id:guid}/messages")]
    public Task<AskQuestionResultVM> Ask(Guid id, AskQuestionVM model, CancellationToken cancellationToken)
        => agentService.AskAsync(id, model, cancellationToken);
}
