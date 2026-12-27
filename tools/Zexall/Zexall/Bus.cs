using RetroEmu.Core.Abstraction.Interface;

namespace Zexall
{
    public class Bus : IMemoryBus, IIoBus
    {
        private readonly byte[] _memory = new byte[ushort.MaxValue + 1];

        public byte ReadByte(ushort address) => _memory[address];

        public void WriteByte(ushort address, byte value) => _memory[address] = value;

        public byte ReadIo(ushort port) => 0xff;

        public void WriteIo(ushort port, byte value)
        {
        }

        public Bus(ushort loadAddress, string comPath)
        {
            var comBody = File.ReadAllBytes(comPath);
            if (comBody.Length + loadAddress > _memory.Length)
            {
                throw new IndexOutOfRangeException("ファイルサイズが大きすぎる");
            }

            Array.Copy(comBody, 0, _memory, loadAddress, comBody.Length);
        }
    }
}
