namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        public enum GraphicPalette : int
        {
            Blue = 0,
            Red = 1,
            Green = 2,
        }

        public class X1Palette
        {
            private readonly byte[] _palette = [
                0xaa,   // Blue
                0xcc,   // Red
                0xf0,   // Green
            ];

            public void Write(GraphicPalette palette, byte value) => _palette[(int)palette] = value;
        }
    }
}
