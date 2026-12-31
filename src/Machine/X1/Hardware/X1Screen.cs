using RetroEmu.Machine.X1.Chip;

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

            private readonly X1Rom _x1Rom;

            private readonly X1Palette _x1Palette;

            private readonly X1Text _x1Text;

            private readonly X1Gram _x1Gram;

            private readonly CrtcHd46505SP _crtcHd46505SP;

            public ReadOnlyMemory<uint> Buffer => _buffer;

            private int _frameCounter;

            public X1Screen(
                X1Rom x1Rom,
                X1Palette x1Palette,
                X1Text x1Text,
                X1Gram x1Gram,
                CrtcHd46505SP crtcHd46505SP
            )
            {
                _x1Rom = x1Rom;
                _x1Palette = x1Palette;
                _x1Text = x1Text;
                _x1Gram = x1Gram;
                _crtcHd46505SP = crtcHd46505SP;
            }

            public void Render()
            {
                var isCols40 = _crtcHd46505SP.HorizontalDisplayed <= 40;
                var cols = isCols40 ? Cols40 : Cols80;
                var rows = Math.Min(_crtcHd46505SP.VerticalDisplayed, Rows);
                var stride = Math.Min(_crtcHd46505SP.HorizontalDisplayed, Cols80);
                var dotWidth = isCols40 ? 2 : 1;
                var blinkOn = (_frameCounter & 0x20) != 0;
                var gramPalette = _x1Palette.GetPalette();
                var priority = _x1Palette.ReadPriority();
                var startAddress = _crtcHd46505SP.StartAddress;

                Array.Clear(_buffer);
                for (var row = 0; row < rows; row++)
                {
                    for (var col = 0; col < cols; col++)
                    {
                        var offset = ((row * stride) + col + startAddress) & (isCols40 ? 0x03ff : 0x07ff);
                        var attribute = _x1Text.ReadAttribute((ushort)offset);
                        var character = _x1Text.ReadText((ushort)offset);

                        var attributeColorIndex = attribute & 0x07;
                        var isInverted = (attribute & 0x08) != 0;
                        var isBlinkPhase = blinkOn && (attribute & 0x10) != 0;

                        var invert = isInverted ^ isBlinkPhase;
                        var fgColorIndex = invert ? ~attributeColorIndex & 0x07 : attributeColorIndex;
                        var bgColorIndex = invert ? 7 : 0;

                        var cgromOffset = character * 8;
                        var xOffset = isCols40 ? col * 16 : col * 8;

                        for (var y = 0; y < 8; y++)
                        {
                            var gramOffset = (ushort)(offset + (y * 0x0800));
                            var blueBits = _x1Gram.Read(GramPlane.Blue, gramOffset);
                            var redBits = _x1Gram.Read(GramPlane.Red, gramOffset);
                            var greenBits = _x1Gram.Read(GramPlane.Green, gramOffset);

                            var linePattern = _x1Rom.ReadCgRom((ushort)(cgromOffset + y));
                            var pixelRowOffset = (((row * 8) + y) * Width) + xOffset;

                            for (var x = 0; x < 8; x++)
                            {
                                var textDot = (linePattern & (0x80 >> x)) != 0;
                                var textColorIndex = textDot ? fgColorIndex : bgColorIndex;
                                var hasTextPixel = textColorIndex != 0;
                                var textColor = Palette[textColorIndex];

                                var gramMask = 0x80 >> x;
                                var gramPaletteIndex = 0;
                                if ((blueBits & gramMask) != 0)
                                {
                                    gramPaletteIndex |= 1;
                                }

                                if ((redBits & gramMask) != 0)
                                {
                                    gramPaletteIndex |= 2;
                                }

                                if ((greenBits & gramMask) != 0)
                                {
                                    gramPaletteIndex |= 4;
                                }

                                for (var dx = 0; dx < dotWidth; dx++)
                                {
                                    var finalColor =
                                        hasTextPixel && (priority & (1 << gramPaletteIndex)) == 0
                                            ? textColor
                                            : gramPalette[gramPaletteIndex];

                                    _buffer[pixelRowOffset + (x * dotWidth) + dx] = finalColor;
                                }
                            }
                        }
                    }
                }

                _frameCounter++;
            }
        }
    }
}
