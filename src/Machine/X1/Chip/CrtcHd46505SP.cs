using RetroEmu.Machine.X1.Hardware;

namespace RetroEmu
{
    namespace Machine.X1.Chip
    {
        internal class CrtcHd46505SP
        {
            public int HorizontalTotal => _registers[0] + 1;

            public int HorizontalDisplayed => _registers[1];

            public int VerticalDisplayed => _registers[6];

            public int CharacterHeight => _registers[9] + 1;

            public int LinesPerFrame => ((_registers[4] + 1) * CharacterHeight) + _registers[5];

            public int DisplayLines => _registers[6] * CharacterHeight;

            public int VerticalSyncStartLine => _registers[7] * CharacterHeight;

            public int VerticalSyncLines => _registers[3] >> 4;

            public ushort StartAddress => (ushort)((_registers[12] << 8) + _registers[13]);

            private readonly byte[] _registers = new byte[18];

            private static readonly byte[] RegisterMask = [
                0xff, 0xff, 0xff, 0xff, 0x7f, 0x1f, 0x7f, 0x7f, 0xf3,
                0x1f, 0x7f, 0x1f, 0x3f, 0xff, 0x3f, 0xff, 0x3f, 0xff,
            ];

            private readonly X1Clock _x1Clock;

            private byte _addressRegister;

            internal CrtcHd46505SP(X1Clock x1Clock)
            {
                _x1Clock = x1Clock;
            }

            public void WritePort1800(byte value) => _addressRegister = (byte)(value & 0x1f);

            public void WritePort1801(byte value)
            {
                if (_addressRegister <= 15)
                {
                    _registers[_addressRegister] = (byte)(value & RegisterMask[_addressRegister]);
                }
            }

            public byte ReadPort1801() =>
                 (_addressRegister >= 14 && _addressRegister <= 17) ? _registers[_addressRegister] : (byte)0xff;

            public (ushort MemoryAddress, byte RasterAddress) GetCurrentAddress()
            {
                var frameClock = _x1Clock.TotalTicks % X1Timing.CpuTicksPerFrame;
                var line = frameClock * LinesPerFrame / X1Timing.CpuTicksPerFrame;

                var currentLine = (int)line;
                var colProgress = line - currentLine;
                var currentCol = (int)(colProgress * HorizontalTotal);

                var charRow = currentLine / CharacterHeight;
                var rasterAddress = (byte)(currentLine % CharacterHeight);

                var ma = StartAddress + (charRow * HorizontalDisplayed) + currentCol;

                return ((ushort)(ma & 0x7ff), rasterAddress);
            }
        }
    }
}
