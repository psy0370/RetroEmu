namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        public class X1Text
        {
            private const int VramSize = 0x1000;

            private readonly byte[] _attribute = new byte[VramSize];

            private readonly byte[] _text = new byte[VramSize];

            public ReadOnlyMemory<byte> Attribute => _attribute;

            public ReadOnlyMemory<byte> Text => _text;

            public void WriteAttribute(ushort offset, byte value) => _attribute[offset] = value;

            public byte ReadAttribute(ushort offset) => _attribute[offset];

            public void WriteText(ushort offset, byte value) => _text[offset] = value;

            public byte ReadText(ushort offset) => _text[offset];
        }
    }
}
