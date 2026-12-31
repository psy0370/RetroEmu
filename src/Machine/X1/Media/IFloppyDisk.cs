namespace RetroEmu
{
    namespace Machine.X1.Media
    {
        internal interface IFloppyDisk
        {
            bool WriteProtected { get; }

            FloppySector? ReadSector(int physicalTrack, int physicalSide, byte c, byte? h, byte r);
        }
    }
}
