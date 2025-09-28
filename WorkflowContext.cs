using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;

namespace Workflows;

public class WorkflowContext(
  string workflowEngineName,
  string workflowName)
  : IProperties
{
  private readonly IDictionary<string, DateTime> _stepStartTimes = new ConcurrentDictionary<string, DateTime>();
  private Properties _data = new();

  public string WorkflowEngineName => workflowEngineName;
  public string WorkflowName => workflowName;
  public Guid WorkflowId { get; } = Guid.NewGuid();
  public List<LogEntry> ExecutionLog { get; } = [];

  // Current execution context
  internal int CurrentStepIndex { get; set; }
  [field: AllowNull]
  internal string CurrentStepName { get => field ?? "<unknown>"; set; }

  // Type-safe property access
  [return: NotNullIfNotNull(nameof(defaultValue))]
  public T? GetProperty<T>(PropertyKey<T> propertyKey, T? defaultValue = default)
  {
    return _data.TryGet(propertyKey.Key, out T? value) && value is T t ? t : defaultValue;
  }

  public void SetProperty<T>(PropertyKey<T> key, T value, Func<T, JsonNode?>? formatter = null)
  {
    _data.Set(key, value, formatter);
  }

  public void SetProperty<T>(PropertyKey<T> key, PropertyValue<T> value)
  {
    _data.Set(key, value);
  }

  public bool HasProperty(PropertyKey key)
  {
    return _data.Contains(key);
  }

  public bool TryGetProperty<T>(
      PropertyKey<T> key,
      [NotNullWhen(true)] out T? value)
  {
    if (_data.TryGet(key.Key, out T? obj) && obj is T t)
    {
      value = t;
      return true;
    }

    value = default;
    return false;
  }

  // Enhanced structured logging methods
  public void LogStepStarted(
    string? message = null,
    Dictionary<string, PropertyValue>? properties = null,
    string? stepName = null)
  {
    string stepKey = $"{CurrentStepIndex}_{stepName ?? CurrentStepName}";
    _stepStartTimes[stepKey] = DateTime.UtcNow;

    LogEvent(LogEventTypes.Started, message, properties ?? _data, stepName: stepName);
  }

  public void LogStepCompleted(
    string? message = null,
    Dictionary<string, PropertyValue>? properties = null,
    string? stepName = null)
  {
    string stepKey = $"{CurrentStepIndex}_{stepName ?? CurrentStepName}";
    TimeSpan? duration = null;

    if (_stepStartTimes.TryGetValue(stepKey, out DateTime startTime))
    {
      duration = DateTime.UtcNow - startTime;
      _ = _stepStartTimes.Remove(stepKey);
    }

    LogEvent(LogEventTypes.Completed, message, properties ?? _data, duration, stepName: stepName);
  }

  public void LogStepFailed(
    string error,
    Exception? ex = null,
    Dictionary<string, PropertyValue>? properties = null)
  {
    string stepKey = $"{CurrentStepIndex}_{CurrentStepName}";
    TimeSpan? duration = null;

    if (_stepStartTimes.TryGetValue(stepKey, out DateTime startTime))
    {
      duration = DateTime.UtcNow - startTime;
      _ = _stepStartTimes.Remove(stepKey);
    }

    Properties logProperties = properties ?? _data;
    if (ex != null)
    {
      logProperties.Set(
        "error",
        new
        {
          exception = ex.GetType().FullName,
          message = ex.Message,
          stackTrace = ex.StackTrace
        });
    }

    LogEvent(LogEventTypes.Failed, error, logProperties, duration);
  }

  public void LogConditionalEvaluation(
    bool result,
    string? condition = null,
    string? stepName = null)
  {
    Dictionary<string, PropertyValue> properties = new()
    {
      [WorkflowProperties.ConditionResult.Key] = result,
      [WorkflowProperties.BranchTaken.Key] = result
    };

    if (!string.IsNullOrEmpty(condition))
    {
      properties[WorkflowProperties.ConditionResult.Key] = condition;
    }

    LogEvent(LogEventTypes.ConditionalEvaluated, $"Condition: {result}", properties, stepName: stepName);
  }

  public void LogParallelExecution(string[] stepNames)
  {
    Dictionary<string, PropertyValue> properties = new()
    {
      ["parallelStepCount"] = PropertyValue.Simple(stepNames.Length),
      ["parallelSteps"] = PropertyValue.SmallObject(stepNames)
    };

    LogEvent(
      LogEventTypes.ParallelStarted,
      $"Starting {stepNames.Length} parallel steps",
      new Properties(properties));
  }

  public void LogEvent(
    string eventType,
    string? message = null,
    Properties? properties = null,
    TimeSpan? duration = null,
    string? stepName = null)
  {
    LogEntry logEntry = new()
    {
      StepName = stepName ?? CurrentStepName,
      EventType = eventType,
      Message = message,
      Duration = duration,
      Properties = properties ?? _data,
      WorkflowName = WorkflowName,
      WorkflowEngineName = WorkflowEngineName,
      StepIndex = CurrentStepIndex
    };

    ExecutionLog.Add(logEntry);
  }

  // Query methods for structured logs
  public List<LogEntry> GetLogsByEventType(string eventType)
  {
    return [.. ExecutionLog.Where(log => log.EventType == eventType)];
  }

  public List<LogEntry> GetFailedSteps()
  {
    return [.. ExecutionLog.Where(log => log.EventType == LogEventTypes.Failed)];
  }

  internal bool Remove<T>(PropertyKey<T> key)
  {
    return _data.Remove(key);
  }

  internal void NewProperties()
  {
    _data = (Properties)_data.Clone();
  }
}
