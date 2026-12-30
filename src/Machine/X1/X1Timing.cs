namespace RetroEmu
{
    namespace Machine.X1
    {
        internal static class X1Timing
        {
            public const double CpuClock = 4.0 * 1000000;

            public const double Fps = 60.0;

            public const double CpuTicksPerFrame = CpuClock / Fps;
        }
    }
}
