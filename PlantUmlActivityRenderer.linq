<Query Kind="Program">
  <Namespace>System.Text.Json</Namespace>
  <Namespace>System.Text.Json.Serialization</Namespace>
</Query>

void Main()
{
  Program.Main();
}

public class WorkflowRoot
{
  [JsonPropertyName("workflowName")]
  public string WorkflowName { get; set; } = null!;

  [JsonPropertyName("workflowId")]
  public string WorkflowId { get; set; } = null!;

  [JsonPropertyName("design")]
  public List<WorkflowStep> Design { get; set; } = new();
}

public class WorkflowStep
{
  [JsonPropertyName("stepName")]
  public string StepName { get; set; } = null!;

  [JsonPropertyName("timeout")]
  public TimeSpan? Timeout { get; set; }

  [JsonPropertyName("stepDescription")]
  public string StepDescription { get; set; } = null!;

  [JsonPropertyName("requiredProperties")]
  public List<WorkflowProperty> RequiredProperties { get; set; } = new();

  [JsonPropertyName("producedProperties")]
  public List<WorkflowProperty> ProducedProperties { get; set; } = new();

  [JsonPropertyName("subSteps")]
  public List<WorkflowStep> SubSteps { get; set; } = new();

  [JsonPropertyName("annotation")]
  public List<string> Annotation { get; set; } = new();
}

public class WorkflowProperty
{
  [JsonPropertyName("key")]
  public string Key { get; set; } = null!;

  [JsonPropertyName("type")]
  public string Type { get; set; } = null!;
}

public static class PlantUmlActivityRenderer
{
  public static string RenderDesignToPlantUml(IEnumerable<WorkflowStep> steps, string? title = null)
  {
    var sb = new IndentedStringBuilder();
    if (!string.IsNullOrWhiteSpace(title))
    {
      sb.AppendLine($"@startuml {EscapeInline(title)}");
      sb.AppendLine($"title {EscapeInline(title)}");
    }
    else
    {
      sb.AppendLine("@startuml");
    }

    sb.AppendLine("start");
    foreach (var step in steps)
    {
      RenderStep(sb, step);
    }
    sb.AppendLine("stop");
    sb.AppendLine("@enduml");
    return sb.ToString();
  }

  private static void RenderStep(IndentedStringBuilder sb, WorkflowStep step)
  {
    switch (InferKind(step))
    {
      case StepKind.Simple:
        EmitAction(sb, step.StepName, step.StepDescription, step.Timeout);
        EmitNote(sb, step);
        break;

      case StepKind.Conditional:
        EmitIf(sb, step);
        break;

      case StepKind.Parallel:
        // Optional label node to name the block
        EmitAction(sb, step.StepName, step.StepDescription, step.Timeout);
        EmitNote(sb, step);
        EmitParallel(sb, step.SubSteps);
        break;
    }
  }

  private static StepKind InferKind(WorkflowStep step)
  {
    var desc = (step.StepDescription ?? string.Empty).ToLowerInvariant();
    if (desc.Contains("parallel") || (step.SubSteps?.Count > 1 && desc.Contains("parallel")))
      return StepKind.Parallel;

    if (desc.Contains("conditional") || (step.SubSteps?.Count == 2))
      return StepKind.Conditional;

    return StepKind.Simple;
  }

  private static void EmitIf(IndentedStringBuilder sb, WorkflowStep step)
  {
    var t = step.SubSteps.ElementAtOrDefault(0);
    var f = step.SubSteps.ElementAtOrDefault(1);
    var condLabel = string.IsNullOrWhiteSpace(step.StepName) ? "Condition" : step.StepName;

    sb.AppendLine($"if ({EscapeInline(condLabel)}\\n{EscapeInline(step.StepDescription)}) then (true)");
    sb.Indent();
    if (t != null) RenderStep(sb, t);
    sb.Unindent();

    sb.AppendLine("else (false)");
    sb.Indent();
    if (f != null) RenderStep(sb, f); else sb.AppendLine("end");
    sb.Unindent();

    sb.AppendLine("endif");
    EmitNote(sb, step);
  }

  private static void EmitParallel(IndentedStringBuilder sb, List<WorkflowStep> branches)
  {
    if (branches == null || branches.Count == 0) return;

    sb.AppendLine("fork");
    sb.Indent();
    RenderStep(sb, branches[0]);
    sb.Unindent();

    for (int i = 1; i < branches.Count; i++)
    {
      sb.AppendLine("fork again");
      sb.Indent();
      RenderStep(sb, branches[i]);
      sb.Unindent();
    }

    sb.AppendLine("end fork");
  }

  private static void EmitAction(IndentedStringBuilder sb, string label, string description, TimeSpan? timeout)
  {
    if (timeout.HasValue)
      sb.AppendLine($":{EscapeInline(label)}\\n{EscapeInline(description)}\\n{timeout};");
    else
      sb.AppendLine($":{EscapeInline(label)}\\n{EscapeInline(description)};");
  }

  private static void EmitNote(IndentedStringBuilder sb, WorkflowStep step)
  {
    var notes = new List<string>();

    if (step.StepDescription != "Add properties")
    {
      if (step.RequiredProperties?.Count > 0)
      {
        var req = string.Join("\\n", step.RequiredProperties.Select(p => $"* {p.Key}: {p.Type}"));
        notes.Add($"Required:\\n{EscapeInline(req)}");
      }
    }

    if (step.ProducedProperties?.Count > 0)
    {
      var prod = string.Join("\\n", step.ProducedProperties.Select(p => $"* {p.Key}: {p.Type}"));
      notes.Add($"Produced:\\n{EscapeInline(prod)}");
    }

    if (step.StepDescription != "Add properties")
    {
      if (step.Annotation?.Count > 0)
      {
        notes.Add(string.Join("\\n", step.Annotation.Select(EscapeInline)));
      }
    }

    if (notes.Count == 0) return;

    var text = string.Join("\\n---\\n", notes);
    sb.AppendLine($"note right: {text}");
  }

  private static string EscapeInline(string s)
  {
    if (string.IsNullOrEmpty(s)) return "";
    return s.Replace("\r", "").Replace("\n", "\\n");
  }

  private enum StepKind { Simple, Conditional, Parallel }
}

public sealed class IndentedStringBuilder
{
  private readonly StringBuilder _sb = new();
  private int _level = 0;
  private const int SpacesPerIndent = 2;

  public void Indent() => _level++;
  public void Unindent() { if (_level > 0) _level--; }

  public void AppendLine(string line = "")
  {
    if (line.Length > 0)
      _sb.Append(new string(' ', _level * SpacesPerIndent));
    _sb.AppendLine(line);
  }

  public override string ToString() => _sb.ToString();
}

public class Program
{
  public static void Main()
  {
    (string, string)[] filenames =
    [
      ("workflow-result.json", "doc/WorkflowDesign.plantuml")
    ];
    foreach ((string filename, string output) in filenames)
    {
      // Replace `json` with your full payload. Only the "design" array is used.
      var json = File.ReadAllText(filename);

      var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
      var root = JsonSerializer.Deserialize<WorkflowRoot>(json, options)
                 ?? throw new InvalidOperationException("Failed to parse JSON.");

      var plantUml = PlantUmlActivityRenderer.RenderDesignToPlantUml(root.Design, root.WorkflowName);
      File.WriteAllText(output, plantUml);
      plantUml.Dump();
    }
  }
}
