namespace Workflows;

public class WorkflowResult
{
  private WorkflowResult()
  {
  }

  public required bool IsSuccess { get; init; }
  public required WorkflowContext Context { get; init; }
  public string? ErrorMessage { get; private init; }
  public Exception? Exception { get; private init; }

  public static WorkflowResult Success(WorkflowContext context)
  {
    return new WorkflowResult
    {
      IsSuccess = true,
      Context = context
    };
  }

  public static WorkflowResult Failure(
    WorkflowContext context,
    string error,
    Exception? ex = null)
  {
    WorkflowResult workflowResult = new()
    {
      IsSuccess = false,
      ErrorMessage = error,
      Exception = ex,
      Context = context
    };
    return workflowResult;
  }
}
