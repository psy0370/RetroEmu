namespace RetroEmu
{
    namespace Machine.X1
    {
        internal static class X1Timing
        {
            public const double CpuClock = 4.0 * 1000000;

            public const double DotClock = 315.0 / 88.0 * 4.0 * 1000000;

            public const int DefaultHorizontalTotal = 56;

            public const int DefaultDotsPerChar = 16;

            public const int DefaultLinesPerFrame = 258;
        }
    }
}
