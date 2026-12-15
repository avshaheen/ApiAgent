using ApiAgent.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApiAgent.DataAccess.EntityConfigurations;

public class MessageConfigs : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Content).IsRequired();

        // The tool calls are saved in one JSON column instead of a separate table.
        builder.OwnsMany(m => m.ToolCalls, toolCalls => toolCalls.ToJson());

        builder.HasIndex(m => new { m.ConversationId, m.CreatedAt });
    }
}
