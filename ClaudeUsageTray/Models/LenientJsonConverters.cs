using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClaudeUsageTray.Models;

// Claude 사용량 응답(UsageResponse)의 필드 하나가 형식을 바꿔도 응답 전체를 잃지 않게 하는 변환기들(#86).
// System.Text.Json 은 숫자·참거짓 자리에 null·문자열이, 문자열 자리에 숫자가 오면 JsonException 으로 Deserialize 전체를
// 실패시킨다 — 그러면 그 필드와 상관없는 5시간·7일 게이지까지 함께 사라진다. 이 변환기를 단 필드는 읽을 수 없는 값을
// 필드가 없을 때와 같은 기본값으로 두고 넘어간다(Codex 의 used_percent 가 숫자가 아니면 0 인 것과 같은 규칙, #201).
// 숫자를 담은 문자열("42.5")은 숫자로 읽는다. 쓰기(직렬화)는 평소와 같다.

internal static class LenientJson
{
    public static double? ReadDouble(ref Utf8JsonReader reader)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Number when reader.TryGetDouble(out var number) && double.IsFinite(number):
                return number;
            case JsonTokenType.String when double.TryParse(reader.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                                           && double.IsFinite(parsed):
                return parsed;
            default:
                reader.Skip(); // 객체·배열이면 끝까지 건너뛴다(값 하나는 그대로)
                return null;
        }
    }

    public static int? ReadInt32(ref Utf8JsonReader reader)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Number when reader.TryGetInt32(out var number):
                return number;
            case JsonTokenType.String when int.TryParse(reader.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed):
                return parsed;
            default:
                reader.Skip();
                return null;
        }
    }
}

/// <summary>읽을 수 없으면 0(필드가 없을 때와 같다).</summary>
internal sealed class LenientDoubleConverter : JsonConverter<double>
{
    public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        LenientJson.ReadDouble(ref reader) ?? 0;

    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value);
}

/// <summary>읽을 수 없으면 null(모름).</summary>
internal sealed class LenientNullableDoubleConverter : JsonConverter<double?>
{
    public override double? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        LenientJson.ReadDouble(ref reader);

    public override void Write(Utf8JsonWriter writer, double? value, JsonSerializerOptions options)
    {
        if (value is { } number) writer.WriteNumberValue(number);
        else writer.WriteNullValue();
    }
}

/// <summary>읽을 수 없으면 null(모름).</summary>
internal sealed class LenientNullableInt32Converter : JsonConverter<int?>
{
    public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        LenientJson.ReadInt32(ref reader);

    public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
    {
        if (value is { } number) writer.WriteNumberValue(number);
        else writer.WriteNullValue();
    }
}

/// <summary>true 일 때만 true. null·문자열 등 그 밖의 값은 false(필드가 없을 때와 같다).</summary>
internal sealed class LenientBooleanConverter : JsonConverter<bool>
{
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is JsonTokenType.True) return true;
        reader.Skip();
        return false;
    }

    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
        writer.WriteBooleanValue(value);
}

/// <summary>문자열이 아니면 null(모름).</summary>
internal sealed class LenientStringConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String) return reader.GetString();
        reader.Skip();
        return null;
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value is null) writer.WriteNullValue();
        else writer.WriteStringValue(value);
    }
}
