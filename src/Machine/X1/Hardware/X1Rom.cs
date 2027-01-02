using System.Security.Cryptography;

namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        internal class X1Rom
        {
            private const string IplRomName = "IPLROM.X1";

            private const string IplRomHash = "e6295a523008688421991b651ab61de392b28c67bec9efbf040b0004e4b70a2a";

            private const string FontRomName = "CGROM.X1";

            private const string FontRomHash = "2ce875255d64002589831e68825fbb36b7827be538dd030ffabb907b3c07610b";

            private const string KanjiRomName = "KANJI.X1";

            private const string KanjiRomHash = "aa6346891338f7386eb8e6d0b46ce1fbb7f10e8e4dd07469f48ae0c85f977a3e";

            private readonly byte[] _ipl = new byte[4096];

            private readonly byte[] _cgrom = new byte[2048];

            private readonly byte[] _kanji = new byte[0xFF80 * 2];

            internal X1Rom(string romPath)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(romPath);

                var iplPath = Path.Combine(romPath, IplRomName);
                var fontPath = Path.Combine(romPath, FontRomName);
                var kanjiPath = Path.Combine(romPath, KanjiRomName);

                LoadRomFile(_ipl, iplPath, IplRomHash);
                LoadRomFile(_cgrom, fontPath, FontRomHash);
                LoadRomFile(_kanji, kanjiPath, KanjiRomHash);
            }

            public byte ReadIpl(ushort address) => _ipl[address];

            public byte ReadCgRom(ushort offset) => _cgrom[offset];

            public byte ReadKanji(ushort address, bool isRight = false) =>
                ((address * 2) + (isRight ? 1 : 0)) >= _kanji.Length
                    ? (byte)0xff
                    : _kanji[(address * 2) + (isRight ? 1 : 0)];

            private static void LoadRomFile(byte[] buffer, string romFilePath, string hash)
            {
                var fileInfo = new FileInfo(romFilePath);

                if (!fileInfo.Exists)
                {
                    throw new InvalidDataException($"ファイルが見つかりません。\n{romFilePath}");
                }
                if (fileInfo.Length != buffer.Length)
                {
                    throw new InvalidDataException($"ファイルサイズが異なります。\n{romFilePath}");
                }

                using var stream = fileInfo.OpenRead();
                stream.ReadExactly(buffer);

                var actualHash = Convert.ToHexString(SHA256.HashData(buffer));
                if (!string.Equals(actualHash, hash, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException(
                        $"ファイルのハッシュ値が異なります。\n{romFilePath}\n{hash} => {actualHash}"
                    );
                }
            }
        }
    }
}
