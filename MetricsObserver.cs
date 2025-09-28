using System.Collections.Concurrent;
using System.Diagnostics;
using Prometheus;

namespace Workflows;

public class MetricsObserver : IStepObserver
{
  private readonly ConcurrentDictionary<WorkflowStepBase, Stopwatch> _timers = new();

  private readonly Counter _stepCounter = Metrics.CreateCounter(
    "workflow_step_count",
    "Number of steps executed",
    new CounterConfiguration
    {
      LabelNames = ["workflow_name", "workflow_engine_name", "step_name", "success"]
    });

  private readonly Counter _stepSum = Metrics.CreateCounter(
    "workflow_step_duration_sum",
    "Total duration of steps",
    new CounterConfiguration
    {
      LabelNames = ["workflow_name", "workflow_engine_name", "step_name", "success"]
    });

  public void OnStepBegin(WorkflowStepBase workflowStep, WorkflowContext context)
  {
    // Limit the number of concurrent timers to avoid excessive memory usage
    if (_timers.Count < 50)
    {
      _timers[workflowStep] = Stopwatch.StartNew();
    }
  }

  public void OnStepEnd(WorkflowStepBase workflowStep, WorkflowContext context, WorkflowResult? workflowResult)
  {
    if (_timers.TryRemove(workflowStep, out Stopwatch? sw))
    {
      string success = workflowResult?.IsSuccess.ToString().ToLowerInvariant() ?? "";
      _stepCounter
        .WithLabels(context.WorkflowName, context.WorkflowEngineName, workflowStep.Name, success)
        .Inc();
      _stepSum
        .WithLabels(context.WorkflowName, context.WorkflowEngineName, workflowStep.Name, success)
        .Inc(sw.ElapsedMilliseconds);
    }
  }
}
