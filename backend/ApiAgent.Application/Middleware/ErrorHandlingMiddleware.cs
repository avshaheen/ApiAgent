using ApiAgent.Application.Exceptions;

namespace ApiAgent.Application.Middleware;

/// <summary>
/// Catches exceptions from controllers/services and returns a JSON error:
/// { "title": "...", "status": 404, "detail": "Conversation not found." }
/// </summary>
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate next;
    private readonly ILogger<ErrorHandlingMiddleware> logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        this.next = next;
        this.logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            await WriteErrorAsync(context, ex.StatusCode, ex.Message);
        }
        catch (HttpRequestException ex)
        {
            // The only outside HTTP service we call is Ollama.
            logger.LogError(ex, "Could not reach Ollama");
            await WriteErrorAsync(context, StatusCodes.Status503ServiceUnavailable, "The AI is not reachable. Is the Ollama app running?");
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The browser cancelled the request; nothing to send.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, "Something went wrong. Check the API logs.");
        }
    }

    private static Task WriteErrorAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(new
        {
            title = statusCode >= 500 ? "Server error" : "Request failed",
            status = statusCode,
            detail = message,
        });
    }
}
