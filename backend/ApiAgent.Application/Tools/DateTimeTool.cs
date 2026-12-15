using System.ComponentModel;
using Microsoft.Extensions.AI;

namespace ApiAgent.Application.Tools;

/// <summary>
/// The current date and time. Not an external API: AI models don't know "now",
/// so even this simple function makes answers like "how many days until..." correct.
/// </summary>
public class DateTimeTool : IAgentTool
{
    public string ApiName => "Built-in (.NET)";

    public IEnumerable<AIFunction> CreateFunctions()
    {
        yield return AIFunctionFactory.Create(GetCurrentDateTime, "get_current_date_time",
            "Gets the current date, time and day of the week in a time zone.");
    }

    public DateTimeResult GetCurrentDateTime(
        [Description("IANA time zone, for example \"Asia/Dubai\", \"Europe/London\" or \"America/New_York\". Use \"UTC\" if unknown.")]
        string timeZone)
    {
        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(timeZone) ? "UTC" : timeZone.Trim());
        }
        catch (TimeZoneNotFoundException)
        {
            throw new ToolException($"Unknown time zone '{timeZone}'. Use an IANA name like Asia/Dubai.");
        }

        var utcNow = DateTime.UtcNow;
        var local = TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone);

        return new DateTimeResult(zone.Id, local.ToString("yyyy-MM-dd HH:mm"), local.DayOfWeek.ToString(), utcNow.ToString("yyyy-MM-dd HH:mm"));
    }

    public record DateTimeResult(string TimeZone, string LocalDateTime, string DayOfWeek, string UtcDateTime);
}
