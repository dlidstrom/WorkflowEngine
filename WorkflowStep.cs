namespace Workflows;

public class WorkflowStep : WorkflowStepBase
{
  public required string Description { get; init; }
  public ICollection<WorkflowStepBase>? SubSteps { get; init; }

  public override StepRepresentation GetRepresentation()
  {
    return new StepRepresentation(
      Name,
      Description,
      Timeout,
      [.. RequiredProperties.Select(PropertyRepresentation.Create)],
      [.. ProducedProperties.Select(PropertyRepresentation.Create)],
      [.. from step in SubSteps ?? [] select step.GetRepresentation()]);
  }
}
