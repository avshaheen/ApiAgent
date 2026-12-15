using System.Text.Json;
using ApiAgent.Application.Configurations;
using ApiAgent.Application.Exceptions;
using ApiAgent.Application.Models.RequestModels;
using ApiAgent.Application.Models.ResponseModels;
using ApiAgent.DataAccess;
using ApiAgent.Domain.Entities;
using ApiAgent.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OllamaSharp;

namespace ApiAgent.Application.Services;

/// <summary>
/// The agent. One question can take several rounds:
///   1. We send the question + the list of tools to the AI.
///   2. The AI answers "please call get_country_info(country: Japan)" instead of text.
///   3. FunctionInvokingChatClient runs that C# method (which calls the external API)
///      and sends the result back to the AI.
///   4. Steps 2-3 repeat (up to Agent:MaxToolRounds) until the AI writes a normal text answer.
/// </summary>
public interface IAgentService
{
    Task<AskQuestionResultVM> AskAsync(Guid conversationId, AskQuestionVM model, CancellationToken cancellationToken);

    /// <summary>Checks that Ollama is running.</summary>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken);
}

public class AgentService : IAgentService
{
    /// <summary>Tool results are saved for the "steps" view; very long ones are cut.</summary>
    private const int MaxSavedResultLength = 3000;

    private const string NoAnswer = "Sorry, I couldn't put an answer together. Please try asking in a different way.";

    private readonly AppDbContext dbContext;
    private readonly IToolService toolService;
    private readonly IHttpClientFactory httpClientFactory;
    private readonly AgentConfigs configs;
    private readonly ILogger<AgentService> logger;
    private readonly IChatClient chatClient;

    public AgentService(
        AppDbContext dbContext,
        IToolService toolService,
        IHttpClientFactory httpClientFactory,
        IOptions<OllamaConfigs> ollamaOptions,
        IOptions<AgentConfigs> agentOptions,
        ILoggerFactory loggerFactory,
        ILogger<AgentService> logger)
    {
        this.dbContext = dbContext;
        this.toolService = toolService;
        this.httpClientFactory = httpClientFactory;
        configs = agentOptions.Value;
        this.logger = logger;

        var ollama = new OllamaApiClient(httpClientFactory.CreateClient(OllamaConfigs.HttpClientName), ollamaOptions.Value.ChatModel);

        // UseFunctionInvocation adds the "agent loop" (steps 2-4 above) around the Ollama client.
        chatClient = new ChatClientBuilder(ollama)
            .UseFunctionInvocation(loggerFactory, invoker =>
            {
                invoker.MaximumIterationsPerRequest = configs.MaxToolRounds;
                invoker.IncludeDetailedErrors = true; // the AI sees ToolException messages like "City not found"
            })
            .Build();
    }

    /// <summary>The rules for the AI (the "system prompt"). The date is included because models don't know "today".</summary>
    private static string Instructions =>
        $"""
        You are a helpful assistant that answers with live data from tools.
        Today is {DateTime.UtcNow:dddd d MMMM yyyy} (UTC).
        Rules:
        - For weather, exchange rates, country facts, public holidays or the current time, ALWAYS call a tool. Never guess live data.
        - You may call several tools one after another. Example: get_country_info to find a country's currency code, then convert_currency.
        - If a tool returns an error, fix the arguments and try again, or explain the problem simply.
        - If no tool fits the question, answer briefly from your own knowledge and say that it is not live data.
        - Keep answers short and friendly, and say where the data comes from (for example "according to Open-Meteo").
        """;

    public async Task<AskQuestionResultVM> AskAsync(Guid conversationId, AskQuestionVM model, CancellationToken cancellationToken)
    {
        var question = model.Content.Trim();

        var conversation = await dbContext.Conversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken)
            ?? throw AppException.NotFound("Conversation not found.");

        // 1. The messages for the AI: rules + recent chat + the new question
        var messages = new List<ChatMessage> { new(ChatRole.System, Instructions) };
        messages.AddRange(conversation.Messages
            .OrderBy(m => m.CreatedAt)
            .TakeLast(configs.HistoryMessages)
            .Select(m => new ChatMessage(m.Role == MessageRole.User ? ChatRole.User : ChatRole.Assistant, m.Content)));
        messages.Add(new ChatMessage(ChatRole.User, question));

        // 2. Ask, with the tools. The whole tool-calling loop happens inside this one call.
        var options = new ChatOptions
        {
            Tools = [.. toolService.GetFunctions()],
            Temperature = 0.2f,
        };
        var response = await chatClient.GetResponseAsync(messages, options, cancellationToken);

        // 3. response.Messages holds every step: the AI's tool requests and the tool results.
        var toolCalls = ReadToolCalls(response);
        var answer = string.IsNullOrWhiteSpace(response.Text) ? NoAnswer : response.Text.Trim();

        logger.LogInformation("Answered \"{Question}\" using {Count} tool calls: {Tools}",
            question, toolCalls.Count, string.Join(", ", toolCalls.Select(t => t.ToolName)));

        // 4. Save the question and the answer (with its tool calls)
        var now = DateTime.UtcNow;
        var userMessage = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = MessageRole.User,
            Content = question,
            CreatedAt = now,
        };
        var assistantMessage = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = MessageRole.Assistant,
            Content = answer,
            ToolCalls = toolCalls,
            CreatedAt = now.AddMilliseconds(1), // keeps the answer after the question when sorting
        };
        dbContext.Messages.AddRange(userMessage, assistantMessage);

        if (conversation.Messages.Count == 0)
        {
            conversation.Title = question.Length <= 60 ? question : question[..60].TrimEnd() + "…";
        }

        conversation.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AskQuestionResultVM
        {
            UserMessage = MessageVM.FromEntity(userMessage),
            AssistantMessage = MessageVM.FromEntity(assistantMessage),
            ConversationTitle = conversation.Title,
        };
    }

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken)
    {
        try
        {
            var http = httpClientFactory.CreateClient(OllamaConfigs.HttpClientName);
            using var response = await http.GetAsync("api/tags", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    /// <summary>Pairs every FunctionCallContent (what the AI asked for) with its FunctionResultContent (what came back).</summary>
    private static List<ToolCall> ReadToolCalls(ChatResponse response)
    {
        var contents = response.Messages.SelectMany(m => m.Contents).ToList();
        var results = contents.OfType<FunctionResultContent>().ToList();

        return contents.OfType<FunctionCallContent>().Select(call =>
        {
            var result = results.FirstOrDefault(r => r.CallId == call.CallId);
            var resultText = result?.Exception?.Message
                             ?? (result?.Result is string text ? text : JsonSerializer.Serialize(result?.Result, AIJsonUtilities.DefaultOptions));

            return new ToolCall
            {
                ToolName = call.Name,
                Arguments = JsonSerializer.Serialize(call.Arguments, AIJsonUtilities.DefaultOptions),
                Result = resultText.Length <= MaxSavedResultLength ? resultText : resultText[..MaxSavedResultLength] + "…",
                Failed = result is null || result.Exception is not null,
            };
        }).ToList();
    }
}
