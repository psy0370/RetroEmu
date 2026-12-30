namespace RetroEmu
{
    namespace Machine.X1.Chip
    {
        public class CrtcHd46505SP
        {
            public ReadOnlyMemory<byte> R => _r;

            private readonly byte[] _r = new byte[18];

            private readonly byte[] _registerMask = [
                0xff, 0xff, 0xff, 0xff, 0x7f, 0x1f, 0x7f, 0x7f, 0xf3,
                0x1f, 0x7f, 0x1f, 0x3f, 0xff, 0x3f, 0xff, 0x3f, 0xff,
            ];

            private byte _ar;

            public void WritePort1800(byte value)
            {
                _ar = (byte)(value & 0x1f);
            }

            public void WritePort1801(byte value)
            {
                if (_ar <= 15)
                {
                    _r[_ar] = (byte)(value & _registerMask[_ar]);
                }
            }

            public byte ReadPort1801() => (_ar >= 14 && _ar <= 17) ? _r[_ar] : (byte)0xff;
        }
    }
}
