using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class TestHelper
        {
            private static void AssertEqualIfNotNull<T>(T? expected, T? actual)
            {
                if (expected is not null)
                {
                    Assert.Equal(expected, actual);
                }
            }

            public static void AssertCycle(
                Z80Cpu cpu,
                MachineCycleKind machineCycle,
                int elapsed,
                int required,
                ushort? pc = null,
                byte? r = null
            )
            {
                cpu.Tick();

                Assert.Equal(machineCycle, cpu.State.MachineCycle);
                Assert.Equal(elapsed, cpu.State.ElapsedTStates);
                Assert.Equal(required, cpu.State.RequiredTStates);
                AssertEqualIfNotNull(pc, cpu.State.PC);
                AssertEqualIfNotNull(r, cpu.State.R);
            }

            public static void AdvanceTicks(Z80Cpu cpu, int tickCount)
            {
                for (var i = 0; i < tickCount; i++)
                {
                    cpu.Tick();
                }
            }

            public static byte CalcR(byte r, int d)
            {
                return (byte)((r & 0x80) | (((r & 0x7f) + d) & 0x7f));
            }
        }
    }
}
