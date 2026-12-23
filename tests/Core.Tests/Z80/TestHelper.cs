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

            public static int RunInstruction(Z80Cpu cpu, ushort endPc)
            {
                var ticks = 0;
                do
                {
                    cpu.Tick();
                    ticks++;
                    Assert.True(ticks <= 30, "命令が終わらない");
                }
                while (!(cpu.State.PC == endPc
                    && cpu.State.MachineCycle == MachineCycleKind.OpCodeFetch
                    && cpu.State.ElapsedTStates == 0));

                return ticks;
            }

            public static Z80Cpu CreateCpu(byte[] code, ushort address, byte data, Action<Z80Cpu> init)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, code);
                bus.LoadAt(address, data);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.PC = 0x0100;
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x55;
                cpu.State.L = 0x66;
                cpu.State.A = 0x77;
                cpu.State.F = 0xa5;
                cpu.State.WZ = 0xa5a5;
                init(cpu);
                return cpu;
            }
        }
    }
}
