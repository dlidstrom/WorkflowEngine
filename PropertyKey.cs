namespace Workflows;

public abstract class PropertyKey
{
  public abstract string Key { get; }
  public abstract string TypeFullName { get; }
}

public sealed class PropertyKey<T>(string key) : PropertyKey
{
  public override string Key { get; } = key;
  public Type ValueType => typeof(T);

  public override string TypeFullName => typeof(T).FullName ?? "unknown";

  public static implicit operator PropertyKey<T>(string name) => new(name);
}
