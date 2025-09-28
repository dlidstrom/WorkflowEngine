using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Workflows;

public class EnumerableCountConverterFactory : JsonConverterFactory
{
  public override bool CanConvert(Type typeToConvert)
  {
    return typeToConvert != typeof(string) &&
      // string is IEnumerable<char>, skip it
      typeof(IEnumerable).IsAssignableFrom(typeToConvert);
  }

  public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
  {
    return (JsonConverter)Activator.CreateInstance(
      typeof(EnumerableCountConverter<>).MakeGenericType(typeToConvert))!;
  }

  private sealed class EnumerableCountConverter<T> : JsonConverter<T> where T : IEnumerable
  {
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
      throw new NotSupportedException("Deserialization not supported.");
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
      int count = value.Cast<object?>().Count();

      writer.WriteStartObject();
      writer.WriteNumber("Count", count);
      writer.WriteEndObject();
    }
  }
}
