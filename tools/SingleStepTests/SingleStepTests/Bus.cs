using RetroEmu.Core.Abstraction.Interface;
using SingleStepTests.Dto;

namespace SingleStepTests
{
    public class Bus : IMemoryBus, IIoBus
    {
        private readonly byte[] _memory = new byte[ushort.MaxValue + 1];
        private readonly (ushort Address, byte? Data, string Direction)[] _ports;
        private int _ioReadCounter = 0;

        public byte ReadByte(ushort address) => _memory[address];

        public void WriteByte(ushort address, byte value) => _memory[address] = value;

        public byte ReadIo(ushort port)
        {
            if (_ports.Length > _ioReadCounter && port == _ports[_ioReadCounter].Address)
            {
                return _ports[_ioReadCounter++].Data ?? 0xff;
            }

            return 0xff;
        }

        public void WriteIo(ushort port, byte value)
        {
        }

        public Bus(TestCase testCase)
        {
            _ports = [.. testCase.Ports.Where(x => x.Direction == "r")];

            foreach (var (address, data) in testCase.Initial!.Ram)
            {
                WriteByte(address, data);
            }
        }
    }
}
