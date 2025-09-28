using System.Text.Json.Nodes;

namespace Workflows;

public interface IProperties
{
  void SetProperty<T>(PropertyKey<T> key, T value, Func<T, JsonNode?>? formatter = null);

  void SetProperty<T>(PropertyKey<T> key, PropertyValue<T> value);
}
