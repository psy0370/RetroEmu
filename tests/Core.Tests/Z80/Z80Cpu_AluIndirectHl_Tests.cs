using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_AluIndirectHl_Tests
        {
            public static TheoryData<byte, byte, byte, byte, bool> AluIndirectHlCases =>
                new()
                {
                    { 0x86, 0x77, 0x88, 0xff, false }, // ADD A, (HL)
                    { 0x8e, 0x77, 0x88, 0x00, true }, // ADC A, (HL)
                    { 0x96, 0x77, 0x88, 0xef, false }, // SUB (HL)
                    { 0x9e, 0x77, 0x88, 0xee, false }, // SBC A, (HL)
                    { 0xa6, 0x5a, 0x88, 0x08, false }, // AND (HL)
                    { 0xb6, 0x5a, 0x88, 0xda, false }, // OR (HL)
                    { 0xae, 0x5a, 0x88, 0xd2, false }, // XOR (HL)
                    { 0xbe, 0x77, 0x88, 0x77, false }, // CP (HL)
                };

            [Theory]
            [MemberData(nameof(AluIndirectHlCases))]
            public void AluIndirectHl_CompletesInSevenTStates_AndAdvancesPcAndR(
                byte opCode,
                byte a,
                byte value,
                byte expected,
                bool zero
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);
                bus.LoadAt(0x1234, value);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = a;
                cpu.State.F = 0xff;
                cpu.Reset();

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x12, cpu.State.H);
                Assert.Equal(0x34, cpu.State.L);
                Assert.Equal(a, cpu.State.A);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0000, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - t, cpu.State.RemainingTStates);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x12, cpu.State.H);
                    Assert.Equal(0x34, cpu.State.L);
                    Assert.Equal(a, cpu.State.A);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                    Assert.Equal(t - 4, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 4), cpu.State.RemainingTStates);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x12, cpu.State.H);
                    Assert.Equal(0x34, cpu.State.L);
                    Assert.Equal(a, cpu.State.A);
                }

                // 7 Tステート目：(HL)の値からALU演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x12, cpu.State.H);
                Assert.Equal(0x34, cpu.State.L);
                Assert.Equal(expected, cpu.State.A);
                Assert.Equal(zero, cpu.State.Zero);
            }
        }
    }
}
