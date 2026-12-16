using RetroEmu.Core.Abstraction.Interface;

namespace RetroEmu
{
    namespace Core.Tests
    {
        internal sealed class TestBus : IMemoryBus, IIoBus
        {
            private readonly byte[] _memory = new byte[ushort.MaxValue + 1];

            public byte DefaultIoReadValue { get; set; } = 0xFF;
            public List<(ushort Port, byte Value)> IoWrites { get; } = [];

            public void LoadAt(ushort address, params byte[] bytes)
            {
                foreach (var data in bytes)
                {
                    _memory[address] = data;
                    address = (ushort)(address + 1);
                }
            }

            public byte ReadByte(ushort address) => _memory[address];

            public void WriteByte(ushort address, byte value) => _memory[address] = value;

            public byte ReadIo(ushort port) => DefaultIoReadValue;

            public void WriteIo(ushort port, byte value) => IoWrites.Add((port, value));
        }
    }
}
