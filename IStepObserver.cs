namespace Workflows;

public interface IStepObserver
{
  void OnStepBegin(WorkflowStepBase workflowStep, WorkflowContext context);

  void OnStepEnd(WorkflowStepBase workflowStep, WorkflowContext context, WorkflowResult? workflowResult);
}
