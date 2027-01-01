using System.Buffers.Binary;

namespace RetroEmu
{
    namespace Machine.X1.Media
    {
        internal class FloppyDiskD88 : IFloppyDisk
        {
            private const int HeaderSize = 0x02b0;

            private const int TrackTableOffset = 0x20;

            private const int TrackTableCount = 164;

            private const int SectorHeaderSize = 0x10;

            private const int Sides = 2;

            private const byte MediaType2D = 0x00;

            private readonly byte[] _diskImage;

            private readonly int[] _trackOffsets = new int[TrackTableCount];

            public bool WriteProtected { get; }

            public FloppyDiskD88(string imagePath)
            {
                (_diskImage, WriteProtected) = LoadImageFile(imagePath);
                ParseTrackTable();
            }

            public FloppySector? ReadSector(int physicalTrack, int physicalSide, byte c, byte? h, byte r)
            {
                if (physicalTrack < 0 || physicalSide < 0 || physicalSide >= Sides)
                {
                    return null;
                }

                var trackIndex = (physicalTrack * 2) + physicalSide;
                if (trackIndex >= TrackTableCount)
                {
                    return null;
                }

                var offset = _trackOffsets[trackIndex];
                if (offset == 0 || offset + SectorHeaderSize > _diskImage.Length)
                {
                    return null;
                }

                int sectorCountInTrack =
                    BinaryPrimitives.ReadUInt16LittleEndian(_diskImage.AsSpan(offset + 0x04, 2));

                for (var i = 0; i < sectorCountInTrack; i++)
                {
                    if (offset + SectorHeaderSize > _diskImage.Length)
                    {
                        break;
                    }

                    var secC = _diskImage[offset + 0x00];
                    var secH = _diskImage[offset + 0x01];
                    var secR = _diskImage[offset + 0x02];
                    var secN = _diskImage[offset + 0x03];
                    var densityFlag = _diskImage[offset + 0x06];
                    var deletedFlag = _diskImage[offset + 0x07];
                    var status = _diskImage[offset + 0x08];
                    var dataSize = BinaryPrimitives.ReadUInt16LittleEndian(_diskImage.AsSpan(offset + 0x0e, 2));

                    var dataOffset = offset + SectorHeaderSize;
                    if (dataOffset + dataSize > _diskImage.Length)
                    {
                        break;
                    }

                    var matched = secC == c && secR == r && (!h.HasValue || secH == h.Value);

                    if (matched)
                    {
                        var density = GetDensityType(densityFlag);
                        var isDeleted = (deletedFlag & 0x10) != 0;
                        var hasCrcError = status == 0xb0;

                        return new FloppySector()
                        {
                            C = secC,
                            H = secH,
                            R = secR,
                            N = secN,
                            IsDeletedData = isDeleted,
                            HasCrcError = hasCrcError,
                            Density = density,
                            Data = _diskImage.AsMemory(dataOffset, dataSize),
                        };
                    }

                    offset = dataOffset + dataSize;
                }

                return null;
            }

            public IReadOnlyList<SectorId> GetSectorIds(int physicalTrack, int physicalSide)
            {
                if (physicalTrack < 0 ||
                    physicalSide < 0 || physicalSide >= Sides)
                {
                    return [];
                }
                var trackIndex = (physicalTrack * 2) + physicalSide;
                if (trackIndex >= TrackTableCount)
                {
                    return [];
                }
                var offset = _trackOffsets[trackIndex];
                if (offset == 0 || offset + SectorHeaderSize > _diskImage.Length)
                {
                    return [];
                }

                int sectorCountInTrack =
                    BinaryPrimitives.ReadUInt16LittleEndian(_diskImage.AsSpan(offset + 0x04, 2));

                var sectorIds = new List<SectorId>();
                for (var i = 0; i < sectorCountInTrack; i++)
                {
                    if (offset + SectorHeaderSize > _diskImage.Length)
                    {
                        break;
                    }

                    var dataSize = BinaryPrimitives.ReadUInt16LittleEndian(_diskImage.AsSpan(offset + 0x0e, 2));
                    var dataOffset = offset + SectorHeaderSize;
                    if (dataOffset + dataSize > _diskImage.Length)
                    {
                        break;
                    }

                    sectorIds.Add(new SectorId(
                        _diskImage[offset + 0x00],
                        _diskImage[offset + 0x01],
                        _diskImage[offset + 0x02],
                        _diskImage[offset + 0x03],
                        GetDensityType(_diskImage[offset + 0x06]),
                        HasCrcError: _diskImage[offset + 0x08] == 0xa0
                    ));

                    offset = dataOffset + dataSize;
                }

                return sectorIds;
            }

            private static (byte[] DiskImage, bool WriteProtected) LoadImageFile(string imagePath)
            {
                var fileInfo = new FileInfo(imagePath);

                if (!fileInfo.Exists)
                {
                    throw new InvalidDataException($"ファイルが見つかりません。\n{imagePath}");
                }
                var data = File.ReadAllBytes(imagePath);
                if (data.Length < HeaderSize)
                {
                    throw new InvalidDataException($"D88ヘッダが不足しています。\n{imagePath}");
                }
                var mediaType = data[0x1b];
                if (mediaType != MediaType2D)
                {
                    throw new NotSupportedException(
                        $"2D以外のD88ディスク種別には対応していません (種別: 0x{mediaType:X2})。\n{imagePath}");
                }

                var headerProtected = data[0x1a] != 0x00;
                return (data, fileInfo.IsReadOnly || headerProtected);
            }

            private static DensityType GetDensityType(byte value) => value == 0x40 ? DensityType.Fm : DensityType.Mfm;

            private void ParseTrackTable()
            {
                for (var i = 0; i < TrackTableCount; i++)
                {
                    var offset = TrackTableOffset + (i * 4);
                    var value = BinaryPrimitives.ReadInt32LittleEndian(_diskImage.AsSpan(offset, 4));
                    _trackOffsets[i] = value >= HeaderSize && value < _diskImage.Length ? value : 0;
                }
            }
        }
    }
}
