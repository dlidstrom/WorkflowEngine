namespace Workflows;

public class ParallelStepBuilder : StepBuilder
{
  private readonly List<WorkflowStepBase> _branches = [];
  private readonly TimeSpan? _timeout;

  private ParallelStepBuilder(
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout)
    : base(name, requiredProperties, producedProperties)
  {
    _timeout = timeout;
  }

  public static ParallelStepBuilder New(
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout)
  {
    return new ParallelStepBuilder(name, requiredProperties, producedProperties, timeout);
  }

  public ParallelStepBuilder AddBranch(WorkflowStepBase step)
  {
    _branches.Add(step);
    return this;
  }

  public ParallelStepBuilder AddBranch(Action<ISetSubStep> action)
  {
    SubstepBuilder builder = new();
    action.Invoke(builder);
    _branches.Add(builder.Build());
    return this;
  }

  protected override StepPart BuildPart()
  {
    WorkflowStepFunc Function = Functions.Parallel(_branches);
    List<WorkflowStepBase> SubSteps = _branches;
    return new(Function, SubSteps, $"Parallel step with {_branches.Count} sub steps", _timeout);
  }
}

public static class ParallelExtensions
{
  public static IAddSteps AddParallelStep(
    this IAddSteps addSteps,
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout,
    Action<ParallelStepBuilder> configure)
  {
    var builder = ParallelStepBuilder.New(
      name,
      requiredProperties,
      producedProperties,
      timeout);
    configure.Invoke(builder);
    return addSteps.AddStep(builder);
  }

  public static void ParallelStep(
    this ISetSubStep setStep,
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout,
    Action<ParallelStepBuilder> configure)
  {
    var builder = ParallelStepBuilder.New(
      name,
      requiredProperties,
      producedProperties,
      timeout);
    configure.Invoke(builder);
    setStep.SetStep(builder);
  }
}
