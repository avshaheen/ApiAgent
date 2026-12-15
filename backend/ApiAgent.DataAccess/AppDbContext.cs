using ApiAgent.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ApiAgent.DataAccess;

/// <summary>
/// The EF Core database context (code-first).
/// Tables are described in the EntityConfigurations folder.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Loads every IEntityTypeConfiguration class from this project.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
