namespace Workflows;

public class WorkflowEngine(string name)
{
  public string Name => name;

  public async Task<WorkflowResult> RunWorkflowAsync(
    Workflow workflow,
    WorkflowContext? context = null,
    CancellationToken cancellationToken = default)
  {
    context ??= new WorkflowContext(name, workflow.Name);
    WorkflowResult result = await workflow.ExecuteAsync(context, cancellationToken);
    return result;
  }
}
