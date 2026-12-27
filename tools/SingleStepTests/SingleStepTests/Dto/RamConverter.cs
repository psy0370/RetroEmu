using System.Text.Json;
using System.Text.Json.Serialization;

namespace SingleStepTests.Dto
{
    public sealed class RamConverter : JsonConverter<(ushort, byte)[]>
    {
        public override (ushort, byte)[] Read(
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

            var list = new List<(ushort, byte)>();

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

                if (!reader.Read() || !reader.TryGetByte(out var data))
                {
                    throw new JsonException("byte に変換できません。");
                }

                if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray)
                {
                    throw new JsonException("要素が２つではありません。");
                }

                list.Add((address, data));
            }

            throw new JsonException("JSONの終端に予期せず到達しました。");
        }

        public override void Write(Utf8JsonWriter writer, (ushort, byte)[] value, JsonSerializerOptions options) =>
            throw new NotImplementedException();
    }
}
