using RetroEmu.Core.Abstraction.Interface;

namespace RetroEmu
{
    namespace Core.Tests
    {
        internal sealed class TestBus : IMemoryBus, IIoBus
        {
            private readonly byte[] _memory = new byte[ushort.MaxValue + 1];

            private readonly byte[] _io = [.. Enumerable.Repeat<byte>(0xff, ushort.MaxValue + 1)];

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

            public byte ReadIo(ushort port) => _io[port];

            public void WriteIo(ushort port, byte value) => _io[port] = value;
        }
    }
}
