using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_IncDecReg16_Tests
        {
            public static TheoryData<byte, (ushort Initial, ushort Expected)[]> IncDecReg16Cases =>
                new()
                {
                    { 0x03, [(0x0000, 0x0001), (0x00ff, 0x0100), (0xffff, 0x0000)] }, // INC ss
                    { 0x0b, [(0x0001, 0x0000), (0x0100, 0x00ff), (0x0000, 0xffff)] }, // DEC ss
                };

            [Theory]
            [MemberData(nameof(IncDecReg16Cases))]
            public void IncDecReg16_CompletesInSixTStates_AndAdvancesPcAndR(
                byte opBase,
                (ushort Initial, ushort Expected)[] values
            )
            {
                foreach (var register in Enum.GetValues<Register16>())
                {
                    foreach (var value in values)
                    {
                        var bcValues =
                            register == Register16.BC
                                ? value
                                : (Initial: (ushort)0x1111, Expected: (ushort)0x1111);
                        var deValues =
                            register == Register16.DE
                                ? value
                                : (Initial: (ushort)0x2222, Expected: (ushort)0x2222);
                        var hlValues =
                            register == Register16.HL
                                ? value
                                : (Initial: (ushort)0x3333, Expected: (ushort)0x3333);
                        var spValues =
                            register == Register16.SP
                                ? value
                                : (Initial: (ushort)0x4444, Expected: (ushort)0x4444);

                        var bus = new TestBus();
                        bus.LoadAt(0x0000, (byte)(opBase | (byte)register << 4));

                        var cpu = new Z80Cpu(bus, bus);
                        cpu.State.BC = bcValues.Initial;
                        cpu.State.DE = deValues.Initial;
                        cpu.State.HL = hlValues.Initial;
                        cpu.State.SP = spValues.Initial;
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
                        Assert.Equal(bcValues.Initial, cpu.State.BC);
                        Assert.Equal(deValues.Initial, cpu.State.DE);
                        Assert.Equal(hlValues.Initial, cpu.State.HL);
                        Assert.Equal(spValues.Initial, cpu.State.SP);
                        Assert.Equal(0xff, cpu.State.F);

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
                            Assert.Equal(bcValues.Initial, cpu.State.BC);
                            Assert.Equal(deValues.Initial, cpu.State.DE);
                            Assert.Equal(hlValues.Initial, cpu.State.HL);
                            Assert.Equal(spValues.Initial, cpu.State.SP);
                            Assert.Equal(0xff, cpu.State.F);
                        }

                        // 4～5 Tステート目：PCが進んでInternalへ遷移
                        for (var t = 4; t <= 5; t++)
                        {
                            cpu.Tick();

                            Assert.Equal(0x0001, cpu.State.PC);
                            Assert.Equal(0x01, cpu.State.R);
                            Assert.Equal(MachineCycleKind.Internal, cpu.State.MachineCycle);
                            Assert.Equal(t - 4, cpu.State.ElapsedTStates);
                            Assert.Equal(2, cpu.State.RequiredTStates);
                            Assert.Equal(2 - (t - 4), cpu.State.RemainingTStates);
                            Assert.Equal(bcValues.Initial, cpu.State.BC);
                            Assert.Equal(deValues.Initial, cpu.State.DE);
                            Assert.Equal(hlValues.Initial, cpu.State.HL);
                            Assert.Equal(spValues.Initial, cpu.State.SP);
                            Assert.Equal(0xff, cpu.State.F);
                        }

                        // 6 Tステート目：レジスタの増減が完了し、次のOpCodeFetchへ遷移
                        cpu.Tick();

                        Assert.Equal(0x0001, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                        Assert.Equal(0, cpu.State.ElapsedTStates);
                        Assert.Equal(4, cpu.State.RequiredTStates);
                        Assert.Equal(4, cpu.State.RemainingTStates);
                        Assert.Equal(bcValues.Expected, cpu.State.BC);
                        Assert.Equal(deValues.Expected, cpu.State.DE);
                        Assert.Equal(hlValues.Expected, cpu.State.HL);
                        Assert.Equal(spValues.Expected, cpu.State.SP);
                        Assert.Equal(0xff, cpu.State.F);
                    }
                }
            }
        }
    }
}
