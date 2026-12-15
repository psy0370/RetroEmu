using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_LdRegIndirectHl_Tests
        {
            public static TheoryData<byte, Register8> LdRegIndirectHlCases
            {
                get
                {
                    var data = new TheoryData<byte, Register8>();

                    foreach (var register in Enum.GetValues<Register8>())
                    {
                        var opCode = (byte)(0x46 | (byte)register << 3);
                        data.Add(opCode, register);
                    }

                    return data;
                }
            }

            [Theory]
            [MemberData(nameof(LdRegIndirectHlCases))]
            public void LdRegIndirectHl_CompletesInSevenTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 dstReg
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode); // LD r, (HL)
                bus.LoadAt(0x1234, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = 0x77;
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
                Assert.Equal(0x77, cpu.State.A);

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
                    Assert.Equal(0x77, cpu.State.A);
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
                    Assert.Equal(0x77, cpu.State.A);
                }

                // 7 Tステート目：レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(dstReg == Register8.B ? 0xff : 0x11, cpu.State.B);
                Assert.Equal(dstReg == Register8.C ? 0xff : 0x22, cpu.State.C);
                Assert.Equal(dstReg == Register8.D ? 0xff : 0x33, cpu.State.D);
                Assert.Equal(dstReg == Register8.E ? 0xff : 0x44, cpu.State.E);
                Assert.Equal(dstReg == Register8.H ? 0xff : 0x12, cpu.State.H);
                Assert.Equal(dstReg == Register8.L ? 0xff : 0x34, cpu.State.L);
                Assert.Equal(dstReg == Register8.A ? 0xff : 0x77, cpu.State.A);
            }
        }
    }
}
