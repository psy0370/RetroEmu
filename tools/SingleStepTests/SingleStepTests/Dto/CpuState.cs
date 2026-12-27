using System.Text.Json.Serialization;

namespace SingleStepTests.Dto
{
    public class CpuState
    {
        [JsonPropertyName("pc")]
        public ushort Pc { get; init; }

        [JsonPropertyName("sp")]
        public ushort Sp { get; init; }

        [JsonPropertyName("a")]
        public byte A { get; init; }

        [JsonPropertyName("b")]
        public byte B { get; init; }

        [JsonPropertyName("c")]
        public byte C { get; init; }

        [JsonPropertyName("d")]
        public byte D { get; init; }

        [JsonPropertyName("e")]
        public byte E { get; init; }

        [JsonPropertyName("f")]
        public byte F { get; init; }

        [JsonPropertyName("h")]
        public byte H { get; init; }

        [JsonPropertyName("l")]
        public byte L { get; init; }

        [JsonPropertyName("i")]
        public byte I { get; init; }

        [JsonPropertyName("r")]
        public byte R { get; init; }

        [JsonPropertyName("ei")]
        public byte Ei { get; init; }

        [JsonPropertyName("wz")]
        public ushort Wz { get; init; }

        [JsonPropertyName("ix")]
        public ushort Ix { get; init; }

        [JsonPropertyName("iy")]
        public ushort Iy { get; init; }

        [JsonPropertyName("af_")]
        public ushort Af_ { get; init; }

        [JsonPropertyName("bc_")]
        public ushort Bc_ { get; init; }

        [JsonPropertyName("de_")]
        public ushort De_ { get; init; }

        [JsonPropertyName("hl_")]
        public ushort Hl_ { get; init; }

        [JsonPropertyName("im")]
        public int Im { get; init; }

        [JsonPropertyName("p")]
        public ushort P { get; init; }

        [JsonPropertyName("q")]
        public ushort Q { get; init; }

        [JsonPropertyName("iff1")]
        public int Iff1 { get; init; }

        [JsonPropertyName("iff2")]
        public int Iff2 { get; init; }

        [JsonPropertyName("ram")]
        [JsonConverter(typeof(RamConverter))]
        public (ushort Address, byte Data)[] Ram { get; init; } = [];
    }
}
