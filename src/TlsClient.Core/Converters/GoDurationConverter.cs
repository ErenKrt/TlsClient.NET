using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TlsClient.Core.Converters
{
    // Reference: https://pkg.go.dev/time#Duration
    internal sealed class GoDurationConverter : JsonConverter<TimeSpan>
    {
        private const long NanosecondsPerTick = 100;

        public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var nanoseconds))
                return TimeSpan.FromTicks(nanoseconds / NanosecondsPerTick);

            if (reader.TokenType == JsonTokenType.String &&
                TimeSpan.TryParseExact(reader.GetString(), "c", CultureInfo.InvariantCulture, out var duration))
                return duration;

            throw new JsonException("Expected a duration in nanoseconds or a TimeSpan string.");
        }

        public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(checked(value.Ticks * NanosecondsPerTick));
        }
    }
}
