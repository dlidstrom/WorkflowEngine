using System.Text.Json.Nodes;

namespace Workflows;

public class PropertiesStep : StepBuilder
{
  private readonly Action<IProperties> action;
  private readonly ICollection<PropertyKey> producedProperties;

  private PropertiesStep(
    Action<IProperties> action,
    ICollection<PropertyKey> producedProperties)
    : base("AddProperties", [], producedProperties)
  {
    this.action = action;
    this.producedProperties = producedProperties;
  }

  public static PropertiesStep New(Action<IProperties> action, ICollection<PropertyKey> producedProperties)
  {
    return new PropertiesStep(action, producedProperties);
  }

  protected override StepPart BuildPart()
  {
    return new StepPart(Functions.Success(action.Invoke), [], "Add properties", null);
  }

  public override WorkflowStepBase Build()
  {
    (WorkflowStepFunc func, ICollection<WorkflowStepBase> _, string _, _) =
      BuildPart();
    WorkflowStepBase step = new AddPropertiesStep()
    {
      Name = "AddProperties",
      Function = func,
      RequiredProperties = [],
      ProducedProperties = producedProperties
    };
    return step;
  }
}

public static class PropertiesStepExtensions
{
  public static IAddSteps AddProperties(
    this IAddProperties addProperties,
    Action<IProperties> action)
  {
    FakeProperties properties = new();
    action.Invoke(properties);
    var builder = PropertiesStep.New(action, properties.Keys);
    return addProperties.AddStep(builder);
  }
}

internal sealed class FakeProperties : IProperties
{
  public void SetProperty<T>(PropertyKey<T> key, T value, Func<T, JsonNode?>? formatter = null)
  {
    Keys.Add(key);
  }

  public void SetProperty<T>(PropertyKey<T> key, PropertyValue<T> value)
  {
    Keys.Add(key);
  }

  public List<PropertyKey> Keys { get; } = [];
}
