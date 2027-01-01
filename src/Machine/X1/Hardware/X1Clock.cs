namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        internal sealed class X1Clock
        {
            private long _frameStartTick;

            public long TotalTicks { get; private set; }

            public double TicksPerFrame { get; private set; }

            public int LinesPerFrame { get; private set; }

            public long FrameElapsedTicks => TotalTicks - _frameStartTick;

            public double CurrentLine => FrameElapsedTicks * LinesPerFrame / TicksPerFrame;

            public void BeginFrame(int horizontalTotal, int dotsPerChar, int linesPerFrame)
            {
                var ticks = (double)horizontalTotal * dotsPerChar * linesPerFrame * X1Timing.CpuClock / X1Timing.DotClock;
                if (ticks is >= X1Timing.CpuClock / 80 and <= X1Timing.CpuClock / 40)
                {
                    TicksPerFrame = ticks;
                    LinesPerFrame = linesPerFrame;
                }
                _frameStartTick = TotalTicks;
            }

            public void Advance(long ticks) => TotalTicks += ticks;
        }
    }
}
