namespace Workflows;

public class LogEntry
{
  public DateTime Timestamp { get; } = DateTime.UtcNow;
  public required string StepName { get; init; }
  public required string EventType { get; init; } // Started, Completed, Failed, Paused, etc.
  public string? Message { get; init; }
  public TimeSpan? Duration { get; init; }
  public required Properties Properties { get; init; }
  public required string WorkflowEngineName { get; init; }
  public required string WorkflowName { get; init; }
  public int StepIndex { get; init; }

  public override string ToString()
  {
    List<string> parts =
    [
      $"[{Timestamp:HH:mm:ss.fff}]",
          WorkflowName,
          $"Step[{StepIndex}]",
          StepName,
          EventType
    ];

    if (!string.IsNullOrEmpty(Message))
    {
      parts.Add($"- {Message}");
    }

    if (Duration.HasValue)
    {
      parts.Add($"({Duration.Value.TotalMilliseconds:F0}ms)");
    }

    return string.Join(" ", parts);
  }
}
