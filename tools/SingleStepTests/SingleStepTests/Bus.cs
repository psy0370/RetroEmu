using RetroEmu.Core.Abstraction.Interface;
using SingleStepTests.Dto;

namespace SingleStepTests
{
    public class Bus : IMemoryBus, IIoBus
    {
        private readonly byte[] _memory = new byte[ushort.MaxValue + 1];
        private readonly (ushort Address, byte? Data, string Direction)[] _ports;
        private int _ioReadCounter = 0;

        public List<(int Tick, ushort Address, byte Data, string Pins)> AccessHistory { get; } = [];
        public int CurrentTick { get; set; } = 0;

        public Func<int, int>? GetTick { get; set; }

        public byte ReadByte(ushort address) => ReadByte(address, recordHistory: true);

        public byte ReadByte(ushort address, bool recordHistory)
        {
            var value = _memory[address];
            if (recordHistory)
            {
                AccessHistory.Add((GetTick!(CurrentTick), address, value, "r-m-"));
            }
            return value;
        }

        public void WriteByte(ushort address, byte value)
        {
            AccessHistory.Add((GetTick!(CurrentTick), address, value, "-wm-"));
            _memory[address] = value;
        }

        public byte ReadIo(ushort port)
        {
            byte value = 0xff;
            if (_ports.Length > _ioReadCounter && port == _ports[_ioReadCounter].Address)
            {
                value = _ports[_ioReadCounter++].Data ?? 0xff;
            }

            AccessHistory.Add((GetTick!(CurrentTick), port, value, "r--i"));
            return value;
        }

        public void WriteIo(ushort port, byte value) =>
            AccessHistory.Add((GetTick!(CurrentTick), port, value, "-w-i"));

        public Bus(TestCase testCase)
        {
            _ports = [.. testCase.Ports.Where(x => x.Direction == "r")];

            foreach (var (address, data) in testCase.Initial!.Ram)
            {
                _memory[address] = data;
            }
        }
    }
}
