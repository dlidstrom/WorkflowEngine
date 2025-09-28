namespace Workflows;

public abstract class StepBuilder(
  string name,
  ICollection<PropertyKey> requiredProperties,
  ICollection<PropertyKey> producedProperties)
{
  public static implicit operator WorkflowStepBase(StepBuilder builder)
  {
    return builder.Build();
  }

  public virtual WorkflowStepBase Build()
  {
    (WorkflowStepFunc func, ICollection<WorkflowStepBase> subSteps, string description, TimeSpan? timeout) =
      BuildPart();
    WorkflowStep step = new()
    {
      Name = name,
      Description = description,
      Timeout = timeout,
      Function = func,
      RequiredProperties = requiredProperties,
      ProducedProperties = producedProperties,
      SubSteps = subSteps
    };
    return step;
  }

  protected abstract StepPart BuildPart();

  protected record StepPart(
    WorkflowStepFunc Function,
    ICollection<WorkflowStepBase> SubSteps,
    string Description,
    TimeSpan? Timeout);
}
