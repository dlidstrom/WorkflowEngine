using System.Collections.Concurrent;
using System.Text.Json.Nodes;

namespace Workflows;

public sealed class Properties
  : ICloneable
{
  private readonly IDictionary<string, PropertyValue> _properties = new ConcurrentDictionary<string, PropertyValue>();

  public Properties()
  {
  }

  public Properties(IDictionary<string, PropertyValue>? props)
  {
    _properties = props is not null
        ? new ConcurrentDictionary<string, PropertyValue>(props)
        : new ConcurrentDictionary<string, PropertyValue>();
  }

  public void Set<T>(PropertyKey<T> key, T? value, Func<T, JsonNode?>? formatter = null)
  {
    _properties[key.Key] = new PropertyValue<T>(value, formatter);
  }

  public void Set<T>(PropertyKey<T> key, PropertyValue<T> val)
  {
    _properties[key.Key] = val;
  }

  // Get a property value
  public T? Get<T>(PropertyKey<T> key)
  {
    return _properties.TryGetValue(key.Key, out PropertyValue? wrapper) && wrapper is PropertyValue<T> typedWrapper
      ? typedWrapper.Value
      : throw new KeyNotFoundException($"Property '{key.Key}' not found or type mismatch.");
  }

  // Try to get a property value
  public bool TryGet<T>(PropertyKey<T> key, out T? value)
  {
    if (_properties.TryGetValue(key.Key, out PropertyValue? wrapper) && wrapper is PropertyValue<T> typedWrapper)
    {
      value = typedWrapper.Value;
      return true;
    }

    value = default;
    return false;
  }

  // Check if property exists
  public bool Contains(PropertyKey key)
  {
    return _properties.ContainsKey(key.Key);
  }

  // Remove a property
  public bool Remove<T>(PropertyKey<T> key)
  {
    return _properties.Remove(key.Key);
  }

  // Get all property names
  public IEnumerable<string> Keys => _properties.Keys;

  // Get as formatted dictionary for custom serialization
  public Dictionary<string, JsonNode?> ToFormattedDictionary()
  {
    return _properties.ToDictionary(
        kvp => kvp.Key,
        kvp => kvp.Value.ToDisplayString()
    );
  }

  // Dump all properties for debugging
  private string Dump()
  {
    if (_properties.Count == 0)
    {
      return "PropertyDictionary: <empty>";
    }

    string[] lines = [.. _properties.Select(kvp => $"  {kvp.Key}: {kvp.Value.ToDisplayString()}")];
    return $"PropertyDictionary:\n{string.Join("\n", lines)}";
  }

  public override string ToString() => Dump();

  public object Clone()
  {
    return new Properties(_properties);
  }

  public static implicit operator Properties(Dictionary<string, PropertyValue> props) => new(props);
}
