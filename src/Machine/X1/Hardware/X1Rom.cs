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

            private readonly byte[] _ipl = new byte[4096];

            private readonly byte[] _cgrom = new byte[2048];

            internal X1Rom(string romPath)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(romPath);

                var iplPath = Path.Combine(romPath, IplRomName);
                var fontPath = Path.Combine(romPath, FontRomName);

                LoadRomFile(_ipl, iplPath, IplRomHash);
                LoadRomFile(_cgrom, fontPath, FontRomHash);
            }

            public byte ReadIpl(ushort address) => _ipl[address];

            public byte ReadCgRom(ushort offset) => _cgrom[offset];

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
