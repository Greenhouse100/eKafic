using System.Text.Json;
using System.Text.Json.Serialization;
using eKafic.Services.Helpers;

namespace eKafic.API.Infrastructure;

/// <summary>
/// Vremena se u bazi čuvaju u UTC-u, pa ih API vraća sa oznakom zone ("Z") kako bi ih klijent
/// prikazao u lokalnom vremenu. Ulazna vremena bez oznake zone tumače se kao lokalno vrijeme kafića.
/// </summary>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Vrijeme.UUtc(reader.GetDateTime());

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) =>
        writer.WriteStringValue(DateTime.SpecifyKind(Vrijeme.UUtcIzBaze(value), DateTimeKind.Utc));
}
