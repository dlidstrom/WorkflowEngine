namespace Workflows;

public class SimpleStepBuilder : StepBuilder
{
  private readonly WorkflowStepFunc function;
  private readonly TimeSpan? timeout;

  private SimpleStepBuilder(
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout,
    WorkflowStepFunc function)
    : base(name, requiredProperties, producedProperties)
  {
    this.function = function;
    this.timeout = timeout;
  }

  public static SimpleStepBuilder New(
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout,
    WorkflowStepFunc function)
  {
    return new SimpleStepBuilder(name, requiredProperties, producedProperties, timeout, function);
  }

  protected override StepPart BuildPart()
  {
    return new(
      function,
      [],
      "Simple step",
      timeout);
  }
}

public static class SimpleStepBuilderExtensions
{
  public static IAddSteps AddSimpleStep(
    this IAddSteps addSteps,
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout,
    WorkflowStepFunc func)
  {
    var builder = SimpleStepBuilder.New(
      name,
      requiredProperties,
      producedProperties,
      timeout,
      func);
    return addSteps.AddStep(builder.Build());
  }

  public static IAddSubStep SimpleStep(
    this IAddSubStep addStep,
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout,
    WorkflowStepFunc func)
  {
    var builder = SimpleStepBuilder.New(
      name,
      requiredProperties,
      producedProperties,
      timeout,
      func);
    return addStep.AddStep(builder.Build());
  }

  public static void SimpleStep(
    this ISetSubStep setStep,
    string name,
    PropertyKey[] requiredProperties,
    PropertyKey[] producedProperties,
    TimeSpan? timeout,
    WorkflowStepFunc func)
  {
    var builder = SimpleStepBuilder.New(
      name,
      requiredProperties,
      producedProperties,
      timeout,
      func);
    setStep.SetStep(builder.Build());
  }
}
