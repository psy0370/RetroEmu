using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_LdRegImm16_Tests
        {
            public static TheoryData<byte, Register16> LdRegImm16Cases
            {
                get
                {
                    var data = new TheoryData<byte, Register16>();

                    foreach (var register in Enum.GetValues<Register16>())
                    {
                        var opCode = (byte)(0x01 | (byte)register << 4);
                        data.Add(opCode, register);
                    }

                    return data;
                }
            }

            [Theory]
            [MemberData(nameof(LdRegImm16Cases))]
            public void LdRegImm16_CompletesInTenTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 dstReg
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode, 0x10, 0xfe); // LD dd, nn

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.SP = 0xdef0;
                cpu.Reset();

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.SP);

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
                    Assert.Equal(0x1234, cpu.State.BC);
                    Assert.Equal(0x5678, cpu.State.DE);
                    Assert.Equal(0x9abc, cpu.State.HL);
                    Assert.Equal(0xdef0, cpu.State.SP);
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
                    Assert.Equal(0x1234, cpu.State.BC);
                    Assert.Equal(0x5678, cpu.State.DE);
                    Assert.Equal(0x9abc, cpu.State.HL);
                    Assert.Equal(0xdef0, cpu.State.SP);
                }

                // 7～9 Tステート目：下位レジスタの代入が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0002, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                    Assert.Equal(t - 7, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 7), cpu.State.RemainingTStates);
                    Assert.Equal(dstReg == Register16.BC ? 0x1210 : 0x1234, cpu.State.BC);
                    Assert.Equal(dstReg == Register16.DE ? 0x5610 : 0x5678, cpu.State.DE);
                    Assert.Equal(dstReg == Register16.HL ? 0x9a10 : 0x9abc, cpu.State.HL);
                    Assert.Equal(dstReg == Register16.SP ? 0xde10 : 0xdef0, cpu.State.SP);
                }

                // 10 Tステート目：上位レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0003, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(dstReg == Register16.BC ? 0xfe10 : 0x1234, cpu.State.BC);
                Assert.Equal(dstReg == Register16.DE ? 0xfe10 : 0x5678, cpu.State.DE);
                Assert.Equal(dstReg == Register16.HL ? 0xfe10 : 0x9abc, cpu.State.HL);
                Assert.Equal(dstReg == Register16.SP ? 0xfe10 : 0xdef0, cpu.State.SP);
            }
        }
    }
}
