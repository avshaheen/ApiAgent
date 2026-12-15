using ApiAgent.Application.Models.ResponseModels;
using ApiAgent.Application.Tools;
using Microsoft.Extensions.AI;

namespace ApiAgent.Application.Services;

/// <summary>Collects the functions of every registered IAgentTool.</summary>
public interface IToolService
{
    /// <summary>The functions given to the AI with every question.</summary>
    List<AIFunction> GetFunctions();

    /// <summary>The same functions described for the Tools page.</summary>
    List<ToolVM> GetAll();
}

public class ToolService : IToolService
{
    private readonly IEnumerable<IAgentTool> tools;

    /// <summary>DI gives us ALL classes registered as IAgentTool (see IServiceCollectionExtensions.AddTools).</summary>
    public ToolService(IEnumerable<IAgentTool> tools)
    {
        this.tools = tools;
    }

    public List<AIFunction> GetFunctions()
        => tools.SelectMany(tool => tool.CreateFunctions()).ToList();

    public List<ToolVM> GetAll()
        => tools.SelectMany(tool => tool.CreateFunctions().Select(function => new ToolVM
        {
            Name = function.Name,
            Description = function.Description,
            ApiName = tool.ApiName,
            Parameters = function.JsonSchema,
        })).ToList();
}
