namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        internal class X1Text
        {
            private const int VramSize = 0x0800;

            private readonly byte[] _attribute = new byte[VramSize];

            private readonly byte[] _text = new byte[VramSize];

            public void WriteAttribute(ushort offset, byte value) => _attribute[offset & 0x07ff] = value;

            public byte ReadAttribute(ushort offset) => _attribute[offset & 0x07ff];

            public void WriteText(ushort offset, byte value) => _text[offset & 0x07ff] = value;

            public byte ReadText(ushort offset) => _text[offset & 0x07ff];
        }
    }
}
