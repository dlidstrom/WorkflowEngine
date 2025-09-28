namespace Workflows;

public static class LogEventTypes
{
  public const string Started = "Started";
  public const string Completed = "Completed";
  public const string Failed = "Failed";
  public const string Paused = "Paused";
  public const string Resumed = "Resumed";
  public const string Skipped = "Skipped";
  public const string ParallelStarted = "ParallelStarted";
  public const string ParallelCompleted = "ParallelCompleted";
  public const string ConditionalEvaluated = "ConditionalEvaluated";
  public const string WorkflowStarted = "WorkflowStarted";
  public const string WorkflowCompleted = "WorkflowCompleted";
  public const string WorkflowFailed = "WorkflowFailed";
  public const string EventTriggered = "EventTriggered";
}
