using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Speakflow.Api.Content;

public sealed record CanonicalContentJson(string Json, string Hash)
{
    public static CanonicalContentJson Create(JsonElement document)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
            Write(writer, document);

        return new(Encoding.UTF8.GetString(buffer.WrittenSpan), Convert.ToHexString(SHA256.HashData(buffer.WrittenSpan)));
    }

    private static void Write(Utf8JsonWriter writer, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in value.EnumerateObject().OrderBy(property => property.Name, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(property.Name);
                    Write(writer, property.Value);
                }
                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in value.EnumerateArray())
                    Write(writer, item);
                writer.WriteEndArray();
                break;

            case JsonValueKind.Number:
                if (!TryReadInteger(value, out var number))
                    throw new ArgumentException("Số trong nội dung phải là số nguyên 32 bit.", nameof(value));
                writer.WriteNumberValue(number);
                break;

            case JsonValueKind.String:
                writer.WriteStringValue(value.GetString());
                break;

            default:
                value.WriteTo(writer);
                break;
        }
    }

    internal static bool TryReadInteger(JsonElement value, out int number)
    {
        number = 0;
        if (value.ValueKind != JsonValueKind.Number)
            return false;
        if (value.TryGetInt32(out number))
            return true;

        // Compare decimal digits exactly. Floating-point or decimal conversion could round a
        // fractional value to an apparent integer.
        var text = value.GetRawText().AsSpan();
        var negative = text[0] == '-';
        if (negative)
            text = text[1..];
        var exponentIndex = text.IndexOfAny('e', 'E');
        var coefficient = exponentIndex < 0 ? text : text[..exponentIndex];
        var decimalIndex = coefficient.IndexOf('.');
        var fractionalDigits = decimalIndex < 0 ? 0 : coefficient.Length - decimalIndex - 1;
        var digits = string.Concat(decimalIndex < 0 ? coefficient : coefficient[..decimalIndex],
            decimalIndex < 0 ? ReadOnlySpan<char>.Empty : coefficient[(decimalIndex + 1)..]).AsSpan().TrimStart('0');
        if (digits.IsEmpty)
            return true;

        var exponent = 0;
        if (exponentIndex >= 0 && !int.TryParse(text[(exponentIndex + 1)..], NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out exponent))
            return false;

        var shift = (long)exponent - fractionalDigits;
        var significant = digits.TrimEnd('0');
        shift += digits.Length - significant.Length;
        if (shift < 0 || significant.Length + shift > 10)
            return false;

        long absolute = 0;
        foreach (var digit in significant)
            absolute = absolute * 10 + (digit - '0');
        for (var index = 0; index < shift; index++)
            absolute *= 10;
        var integer = negative ? -absolute : absolute;
        if (integer is < int.MinValue or > int.MaxValue)
            return false;
        number = (int)integer;
        return true;
    }
}
