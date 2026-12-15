namespace ApiAgent.Application.Exceptions;

/// <summary>
/// An expected error with an HTTP status code, e.g. "Conversation not found" (404).
/// ErrorHandlingMiddleware turns it into a JSON error response.
/// </summary>
public class AppException : Exception
{
    public AppException(int statusCode, string message)
        : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }

    public static AppException NotFound(string message) => new(StatusCodes.Status404NotFound, message);

    public static AppException BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);

    public static AppException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
}
