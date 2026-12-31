namespace RetroEmu
{
    namespace Machine.X1.Media
    {
        internal enum DensityType
        {
            Mfm,
            Fm,
        }

        internal record FloppySector
        {
            /// <summary>Cylinder</summary>
            public required byte C { get; init; }

            /// <summary>Head</summary>
            public required byte H { get; init; }

            /// <summary>Record</summary>
            public required byte R { get; init; }

            /// <summary>Number (0:128, 1:256, 2:512, 3:1024)</summary>
            public required byte N { get; init; }

            /// <summary>Deleted Data Mark</summary>
            public required bool IsDeletedData { get; init; }

            /// <summary>CRC Error</summary>
            public required bool HasCrcError { get; init; }

            /// <summary>倍密度(MFM)/単密度(FM)</summary>
            public required DensityType Density { get; init; }

            /// <summary>データ本体</summary>
            public ReadOnlyMemory<byte> Data { get; init; }
        }
    }
}
