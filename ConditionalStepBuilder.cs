namespace Workflows;

public class ConditionalStepBuilder : StepBuilder
{
  private WorkflowStepBase? _trueStep;
  private WorkflowStepBase? _falseStep;
  private WorkflowConditionFunc? _condition;
  private readonly TimeSpan? _timeout;

  private ConditionalStepBuilder(
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout)
    : base(name, requiredProperties, producedProperties)
  {
    _timeout = timeout;
  }

  public static ConditionalStepBuilder New(
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout)
  {
    return new ConditionalStepBuilder(name, requiredProperties, producedProperties, timeout);
  }

  public ConditionalStepBuilder WithCondition(WorkflowConditionFunc condition)
  {
    _condition = condition;
    return this;
  }

  public ConditionalStepBuilder WithTrueStep(WorkflowStepBase step)
  {
    _trueStep = step;
    return this;
  }

  public ConditionalStepBuilder WithTrueStep(Action<ISetSubStep> action)
  {
    SubstepBuilder builder = new();
    action.Invoke(builder);
    _trueStep = builder.Build();
    return this;
  }

  public ConditionalStepBuilder WithFalseStep(WorkflowStepBase step)
  {
    _falseStep = step;
    return this;
  }

  public ConditionalStepBuilder WithFalseStep(Action<ISetSubStep> action)
  {
    SubstepBuilder builder = new();
    action.Invoke(builder);
    _falseStep = builder.Build();
    return this;
  }

  protected override StepPart BuildPart()
  {
    List<string> errors = [];
    if (_condition == null)
    {
      errors.Add("Condition is not set");
    }

    if (_trueStep == null && _falseStep == null)
    {
      errors.Add("Set either true or false step or both");
    }

    if (errors.Count > 0)
    {
      throw new InvalidOperationException($"Conditional step not fully configured: {string.Join(", ", errors)}");
    }

    WorkflowStepFunc Function = Functions.Conditional(
      _condition!,
      _trueStep,
      _falseStep);
    ICollection<WorkflowStepBase> SubSteps =
    [
      ..
      from s in new WorkflowStepBase?[] { _trueStep, _falseStep }
      where s is not null
      select s
    ];
    List<string> desc = [];
    if (_trueStep is not null)
    {
      desc.Add("true-step");
    }

    if (_falseStep is not null)
    {
      desc.Add("false-step");
    }

    return new(Function, SubSteps, $"Conditional step with {string.Join(" and ", desc)}", _timeout);
  }
}

public static class ConditionalStepBuilderExtensions
{
  public static IAddSteps AddConditionalStep(
    this IAddSteps addSteps,
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout,
    Action<ConditionalStepBuilder> configure)
  {
    var builder = ConditionalStepBuilder.New(
      name,
      requiredProperties,
      producedProperties,
      timeout);
    configure.Invoke(builder);
    return addSteps.AddStep(builder.Build());
  }

  public static IAddSubStep ConditionalStep(
    this IAddSubStep addStep,
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout,
    Action<ConditionalStepBuilder> configure)
  {
    var builder = ConditionalStepBuilder.New(
      name,
      requiredProperties,
      producedProperties,
      timeout);
    configure.Invoke(builder);
    return addStep.AddStep(builder.Build());
  }

  public static void ConditionalStep(
    this ISetSubStep setStep,
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout,
    Action<ConditionalStepBuilder> configure)
  {
    var builder = ConditionalStepBuilder.New(
      name,
      requiredProperties,
      producedProperties,
      timeout);
    configure.Invoke(builder);
    setStep.SetStep(builder.Build());
  }
}
