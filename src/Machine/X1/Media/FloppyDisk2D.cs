namespace RetroEmu
{
    namespace Machine.X1.Media
    {
        internal class FloppyDisk2D : IFloppyDisk
        {
            private const int BytesPerSector = 256;

            private const int SectorsPerTrack = 16;

            private const int Sides = 2;

            private const int BytesPerCylinder = Sides * SectorsPerTrack * BytesPerSector;

            private const int MaxTrackCount = 42;

            private const byte SectorLengthNumber = 1; // IDフィールドのN（256バイト = 0x01）

            private readonly byte[] _diskImage;

            private int _trackCount;

            public bool WriteProtected { get; }

            public FloppyDisk2D(string imagePath)
            {
                (_diskImage, WriteProtected) = LoadImageFile(imagePath);
            }

            public FloppySector? ReadSector(int physicalTrack, int physicalSide, byte c, byte? h, byte r)
            {
                if (physicalTrack < 0 || physicalTrack >= _trackCount ||
                    physicalSide < 0 || physicalSide >= Sides ||
                    r < 1 || r > SectorsPerTrack ||
                    c != physicalTrack ||
                    (h.HasValue && h.Value != physicalSide))
                {
                    return null;
                }

                var offset = ((((physicalTrack * Sides) + physicalSide) * SectorsPerTrack) + (r - 1)) * BytesPerSector;

                return new FloppySector()
                {
                    C = (byte)physicalTrack,
                    H = (byte)physicalSide,
                    R = r,
                    N = 1,
                    IsDeletedData = false,
                    HasCrcError = false,
                    Density = DensityType.Mfm,
                    Data = _diskImage.AsMemory(offset, BytesPerSector),
                };
            }

            public IReadOnlyList<SectorId> GetSectorIds(int physicalTrack, int physicalSide)
            {
                if (physicalTrack < 0 || physicalTrack >= _trackCount || physicalSide < 0 || physicalSide >= Sides)
                {
                    return [];
                }

                var sectorIds = new List<SectorId>();
                for (var i = 0; i < SectorsPerTrack; i++)
                {
                    sectorIds.Add(new SectorId(
                        (byte)physicalTrack,
                        (byte)physicalSide,
                        (byte)(i + 1),
                        SectorLengthNumber,
                        DensityType.Mfm,
                        HasCrcError: false
                    ));
                }

                return sectorIds;
            }

            private (byte[] DiskImage, bool WriteProtected) LoadImageFile(string imagePath)
            {
                var fileInfo = new FileInfo(imagePath);

                if (!fileInfo.Exists)
                {
                    throw new InvalidDataException($"ファイルが見つかりません。\n{imagePath}");
                }
                if (fileInfo.Length % BytesPerCylinder != 0 || fileInfo.Length / BytesPerCylinder > MaxTrackCount)
                {
                    throw new InvalidDataException($"ファイルサイズが異常です。\n{imagePath}");
                }

                _trackCount = (int)(fileInfo.Length / BytesPerCylinder);
                return (File.ReadAllBytes(imagePath), fileInfo.IsReadOnly);
            }
        }
    }
}
