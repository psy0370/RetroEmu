namespace RetroEmu
{
    namespace Machine.X1.Media
    {
        internal readonly record struct SectorId(byte C, byte H, byte R, byte N, DensityType Density, bool HasCrcError);

        internal interface IFloppyDisk
        {
            bool WriteProtected { get; }

            FloppySector? ReadSector(int physicalTrack, int physicalSide, byte c, byte? h, byte r);

            IReadOnlyList<SectorId> GetSectorIds(int physicalTrack, int physicalSide);
        }
    }
}
