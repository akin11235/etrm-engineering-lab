using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EngineeringLab.Api.Settlement;

/// <summary>
/// Amounts travel as decimal strings ("4000.0000"), so a browser never turns them into floating point.
/// Reading accepts a string or a plain number.
/// </summary>
public sealed class DecimalStringConverter : JsonConverter<decimal>
{
    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String
            ? decimal.Parse(reader.GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture)
            : reader.GetDecimal();

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
}
