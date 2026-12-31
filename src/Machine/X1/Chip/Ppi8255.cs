using RetroEmu.Machine.X1.Hardware;

namespace RetroEmu
{
    namespace Machine.X1.Chip
    {
        internal class Ppi8255
        {
            public event Action? GramDualAccessEnabled;

            public Func<bool>? GetPossibleReceiveData;

            public Func<bool>? GetIplSelected;

            private readonly X1Clock _x1Clock;

            private readonly CrtcHd46505SP _crtcHd46505SP;

            private byte _portA;

            private byte _portC;

            internal Ppi8255(X1Clock x1Clock, CrtcHd46505SP crtcHd46505SP)
            {
                _x1Clock = x1Clock;
                _crtcHd46505SP = crtcHd46505SP;
            }

            public bool IsColumn40 => (_portC & 0x40) != 0;

            public void WritePort1a00(byte value) => _portA = value;

            public byte ReadPort1a00() => _portA;

            public byte ReadPort1a01()
            {
                byte value = 0x00;

                var frameClock = _x1Clock.TotalTicks % X1Timing.CpuTicksPerFrame;
                var line = frameClock * _crtcHd46505SP.LinesPerFrame / X1Timing.CpuTicksPerFrame;

                if (line < _crtcHd46505SP.DisplayLines)
                {
                    value |= 0x80;
                }
                if (GetPossibleReceiveData!.Invoke())
                {
                    value |= 0x20;
                }
                if (!GetIplSelected!.Invoke())
                {
                    value |= 0x10;
                }
                if (_crtcHd46505SP.VerticalSyncStartLine <= line &&
                    line < (_crtcHd46505SP.VerticalSyncStartLine + _crtcHd46505SP.VerticalSyncLines))
                {
                    value |= 0x04;
                }

                return value;
            }

            public void WritePort1a02(byte value) => UpdatePortC(value);

            public byte ReadPort1a02() => _portC;

            public void WritePort1a03(byte value)
            {
                if ((value & 0x80) == 0)
                {
                    var bit = (value >> 1) & 0x07;
                    var mask = 1 << bit;
                    var newC = (value & 0x01) == 0 ? _portC & ~mask : _portC | mask;
                    UpdatePortC((byte)newC);
                }
                else
                {
                    _portA = 0x00;
                    _portC = 0x00;
                }
            }

            private void UpdatePortC(byte value)
            {
                var oldC = _portC;
                _portC = value;
                if ((oldC & ~_portC & 0x20) != 0)
                {
                    GramDualAccessEnabled?.Invoke();
                }
            }
        }
    }
}
