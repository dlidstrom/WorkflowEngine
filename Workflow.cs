using System.Text.Json;
using System.Text.Json.Serialization;

namespace Workflows;

public class Workflow(
  string name,
  ICollection<WorkflowStepBase> steps,
  ICollection<(WorkflowConditionFunc condition, WorkflowStepBase errorStep)> errorHandlers,
  ICollection<IStepObserver> observers)
{
  private static readonly JsonSerializerOptions JsonSerializerOptions = new(JsonSerializerOptions.Web)
  {
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Converters =
      {
        new PropertiesJsonConverter()
      }
  };

  public string Name { get; } = name;

  public Workflow Build()
  {
    return this;
  }

  internal async Task<WorkflowResult> ExecuteAsync(WorkflowContext context, CancellationToken cancellationToken)
  {
    foreach ((WorkflowStepBase step, int i) in steps.Select((step, i) => (step, i)))
    {
      try
      {
        cancellationToken.ThrowIfCancellationRequested();
        WorkflowResult? result = null;
        context.CurrentStepIndex = i;
        context.CurrentStepName = step.Name;
        context.LogStepStarted("Starting");
        foreach (IStepObserver observer in observers)
        {
          observer.OnStepBegin(step, context);
        }

        try
        {
          HashSet<string> missingProperties =
          [
            ..
            from prop in step.RequiredProperties
            where !context.HasProperty(prop)
            select prop.Key
          ];
          if (missingProperties.Count != 0)
          {
            return WorkflowResult.Failure(context, $"Step {step.Name} is missing required properties: {string.Join(", ", missingProperties)}");
          }

          context.NewProperties();
          result = await step.RunStepWithTimeout(context, cancellationToken);

          HashSet<string> missingProducedProperties =
          [
            ..
            from prop in step.ProducedProperties
            where !context.HasProperty(prop)
            select prop.Key
          ];
          if (missingProducedProperties.Count != 0)
          {
            return WorkflowResult.Failure(context, $"Step {step.Name} is missing produced properties: {string.Join(", ", missingProducedProperties)}");
          }

          if (result.IsSuccess)
          {
            context.LogStepCompleted("Completed");
            continue;
          }

          context.LogStepFailed(
            result.ErrorMessage ?? "Failed",
            result.Exception);
          foreach ((WorkflowConditionFunc condition, WorkflowStepBase errorWorkflow) in errorHandlers)
          {
            if (!condition(result.Context))
            {
              continue;
            }

            context.LogStepCompleted($"Switching to error workflow: {errorWorkflow.Name}");
            WorkflowResult errorResult = await errorWorkflow.RunStepWithTimeout(context, cancellationToken);
            return errorResult;
          }

          return result;
        }
        finally
        {
          foreach (IStepObserver observer in observers)
          {
            observer.OnStepEnd(step, context, result);
          }
        }
      }
      catch (OperationCanceledException)
      {
        context.LogEvent(LogEventTypes.WorkflowFailed, "Workflow canceled");
      }
    }

    return WorkflowResult.Success(context);
  }

  public void CreateSummary(WorkflowResult result, Stream stream)
  {
    // Analyze structured execution log
    Console.WriteLine("\n=== WORKFLOW EXECUTION ANALYSIS ===");

    // Show step durations
    Console.WriteLine("\nStep Performance:");
    List<LogEntry> completedSteps = result.Context.GetLogsByEventType(LogEventTypes.Completed);
    foreach (LogEntry? step in completedSteps.Where(s => s.Duration.HasValue))
    {
      Console.WriteLine($"  {step.StepName}: {step.Duration!.Value.TotalMilliseconds:F0}ms");
    }

    // Show failed steps (if any)
    List<LogEntry> failedSteps = result.Context.GetFailedSteps();
    if (failedSteps.Count != 0)
    {
      Console.WriteLine("\nFailed Steps:");
      foreach (LogEntry failure in failedSteps)
      {
        Console.WriteLine($"  {failure.StepName}: {failure.Message}");
        if (failure.Properties.TryGet("exception", out object? value))
        {
          Console.WriteLine($"    Exception: {value}");
        }
      }
    }

    // Show parallel execution details
    List<LogEntry> parallelSteps = result.Context.GetLogsByEventType(LogEventTypes.ParallelStarted);
    if (parallelSteps.Count != 0)
    {
      Console.WriteLine("\nParallel Execution:");
      foreach (LogEntry parallel in parallelSteps)
      {
        if (!parallel.Properties.TryGet("parallelSteps", out string[]? steps))
        {
          continue;
        }

        Console.WriteLine($"  {parallel.StepName}: Ran {steps!.Length} steps in parallel");
        Console.WriteLine($"    Steps: {string.Join(", ", steps)}");
      }
    }

    // Show conditional evaluations
    List<LogEntry> conditionalSteps = result.Context.GetLogsByEventType(LogEventTypes.ConditionalEvaluated);
    if (conditionalSteps.Count != 0)
    {
      Console.WriteLine("\nConditional Steps:");
      foreach (LogEntry conditional in conditionalSteps)
      {
        string cs = "unknown";
        if (conditional.Properties.TryGet(WorkflowProperties.ConditionResult, out bool conditionResult))
        {
          cs = conditionResult.ToString().ToLowerInvariant();
        }

        string br = "unknown";
        if (conditional.Properties.TryGet(WorkflowProperties.BranchTaken, out bool branchTaken))
        {
          br = branchTaken.ToString().ToLowerInvariant();
        }

        Console.WriteLine($"  {conditional.StepName}: Condition={cs}, Branch={br}");
      }
    }

    // Show workflow timeline
    Console.WriteLine("\nExecution Timeline:");
    foreach (LogEntry? logEntry in result.Context.ExecutionLog.OrderBy(l => l.Timestamp))
    {
      Console.WriteLine($"  {logEntry}");
    }

    // Export detailed log to JSON for external analysis
    Console.WriteLine("\n=== DETAILED LOG (JSON) ===");
    var detailedLog = new
    {
      WorkflowName = Name,
      result.Context.WorkflowId,
      Design = GetRepresentation(),
      result.IsSuccess,
      Error = result.IsSuccess
        ? null
        : new
        {
          Exception = result.Exception?.GetType().FullName,
          result.ErrorMessage,
          result.Exception?.StackTrace,
          result.Exception?.Data
        },
      TotalDuration = result.Context.ExecutionLog.LastOrDefault()?.Timestamp -
                        result.Context.ExecutionLog.FirstOrDefault()?.Timestamp,
      ExecutionLog = result.Context.ExecutionLog.Select(log => new
      {
        log.StepIndex,
        log.StepName,
        log.Timestamp,
        log.EventType,
        log.Message,
        DurationMs = log.Duration?.TotalMilliseconds,
        log.Properties
      })
    };

    JsonSerializer.Serialize(stream, detailedLog, JsonSerializerOptions);
  }

  private StepRepresentation[] GetRepresentation()
  {
    StepRepresentation[] representation =
    [
      ..
      from step in steps
      select step.GetRepresentation()
    ];
    return representation;
  }
}
