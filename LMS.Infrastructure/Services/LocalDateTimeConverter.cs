using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LMS.Infrastructure.Services;

public class LocalDateTimeConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var date = DateTime.Parse(reader.GetString()!, CultureInfo.InvariantCulture);
        return date.ToLocalTime();
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var utcDate = value.ToUniversalTime();
        writer.WriteStringValue(utcDate.ToString("u", CultureInfo.InvariantCulture).Replace(" ", "T"));
    }
}