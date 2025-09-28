using Workflows;

(Workflow workflow, WorkflowResult workflowResult) = await TypeSafeWorkflowExample1.RunComplexWorkflow();
await using Stream stream = File.Create("workflow-result.json");
workflow.CreateSummary(workflowResult, stream);
