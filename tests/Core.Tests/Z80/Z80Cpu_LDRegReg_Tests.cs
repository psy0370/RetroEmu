using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_LDRegReg_Tests
        {
            public static TheoryData<byte, Register8, Register8> LdRegRegCases
            {
                get
                {
                    var data = new TheoryData<byte, Register8, Register8>();

                    foreach (var register in Enum.GetValues<Register8>())
                    {
                        foreach (var secondRegister in Enum.GetValues<Register8>())
                        {
                            var opCode = (byte)(0x40 | (byte)register << 3 | (byte)secondRegister);
                            data.Add(opCode, register, secondRegister);
                        }
                    }

                    return data;
                }
            }

            [Theory]
            [MemberData(nameof(LdRegRegCases))]
            public void LDRegReg_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 dstReg,
                Register8 srcReg
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode); // LD r, r'

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x55;
                cpu.State.L = 0x66;
                cpu.State.A = 0x77;
                var srcVal = cpu.State.GetRegister(srcReg);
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
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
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
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                }

                // 4 Tステート目：レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(dstReg == Register8.B ? srcVal : 0x11, cpu.State.B);
                Assert.Equal(dstReg == Register8.C ? srcVal : 0x22, cpu.State.C);
                Assert.Equal(dstReg == Register8.D ? srcVal : 0x33, cpu.State.D);
                Assert.Equal(dstReg == Register8.E ? srcVal : 0x44, cpu.State.E);
                Assert.Equal(dstReg == Register8.H ? srcVal : 0x55, cpu.State.H);
                Assert.Equal(dstReg == Register8.L ? srcVal : 0x66, cpu.State.L);
                Assert.Equal(dstReg == Register8.A ? srcVal : 0x77, cpu.State.A);
            }
        }
    }
}
