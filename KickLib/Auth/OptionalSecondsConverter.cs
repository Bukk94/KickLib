using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace KickLib.Auth;

/// <summary>
///     Reads an optional number of seconds. An unreadable value becomes null, so it cannot fail the whole response.
/// </summary>
internal class OptionalSecondsConverter : JsonConverter
{
    public override bool CanWrite => false;

    public override bool CanConvert(Type objectType) => objectType == typeof(int?);

    public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
    {
        var value = (JToken.Load(reader) as JValue)?.Value;

        return double.TryParse(
                   Convert.ToString(value, CultureInfo.InvariantCulture),
                   NumberStyles.Float,
                   CultureInfo.InvariantCulture,
                   out var seconds) &&
               seconds >= 0 &&
               seconds <= int.MaxValue
            ? (int)seconds
            : null;
    }

    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
    {
        throw new NotSupportedException();
    }
}
