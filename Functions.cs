namespace Workflows;

public delegate Task<WorkflowResult> WorkflowStepFunc(
  WorkflowStepBase step,
  WorkflowContext context,
  CancellationToken cancellationToken);

public delegate bool WorkflowConditionFunc(WorkflowContext context);
