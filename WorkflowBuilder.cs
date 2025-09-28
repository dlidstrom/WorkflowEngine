using System.ComponentModel;

namespace Workflows;

[EditorBrowsable(EditorBrowsableState.Never)]
public interface IFluentInterface
{
  [EditorBrowsable(EditorBrowsableState.Never)]
#pragma warning disable CA1716 // Identifiers should not match keywords
  Type GetType();
#pragma warning restore CA1716 // Identifiers should not match keywords

  [EditorBrowsable(EditorBrowsableState.Never)]
  int GetHashCode();

  [EditorBrowsable(EditorBrowsableState.Never)]
  string? ToString();

  [EditorBrowsable(EditorBrowsableState.Never)]
  bool Equals(object obj);
}

public interface IBuild : IFluentInterface
{
  Workflow Build();
}

public interface IConnectObserver : IBuild
{
  IConnectObserver ConnectObserver(IStepObserver observer);
  IBuild ReplaceObservers(IStepObserver[] observers);
}

public interface IAddProperties : IAddSteps
{
  IAddSteps AddProperties(Action<IProperties> action);
}

public interface IAddSteps : IOnError
{
  IAddSteps AddStep(WorkflowStepBase workflowStep);
}

public interface IAddSubStep
{
  IAddSubStep AddStep(WorkflowStepBase workflowStep);
}

public interface ISetSubStep
{
  internal void SetStep(WorkflowStepBase workflowStep);
}

public interface IOnError : IConnectObserver
{
  IOnError OnError(WorkflowConditionFunc condition, WorkflowStepBase errorStep);
}

public class WorkflowBuilder
  : IAddProperties
{
  private readonly string _name;
  private readonly List<WorkflowStepBase> _steps = [];
  private readonly List<(WorkflowConditionFunc condition, WorkflowStepBase errorStep)> _errorHandlers = [];
  private readonly ICollection<IStepObserver> _observers = [new MetricsObserver()];

  private WorkflowBuilder(string name)
  {
    _name = name;
  }

  public static IAddProperties Create(string name) => new WorkflowBuilder(name);

  IAddSteps IAddProperties.AddProperties(Action<IProperties> action)
  {
    return this.AddProperties(action);
  }

  IAddSteps IAddSteps.AddStep(WorkflowStepBase step)
  {
    _steps.Add(step);
    return this;
  }

  IOnError IOnError.OnError(WorkflowConditionFunc condition, WorkflowStepBase errorStep)
  {
    _errorHandlers.Add((condition, errorStep));
    return this;
  }

  IConnectObserver IConnectObserver.ConnectObserver(IStepObserver observer)
  {
    _observers.Add(observer);
    return this;
  }

  IBuild IConnectObserver.ReplaceObservers(IStepObserver[] observers)
  {
    _observers.Clear();
    foreach (IStepObserver observer in observers)
    {
      _observers.Add(observer);
    }

    return this;
  }

  public Workflow Build()
  {
    Workflow workflow = new(_name, _steps, _errorHandlers, _observers);
    return workflow;
  }
}
public class SubstepsBuilder : IAddSubStep
{
  private readonly List<WorkflowStepBase> _steps = [];

  IAddSubStep IAddSubStep.AddStep(WorkflowStepBase workflowStep)
  {
    _steps.Add(workflowStep);
    return this;
  }

  public ICollection<WorkflowStepBase> Build()
  {
    return _steps.Count == 0 ? throw new Exception("Add steps") : _steps;
  }
}
public class SubstepBuilder : ISetSubStep
{
  private WorkflowStepBase? _step;

  void ISetSubStep.SetStep(WorkflowStepBase workflowStep)
  {
    _step = workflowStep;
  }

  public WorkflowStepBase Build()
  {
    return _step is null ? throw new Exception("Add step") : _step;
  }
}
