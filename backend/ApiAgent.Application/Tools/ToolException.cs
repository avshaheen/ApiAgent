namespace ApiAgent.Application.Tools;

/// <summary>
/// A problem the AI should be told about, e.g. "City 'Dubay' was not found."
/// The message goes back to the AI as the tool result, so it can try again or explain it to the user.
/// </summary>
public class ToolException : Exception
{
    public ToolException(string message)
        : base(message)
    {
    }
}
