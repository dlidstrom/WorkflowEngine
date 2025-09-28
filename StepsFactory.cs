namespace Workflows;

public static class Functions
{
  public static WorkflowStepFunc Success(Action<WorkflowContext>? action = null)
  {
    return (step, context, _) =>
    {
      action?.Invoke(context);
      return Task.FromResult(WorkflowResult.Success(context));
    };
  }

  public static WorkflowStepFunc Try(Action<WorkflowContext> action, string errorMessage = "Step failed")
  {
    return TryAsync((step, ctx, _) =>
      {
        action.Invoke(ctx);
        return Task.CompletedTask;
      },
      errorMessage);
  }

  public static WorkflowStepFunc TryAsync(Func<WorkflowStepBase, WorkflowContext, CancellationToken, Task> action, string errorMessage = "Step failed")
  {
    return async (step, context, ct) =>
    {
      try
      {
        await action(step, context, ct);
        return WorkflowResult.Success(context);
      }
      catch (Exception ex)
      {
        return WorkflowResult.Failure(context, errorMessage, ex);
      }
    };
  }

  public static WorkflowStepFunc Custom(WorkflowStepFunc logic)
  {
    return logic;
  }

  // Type-safe step builders
  public static WorkflowStepFunc Transform<TFrom, TTo>(
    PropertyKey<TFrom> fromProperty,
    PropertyKey<TTo> toProperty,
    Func<TFrom, TTo> transformer,
    bool deleteFrom)
  {
    return (_s, context, ct) =>
    {
      if (!context.TryGetProperty(fromProperty, out TFrom? fromValue))
      {
        return Task.FromResult(WorkflowResult.Failure(context, $"Property '{fromProperty.Key}' not found for transformation"));
      }

      TTo? toValue = transformer(fromValue);
      context.SetProperty(toProperty, toValue);
      if (deleteFrom)
      {
        _ = context.Remove(fromProperty);
      }

      return Task.FromResult(WorkflowResult.Success(context));
    };
  }

  public static WorkflowStepFunc Conditional(
    WorkflowConditionFunc condition,
    WorkflowStepBase? trueStep,
    WorkflowStepBase? falseStep)
  {
    return async (step, context, ct) =>
    {
      bool conditionResult = condition(context);
      context.LogConditionalEvaluation(conditionResult, stepName: step.Name);

      switch (conditionResult)
      {
        case true when trueStep is not null:
          {
            try
            {
              context.LogStepStarted(stepName: trueStep.Name);
              return await trueStep.Function(trueStep, context, ct);
            }
            finally
            {
              context.LogStepCompleted(stepName: trueStep.Name);
            }
          }
        case true:
          return WorkflowResult.Success(context);
        case false when falseStep is not null:
          {
            try
            {
              context.LogStepStarted(stepName: falseStep.Name);
              return await falseStep.Function(falseStep, context, ct);
            }
            finally
            {
              context.LogStepCompleted(stepName: falseStep.Name);
            }
          }
        case false:
          return WorkflowResult.Failure(context, "Condition is false");
      }
    };
  }

  public static WorkflowStepFunc Parallel(
    ICollection<WorkflowStepBase> stepList,
    bool failFastOnError = true)
  {
    return async (parentStep, context, ct) =>
    {
      context.LogParallelExecution([.. stepList.Select(x => x.Name)]);

      try
      {
        var tasks = stepList.Select(async step =>
          {
            context.LogStepStarted(parentStep.Name, stepName: step.Name);
            WorkflowResult result = await step.RunStepWithTimeout(context, ct);
            context.LogStepCompleted(parentStep.Name, stepName: step.Name);
            return new { Step = step, Result = result };
          });

        var results = await Task.WhenAll(tasks);

        bool hasFailures = false;
        string firstError = "";
        Exception? firstException = null;

        foreach (var stepResult in results)
        {
          if (stepResult.Result.IsSuccess)
          {
            continue;
          }

          hasFailures = true;
          if (string.IsNullOrEmpty(firstError))
          {
            firstError = stepResult.Result.ErrorMessage ?? "<unknown>";
            firstException = stepResult.Result.Exception;
          }

          if (failFastOnError)
          {
            break;
          }
        }

        if (hasFailures)
        {
          context.LogStepFailed(firstError, firstException);
          return WorkflowResult.Failure(context, firstError, firstException);
        }

        return WorkflowResult.Success(context);
      }
      catch (Exception ex)
      {
        context.LogStepFailed(ex.Message, ex);
        return WorkflowResult.Failure(context, $"Parallel execution failed: {ex.Message}", ex);
      }
    };
  }
}
