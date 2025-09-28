using System.Text.Json;
using System.Text.Json.Serialization;

namespace Workflows;

public class PropertiesJsonConverter : JsonConverter<Properties>
{
  public override Properties Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    throw new NotImplementedException();
  }

  public override void Write(Utf8JsonWriter writer, Properties value, JsonSerializerOptions options)
  {
    var formattedDictionary = value.ToFormattedDictionary();
    JsonSerializer.Serialize(writer, formattedDictionary, options);
  }
}
