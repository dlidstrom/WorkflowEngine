namespace Workflows;

public abstract class WorkflowStepBase
{
  public required string Name { get; init; }
  public TimeSpan? Timeout { get; init; }
  public required ICollection<PropertyKey> RequiredProperties { get; init; }
  public required ICollection<PropertyKey> ProducedProperties { get; init; }
  public required WorkflowStepFunc Function { get; init; }

  public async Task<WorkflowResult> RunStepWithTimeout(WorkflowContext context, CancellationToken cancellationToken)
  {
    WorkflowResult result;
    if (Timeout.HasValue)
    {
      using CancellationTokenSource stepTokenSource = new(Timeout.Value);
      using var linked = CancellationTokenSource.CreateLinkedTokenSource(stepTokenSource.Token, cancellationToken);
      result = await Function(this, context, linked.Token);
    }
    else
    {
      result = await Function(this, context, cancellationToken);
    }

    return result;
  }

  public abstract StepRepresentation GetRepresentation();
}
