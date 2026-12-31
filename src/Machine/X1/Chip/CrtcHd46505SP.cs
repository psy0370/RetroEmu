using RetroEmu.Machine.X1.Hardware;

namespace RetroEmu
{
    namespace Machine.X1.Chip
    {
        internal class CrtcHd46505SP
        {
            public int HorizontalTotal => _r[0] + 1;

            public int HorizontalDisplayed => _r[1];

            public int VerticalDisplayed => _r[6];

            public int CharacterHeight => _r[9] + 1;

            public int LinesPerFrame => ((_r[4] + 1) * CharacterHeight) + _r[5];

            public int DisplayLines => _r[6] * CharacterHeight;

            public int VerticalSyncStartLine => _r[7] * CharacterHeight;

            public int VerticalSyncLines => _r[3] >> 4;

            public ushort StartAddress => (ushort)((_r[12] << 8) + _r[13]);

            private readonly byte[] _r = new byte[18];

            private readonly byte[] _registerMask = [
                0xff, 0xff, 0xff, 0xff, 0x7f, 0x1f, 0x7f, 0x7f, 0xf3,
                0x1f, 0x7f, 0x1f, 0x3f, 0xff, 0x3f, 0xff, 0x3f, 0xff,
            ];

            private readonly X1Clock _x1Clock;

            private byte _ar;

            internal CrtcHd46505SP(X1Clock x1Clock)
            {
                _x1Clock = x1Clock;
            }

            public void WritePort1800(byte value) => _ar = (byte)(value & 0x1f);

            public void WritePort1801(byte value)
            {
                if (_ar <= 15)
                {
                    _r[_ar] = (byte)(value & _registerMask[_ar]);
                }
            }

            public byte ReadPort1801() => (_ar >= 14 && _ar <= 17) ? _r[_ar] : (byte)0xff;

            public (ushort MemoryAddress, byte RasterAddress) GetCurrentAddress()
            {
                if (LinesPerFrame <= 0 || CharacterHeight <= 0 || HorizontalTotal <= 0)
                {
                    return (StartAddress, 0);
                }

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
