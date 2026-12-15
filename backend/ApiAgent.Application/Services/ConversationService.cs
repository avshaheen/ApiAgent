using ApiAgent.Application.Exceptions;
using ApiAgent.Application.Models.ResponseModels;
using ApiAgent.DataAccess;
using ApiAgent.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ApiAgent.Application.Services;

/// <summary>The chat list: create, read, delete.</summary>
public interface IConversationService
{
    Task<List<ConversationVM>> GetAllAsync(CancellationToken cancellationToken);

    Task<ConversationDetailVM> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<ConversationVM> CreateAsync(CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}

public class ConversationService : IConversationService
{
    private readonly AppDbContext dbContext;

    public ConversationService(AppDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<List<ConversationVM>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Conversations
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new ConversationVM
            {
                Id = c.Id,
                Title = c.Title,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ConversationDetailVM> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var conversation = await dbContext.Conversations
            .AsNoTracking()
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw AppException.NotFound("Conversation not found.");

        return ConversationDetailVM.FromEntityWithMessages(conversation);
    }

    public async Task<ConversationVM> CreateAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var conversation = new Conversation { Id = Guid.NewGuid(), CreatedAt = now, UpdatedAt = now };

        dbContext.Conversations.Add(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ConversationVM.FromEntity(conversation);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await dbContext.Conversations.Where(c => c.Id == id).ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            throw AppException.NotFound("Conversation not found.");
        }
    }
}
