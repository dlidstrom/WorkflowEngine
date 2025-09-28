namespace Workflows;

public sealed class StepRepresentation(
  string stepName,
  string? stepDescription,
  TimeSpan? timeout,
  PropertyRepresentation[]? requiredProperties,
  PropertyRepresentation[]? producedProperties,
  StepRepresentation[]? subSteps,
  string[]? annotation = null)
{
  public string StepName { get; } = stepName;
  public string? StepDescription { get; } = stepDescription;
  public TimeSpan? Timeout { get; } = timeout;
  public PropertyRepresentation[]? RequiredProperties { get; } = requiredProperties;
  public PropertyRepresentation[]? ProducedProperties { get; } = producedProperties;
  public StepRepresentation[]? SubSteps { get; } = subSteps;

  public string[]? Annotation
  {
    get
    {
      if (annotation is not null)
      {
        return annotation;
      }

      List<string> desc = [];
      if (RequiredProperties is not null && RequiredProperties.Length == 0)
      {
        desc.Add("Required properties: none - please set this in the workflow");
      }

      if (ProducedProperties is not null && ProducedProperties.Length == 0)
      {
        desc.Add("Produced properties: none - please set this in the workflow");
      }

      return desc.Count == 0
        ? null
        : [.. desc];
    }
  }
}
