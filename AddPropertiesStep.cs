namespace Workflows;

public class AddPropertiesStep : WorkflowStepBase
{
  public override StepRepresentation GetRepresentation()
  {
    return new StepRepresentation(
      "AddProperties",
      null,
      null,
      null,
      [.. ProducedProperties.Select(PropertyRepresentation.Create)],
      null);
  }
}
