namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        internal sealed class X1Clock
        {
            public long TotalTicks { get; private set; }

            public void Advance(long ticks) => TotalTicks += ticks;
        }
    }
}
