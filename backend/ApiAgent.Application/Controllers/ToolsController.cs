using ApiAgent.Application.Models.ResponseModels;
using ApiAgent.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace ApiAgent.Application.Controllers;

/// <summary>Lists the tools exactly as the AI sees them. Used by the "Tools" page.</summary>
[Route("api/[controller]")]
[ApiController]
public class ToolsController : ControllerBase
{
    private readonly IToolService toolService;

    public ToolsController(IToolService toolService)
    {
        this.toolService = toolService;
    }

    // GET api/tools
    [HttpGet]
    public List<ToolVM> GetAll() => toolService.GetAll();
}
