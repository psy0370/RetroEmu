using System.Text.Json.Serialization;

namespace SingleStepTests.Dto
{
    public class TestCase
    {
        [JsonPropertyName("name")]
        public required string Name { get; init; }

        [JsonPropertyName("initial")]
        public CpuState? Initial { get; init; }

        [JsonPropertyName("final")]
        public CpuState? Final { get; init; }

        [JsonPropertyName("cycles")]
        [JsonConverter(typeof(CyclesConverter))]
        public (ushort Address, byte? Data, string Pins)[] Cycles { get; init; } = [];

        [JsonPropertyName("ports")]
        [JsonConverter(typeof(CyclesConverter))]
        public (ushort Address, byte? Data, string Direction)[] Ports { get; init; } = [];
    }
}
