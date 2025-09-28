using System.Text.Json;
using System.Text.Json.Nodes;

namespace Workflows;

public abstract class PropertyValue
{
  protected static readonly JsonSerializerOptions LargeObjectOptions = new()
  {
    WriteIndented = true,
    Converters =
        {
            new EnumerableCountConverterFactory()
        }
  };
  protected static readonly JsonNode? Null = JsonSerializer.SerializeToNode("null");

  public abstract JsonNode? ToDisplayString();

  // Factory methods for creating PropertyValue instances
  public static PropertyValue Create<T>(T value, Func<T, JsonNode>? formatter = null)
  {
    return new PropertyValue<T>(value, formatter);
  }

  public static PropertyValue<int> Simple(int val) => new(val, t => JsonSerializer.SerializeToNode(t));
  public static PropertyValue<string> Simple(string val) => new(val, t => JsonSerializer.SerializeToNode(t));
  public static PropertyValue<T> SmallObject<T>(T val) => new(val, t => JsonSerializer.SerializeToNode(t));

  public static PropertyValue<T> LargeObject<T>(T val) =>
      new(val, t => JsonSerializer.SerializeToNode(t, LargeObjectOptions));
  public static implicit operator PropertyValue(int value) => Create(value);
  public static implicit operator PropertyValue(bool value) => Create(value);
  public static implicit operator PropertyValue(string value) => Create(value);
  public static implicit operator PropertyValue(decimal value) => Create(value);
}

public sealed class PropertyValue<T>(T? value, Func<T, JsonNode?>? formatter = null)
  : PropertyValue
{
  private readonly Func<T, JsonNode?> _formatter = formatter ?? GetDefaultFormatter();

  public T? Value => value;

  public override JsonNode? ToDisplayString() => value is null ? Null : _formatter(value);

  private static Func<T, JsonNode?> GetDefaultFormatter()
  {
    return val => JsonSerializer.SerializeToNode(val, LargeObjectOptions);
  }
}
