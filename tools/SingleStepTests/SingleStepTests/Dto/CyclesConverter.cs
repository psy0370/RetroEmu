using System.Text.Json;
using System.Text.Json.Serialization;

namespace SingleStepTests.Dto
{
    public sealed class CyclesConverter : JsonConverter<(ushort, byte?, string)[]>
    {
        public override (ushort, byte?, string)[] Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return [];
            }

            if (reader.TokenType != JsonTokenType.StartArray)
            {
                throw new JsonException("外側の配列ではありません。");
            }

            var list = new List<(ushort, byte?, string)>();

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndArray)
                {
                    return [.. list];
                }

                if (reader.TokenType != JsonTokenType.StartArray)
                {
                    throw new JsonException("内側の要素が配列ではありません。");
                }

                if (!reader.Read() || !reader.TryGetUInt16(out var address))
                {
                    throw new JsonException("ushort に変換できません。");
                }

                byte? data;
                if (!reader.Read() || reader.TokenType == JsonTokenType.Null)
                {
                    data = null;
                }
                else if (!reader.TryGetByte(out var d))
                {
                    throw new JsonException("byte? に変換できません。");
                }
                else
                {
                    data = d;
                }

                string text;
                if (!reader.Read() || reader.TokenType != JsonTokenType.String)
                {
                    throw new JsonException("文字列ではありません。");
                }
                else
                {
                    text = reader.GetString()!;
                }

                if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray)
                {
                    throw new JsonException("要素が３つではありません。");
                }

                list.Add((address, data, text));
            }

            throw new JsonException("JSONの終端に予期せず到達しました。");
        }

        public override void Write(
            Utf8JsonWriter writer,
            (ushort, byte?, string)[] value,
            JsonSerializerOptions options
        ) => throw new NotImplementedException();
    }
}
