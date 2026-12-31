namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        [Flags]
        public enum GramPlane
        {
            None = 0,
            Blue = 1,
            Red = 2,
            Green = 4,
        }

        public class X1Gram
        {
            private const int PlaneSize = 0x4000;

            private const int PlaneCount = 3;

            private readonly byte[] _buffer = new byte[PlaneSize * PlaneCount];

            public ReadOnlyMemory<byte> Blue => _buffer.AsMemory(0, PlaneSize);

            public ReadOnlyMemory<byte> Red => _buffer.AsMemory(PlaneSize, PlaneSize);

            public ReadOnlyMemory<byte> Green => _buffer.AsMemory(PlaneSize * 2, PlaneSize);

            public void Write(GramPlane planes, ushort offset, byte value)
            {
                if (planes.HasFlag(GramPlane.Blue))
                {
                    _buffer[offset] = value;
                }
                if (planes.HasFlag(GramPlane.Red))
                {
                    _buffer[offset + PlaneSize] = value;
                }
                if (planes.HasFlag(GramPlane.Green))
                {
                    _buffer[offset + (PlaneSize * 2)] = value;
                }
            }

            public byte Read(GramPlane plane, ushort offset) => plane switch
            {
                GramPlane.Blue => _buffer[offset],
                GramPlane.Red => _buffer[offset + PlaneSize],
                GramPlane.Green => _buffer[offset + (PlaneSize * 2)],
                _ => throw new ArgumentOutOfRangeException(nameof(plane), plane, "複数のプレーンは指定できません。"),
            };
        }
    }
}
