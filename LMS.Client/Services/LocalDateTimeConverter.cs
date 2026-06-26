using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LMS.Client.Services;

// DISABLED — intentionally not registered on any API client.
//
// LMS.Admin is a Blazor WebAssembly app, so this converter's ToLocalTime()/ToUniversalTime()
// shifted every DateTime into the *browser's* timezone — not a fixed UTC+4. The API already
// returns Baku wall-clock (via BakuTimeConverter.ToBaku), so a second browser-local conversion
// double-shifted the value (e.g. a Baku user saw 18:00 instead of 14:00).
//
// All DateTime fields are now Baku wall-clock from the API and must be deserialized verbatim.
// The class is kept (un-registered) only for reference; do not re-add it to JsonSerializerOptions.
//
// public class LocalDateTimeConverter : JsonConverter<DateTime>
// {
//     public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
//     {
//         var date = DateTime.Parse(reader.GetString()!, CultureInfo.InvariantCulture);
//         return date.ToLocalTime();
//     }
//
//     public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
//     {
//         var utcDate = value.ToUniversalTime();
//         writer.WriteStringValue(utcDate.ToString("u", CultureInfo.InvariantCulture).Replace(" ", "T"));
//     }
// }
