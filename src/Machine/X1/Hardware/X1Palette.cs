namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        internal enum GraphicPalette : int
        {
            Blue = 0,
            Red = 1,
            Green = 2,
        }

        internal class X1Palette
        {
            private readonly byte[] _palette = [
                0xaa,   // Blue
                0xcc,   // Red
                0xf0,   // Green
            ];

            private byte _renderringPriority;

            public void Write(GraphicPalette palette, byte value) => _palette[(int)palette] = value;

            public void WritePriority(byte value) => _renderringPriority = value;

            public byte ReadPriority() => _renderringPriority;

            public uint[] GetPalette()
            {
                var palette = new uint[8];
                for (var i = 0; i < 8; i++)
                {
                    var mask = 1 << i;
                    var b = (_palette[0] & mask) != 0 ? 0x000000ffu : 0;
                    var r = (_palette[1] & mask) != 0 ? 0x00ff0000u : 0;
                    var g = (_palette[2] & mask) != 0 ? 0x0000ff00u : 0;

                    palette[i] = 0xff000000u | r | g | b;
                }
                return palette;
            }
        }
    }
}
