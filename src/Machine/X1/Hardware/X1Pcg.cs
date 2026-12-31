using System.Diagnostics;
using RetroEmu.Machine.X1.Chip;

namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        internal enum PcgPlane
        {
            Blue,
            Red,
            Green,
        }

        internal class X1Pcg
        {
            private const int PlaneSize = 0x0800;

            private const int PlaneCount = 3;

            private readonly byte[] _buffer = new byte[PlaneSize * PlaneCount];

            private readonly X1Rom _x1Rom;

            private readonly X1Text _x1Text;

            private readonly CrtcHd46505SP _crtcHd46505SP;

            internal X1Pcg(X1Rom x1Rom, X1Text x1Text, CrtcHd46505SP crtcHd46505SP)
            {
                _x1Rom = x1Rom;
                _x1Text = x1Text;
                _crtcHd46505SP = crtcHd46505SP;
            }

            public void Write(ushort port, byte value)
            {
                var (ma, ra) = _crtcHd46505SP.GetCurrentAddress();

                var character = _x1Text.ReadText(ma);
                var offset = (ushort)((character << 3) | (ra & 0x07));

                switch (port & 0xff00)
                {
                    case 0x1500:
                        _buffer[offset] = value;
                        break;

                    case 0x1600:
                        _buffer[offset + PlaneSize] = value;
                        break;

                    case 0x1700:
                        _buffer[offset + (PlaneSize * 2)] = value;
                        break;
                }
            }

            public byte Read(ushort port)
            {
                var (ma, ra) = _crtcHd46505SP.GetCurrentAddress();

                var character = _x1Text.ReadText(ma);
                var offset = (ushort)((character << 3) | (ra & 0x07));

                return (port & 0xff00) switch
                {
                    0x1400 => _x1Rom.ReadCgRom(offset),
                    0x1500 => _buffer[offset],
                    0x1600 => _buffer[offset + PlaneSize],
                    0x1700 => _buffer[offset + (PlaneSize * 2)],
                    _ => 0xff,
                };
            }

            public byte Read(PcgPlane plane, ushort offset) => plane switch
            {
                PcgPlane.Blue => _buffer[offset],
                PcgPlane.Red => _buffer[offset + PlaneSize],
                PcgPlane.Green => _buffer[offset + (PlaneSize * 2)],
                _ => throw new UnreachableException("不正なプレーンを指定しました。"),
            };
        }
    }
}
