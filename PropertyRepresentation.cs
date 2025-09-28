namespace Workflows;

public record PropertyRepresentation(string Key, string Type)
{
  public static PropertyRepresentation Create(PropertyKey property)
  {
    return new(property.Key, property.TypeFullName);
  }
}
