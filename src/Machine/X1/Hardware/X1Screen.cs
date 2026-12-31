using RetroEmu.Machine.X1.Chip;

namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        internal class X1Screen
        {
            public const int Width = 640;

            public const int Height = 200;

            private const int Cols40 = 40;

            private const int Cols80 = 80;

            private const int Rows = 25;

            private static readonly uint[] Palette =
            [
                0xff000000, 0xff0000ff, 0xffff0000, 0xffff00ff, 0xff00ff00, 0xff00ffff, 0xffffff00, 0xffffffff,
            ];

            private readonly uint[] _buffer = new uint[Width * Height];

            private readonly X1Rom _x1Rom;

            private readonly X1Palette _x1Palette;

            private readonly X1Pcg _x1Pcg;

            private readonly X1Text _x1Text;

            private readonly X1Gram _x1Gram;

            private readonly Ppi8255 _ppi8255;

            private readonly CrtcHd46505SP _crtcHd46505SP;

            public ReadOnlyMemory<uint> Buffer => _buffer;

            private int _frameCounter;

            internal X1Screen(
                X1Rom x1Rom,
                X1Palette x1Palette,
                X1Pcg x1Pcg,
                X1Text x1Text,
                X1Gram x1Gram,
                Ppi8255 ppi8255,
                CrtcHd46505SP crtcHd46505SP
            )
            {
                _x1Rom = x1Rom;
                _x1Palette = x1Palette;
                _x1Pcg = x1Pcg;
                _x1Text = x1Text;
                _x1Gram = x1Gram;
                _ppi8255 = ppi8255;
                _crtcHd46505SP = crtcHd46505SP;
            }

            public void Render()
            {
                var cols = _ppi8255.IsColumn40 ? Cols40 : Cols80;
                var rows = Math.Min(_crtcHd46505SP.VerticalDisplayed, Rows);
                var stride = Math.Min(_crtcHd46505SP.HorizontalDisplayed, Cols80);
                var dotWidth = _ppi8255.IsColumn40 ? 2 : 1;
                var blinkOn = (_frameCounter & 0x20) != 0;
                var gramPalette = _x1Palette.GetPalette();
                var priority = _x1Palette.ReadPriority();
                var startAddress = _crtcHd46505SP.StartAddress;

                Array.Clear(_buffer);
                var raster = 0;
                for (var row = 0; row < rows; row++)
                {
                    for (var y = 0; y < 8; y++)
                    {
                        var isLastDoubleHeight = false;

                        var prevAttribute = 0;
                        byte bluePattern = 0;
                        byte redPattern = 0;
                        byte greenPattern = 0;

                        for (var col = 0; col < cols; col++)
                        {
                            var offset = ((row * stride) + col + startAddress) & 0x07ff;
                            var attribute = _x1Text.ReadAttribute((ushort)offset);
                            var character = _x1Text.ReadText((ushort)offset);

                            var attributeColorIndex = attribute & 0x07;
                            var isInverted = (attribute & 0x08) != 0;
                            var isBlinkPhase = blinkOn && (attribute & 0x10) != 0;
                            var invert = isInverted ^ isBlinkPhase;
                            var isPcg = (attribute & 0x20) != 0;
                            var isDoubleHeight = (attribute & 0x40) != 0;
                            var isDoubleWidth = (attribute & 0x80) != 0;

                            if (!isDoubleHeight)
                            {
                                raster = y;
                            }
                            isLastDoubleHeight = isDoubleHeight;

                            var patternOffset = (ushort)((character * 8) + raster);

                            var gramOffset = (ushort)(offset + (y * 0x0800));
                            var blueBits = _x1Gram.Read(GramPlane.Blue, gramOffset);
                            var redBits = _x1Gram.Read(GramPlane.Red, gramOffset);
                            var greenBits = _x1Gram.Read(GramPlane.Green, gramOffset);

                            var isOddAddress = (offset & 1) != 0;
                            var isContinuation = isOddAddress && (prevAttribute & 0x80) != 0;
                            if (!isContinuation)
                            {
                                if (isPcg)
                                {
                                    bluePattern = _x1Pcg.Read(PcgPlane.Blue, patternOffset);
                                    redPattern = _x1Pcg.Read(PcgPlane.Red, patternOffset);
                                    greenPattern = _x1Pcg.Read(PcgPlane.Green, patternOffset);
                                }
                                else
                                {
                                    var linePattern = _x1Rom.ReadCgRom(patternOffset);
                                    bluePattern = linePattern;
                                    redPattern = linePattern;
                                    greenPattern = linePattern;
                                }
                            }

                            var xOffset = col * 8 * dotWidth;
                            var pixelRowOffset = (((row * 8) + y) * Width) + xOffset;

                            for (var x = 0; x < 8; x++)
                            {
                                var mask = 0x80 >> x;
                                var textMask = isDoubleWidth ? 0x80 >> (x >> 1) : mask;

                                var colorIndex = 0;
                                if ((bluePattern & textMask) != 0)
                                {
                                    colorIndex |= 1;
                                }
                                if ((redPattern & textMask) != 0)
                                {
                                    colorIndex |= 2;
                                }
                                if ((greenPattern & textMask) != 0)
                                {
                                    colorIndex |= 4;
                                }

                                colorIndex &= attributeColorIndex;
                                var textColorIndex = invert ? (~colorIndex & 0x07) : colorIndex;

                                var hasTextPixel = textColorIndex != 0;
                                var textColor = Palette[textColorIndex];

                                var gramPaletteIndex = 0;
                                if ((blueBits & mask) != 0)
                                {
                                    gramPaletteIndex |= 1;
                                }
                                if ((redBits & mask) != 0)
                                {
                                    gramPaletteIndex |= 2;
                                }
                                if ((greenBits & mask) != 0)
                                {
                                    gramPaletteIndex |= 4;
                                }

                                var finalColor =
                                    hasTextPixel && (priority & (1 << gramPaletteIndex)) == 0
                                        ? textColor
                                        : gramPalette[gramPaletteIndex];

                                for (var dx = 0; dx < dotWidth; dx++)
                                {
                                    _buffer[pixelRowOffset + (x * dotWidth) + dx] = finalColor;
                                }
                            }

                            if (isDoubleWidth)
                            {
                                bluePattern <<= 4;
                                redPattern <<= 4;
                                greenPattern <<= 4;
                            }
                            else
                            {
                                bluePattern = 0;
                                redPattern = 0;
                                greenPattern = 0;
                            }

                            prevAttribute = attribute;
                        }

                        if (!isLastDoubleHeight || (y & 1) != 0)
                        {
                            raster = (raster + 1) & 7;
                        }
                    }
                }

                _frameCounter++;
            }
        }
    }
}
