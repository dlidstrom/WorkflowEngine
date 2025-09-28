namespace Workflows;

public abstract class TransformStep(
  string name,
  PropertyKey[] requiredProperties,
  PropertyKey[] producedProperties)
  : StepBuilder(name, requiredProperties, producedProperties)
{
  public static TransformStep<TFrom, TTo> New<TFrom, TTo>(
    PropertyKey<TFrom> fromProperty,
    PropertyKey<TTo> toProperty,
    Func<TFrom, TTo> transformer,
    bool deleteFrom)
  {
    return new TransformStep<TFrom, TTo>(
      fromProperty,
      toProperty,
      transformer,
      deleteFrom);
  }
}

public class TransformStep<TFrom, TTo>(
  PropertyKey<TFrom> fromProperty,
  PropertyKey<TTo> toProperty,
  Func<TFrom, TTo> transformer,
  bool deleteFrom)
  : TransformStep(
    "Transform step",
    [fromProperty],
    [toProperty])
{
  private readonly PropertyKey<TFrom> fromProperty = fromProperty;
  private readonly PropertyKey<TTo> toProperty = toProperty;
  private readonly Func<TFrom, TTo> transformer = transformer;
  private readonly bool deleteFrom = deleteFrom;

  protected override StepPart BuildPart()
  {
    return new(
      Functions.Transform(
        fromProperty,
        toProperty,
        transformer,
        deleteFrom),
      [],
      $"Transform {fromProperty.Key} to {toProperty.Key} ({(deleteFrom ? $"delete {fromProperty.Key}" : $"keep {fromProperty.Key}")})",
      null);
  }
}

public static class TransformStepBuilderExtensions
{
  public static IAddSteps AddTransformStep<TFrom, TTo>(
    this IAddSteps addSteps,
    PropertyKey<TFrom> fromProperty,
    PropertyKey<TTo> toProperty,
    Func<TFrom, TTo> transformer,
    bool deleteFrom)
  {
    return addSteps.AddStep(new TransformStep<TFrom, TTo>(
      fromProperty,
      toProperty,
      transformer,
      deleteFrom));
  }
}
