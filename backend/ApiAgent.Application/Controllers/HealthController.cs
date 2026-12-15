using ApiAgent.Application.Services;
using ApiAgent.DataAccess;
using Microsoft.AspNetCore.Mvc;

namespace ApiAgent.Application.Controllers;

/// <summary>Quick check that the database and Ollama can be reached. Open /api/health in the browser.</summary>
[Route("api/[controller]")]
[ApiController]
public class HealthController : ControllerBase
{
    private readonly AppDbContext dbContext;
    private readonly IAgentService agentService;

    public HealthController(AppDbContext dbContext, IAgentService agentService)
    {
        this.dbContext = dbContext;
        this.agentService = agentService;
    }

    // GET api/health
    [HttpGet]
    public async Task<object> Get(CancellationToken cancellationToken)
    {
        var databaseOk = await dbContext.Database.CanConnectAsync(cancellationToken);
        var ollamaOk = await agentService.IsAvailableAsync(cancellationToken);

        return new
        {
            database = databaseOk ? "OK" : "NOT REACHABLE - is PostgreSQL running?",
            ollama = ollamaOk ? "OK" : "NOT REACHABLE - is the Ollama app running?",
        };
    }
}
