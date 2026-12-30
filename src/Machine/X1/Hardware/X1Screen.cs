namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        public class X1Screen
        {
            public const int Width = 640;

            public const int Height = 200;

            private const int Cols40 = 40;

            private const int Cols80 = 80;

            private const int Rows = 25;

            private readonly uint[] _buffer = new uint[Width * Height];

            private static readonly uint[] Palette =
            [
                0xff000000, 0xff0000ff, 0xffff0000, 0xffff00ff, 0xff00ff00, 0xff00ffff, 0xffffff00, 0xffffffff,
            ];

            private readonly ReadOnlyMemory<byte> _textAttribute;

            private readonly ReadOnlyMemory<byte> _textVram;

            private readonly ReadOnlyMemory<byte> _cgrom;

            private bool _isCols40 = true;

            public ReadOnlyMemory<uint> Buffer => _buffer;

            public X1Screen(
                ReadOnlyMemory<byte> textAttribute,
                ReadOnlyMemory<byte> textVram,
                ReadOnlyMemory<byte> cgrom
            )
            {
                _textAttribute = textAttribute;
                _textVram = textVram;
                _cgrom = cgrom;
            }

            public void Render()
            {
                var text = _textVram.Span;
                var attr = _textAttribute.Span;
                var cgrom = _cgrom.Span;

                var cols = _isCols40 ? Cols40 : Cols80;

                for (var row = 0; row < Rows; row++)
                {
                    for (var col = 0; col < cols; col++)
                    {
                        var offset = (row * cols) + col;
                        var attribute = attr[offset];
                        var character = text[offset];

                        var paletteIndex = attribute & 0x07;
                        var isReverse = (attribute & 0x08) != 0;

                        var fgColor = isReverse ? 0xff000000 : Palette[paletteIndex];
                        var bgColor = isReverse ? Palette[paletteIndex] : 0xff000000;

                        var cgromOffset = character * 8;
                        var xOffset = _isCols40 ? col * 16 : col * 8;

                        for (var y = 0; y < 8; y++)
                        {
                            var linePattern = cgrom[cgromOffset + y];
                            var pixelRowOffset = (((row * 8) + y) * Width) + xOffset;

                            if (_isCols40)
                            {
                                for (var x = 0; x < 8; x++)
                                {
                                    var isDotOn = (linePattern & (0x80 >> x)) != 0;
                                    var color = isDotOn ? fgColor : bgColor;

                                    _buffer[pixelRowOffset + (x * 2)] = color;
                                    _buffer[pixelRowOffset + (x * 2) + 1] = color;
                                }
                            }
                            else
                            {
                                for (var x = 0; x < 8; x++)
                                {
                                    var isDotOn = (linePattern & (0x80 >> x)) != 0;
                                    _buffer[pixelRowOffset + x] = isDotOn ? fgColor : bgColor;
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}
