using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Arithmetic16_Index_Tests
        {
            [Theory]
            [InlineData(0x09, Register16.IX, Register16.BC, 0x0fff, 0x0001, 0x00, 0x0f00, 0x1000, 0x10)] // ADD IX, BC
            [InlineData(0x09, Register16.IX, Register16.BC, 0x0fff, 0x0001, 0xff, 0x0f00, 0x1000, 0xd4)]
            [InlineData(0x09, Register16.IX, Register16.BC, 0x0001, 0xffff, 0x00, 0x0000, 0x0000, 0x11)]
            [InlineData(0x09, Register16.IX, Register16.BC, 0x0001, 0xffff, 0xff, 0x0000, 0x0000, 0xd5)]
            [InlineData(0x09, Register16.IX, Register16.BC, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x09, Register16.IX, Register16.BC, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x09, Register16.IX, Register16.BC, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x09, Register16.IX, Register16.BC, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            [InlineData(0x19, Register16.IX, Register16.DE, 0x0fff, 0x0001, 0x00, 0x0f00, 0x1000, 0x10)] // ADD IX, DE
            [InlineData(0x19, Register16.IX, Register16.DE, 0x0fff, 0x0001, 0xff, 0x0f00, 0x1000, 0xd4)]
            [InlineData(0x19, Register16.IX, Register16.DE, 0x0001, 0xffff, 0x00, 0x0000, 0x0000, 0x11)]
            [InlineData(0x19, Register16.IX, Register16.DE, 0x0001, 0xffff, 0xff, 0x0000, 0x0000, 0xd5)]
            [InlineData(0x19, Register16.IX, Register16.DE, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x19, Register16.IX, Register16.DE, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x19, Register16.IX, Register16.DE, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x19, Register16.IX, Register16.DE, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            [InlineData(0x29, Register16.IX, Register16.IX, 0x0fff, 0x0fff, 0x00, 0x0ffe, 0x1ffe, 0x18)] // ADD IX, IX
            [InlineData(0x29, Register16.IX, Register16.IX, 0x0fff, 0x0fff, 0xff, 0x0ffe, 0x1ffe, 0xdc)]
            [InlineData(0x29, Register16.IX, Register16.IX, 0x0001, 0x0001, 0x00, 0x0002, 0x0002, 0x00)]
            [InlineData(0x29, Register16.IX, Register16.IX, 0x0001, 0x0001, 0xff, 0x0002, 0x0002, 0xc4)]
            [InlineData(0x29, Register16.IX, Register16.IX, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x29, Register16.IX, Register16.IX, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x29, Register16.IX, Register16.IX, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x29, Register16.IX, Register16.IX, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            [InlineData(0x39, Register16.IX, Register16.SP, 0x0fff, 0x0001, 0x00, 0x0f00, 0x1000, 0x10)] // ADD IX, SP
            [InlineData(0x39, Register16.IX, Register16.SP, 0x0fff, 0x0001, 0xff, 0x0f00, 0x1000, 0xd4)]
            [InlineData(0x39, Register16.IX, Register16.SP, 0x0001, 0xffff, 0x00, 0x0000, 0x0000, 0x11)]
            [InlineData(0x39, Register16.IX, Register16.SP, 0x0001, 0xffff, 0xff, 0x0000, 0x0000, 0xd5)]
            [InlineData(0x39, Register16.IX, Register16.SP, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x39, Register16.IX, Register16.SP, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x39, Register16.IX, Register16.SP, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x39, Register16.IX, Register16.SP, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            [InlineData(0x09, Register16.IY, Register16.BC, 0x0fff, 0x0001, 0x00, 0x0f00, 0x1000, 0x10)] // ADD IY, BC
            [InlineData(0x09, Register16.IY, Register16.BC, 0x0fff, 0x0001, 0xff, 0x0f00, 0x1000, 0xd4)]
            [InlineData(0x09, Register16.IY, Register16.BC, 0x0001, 0xffff, 0x00, 0x0000, 0x0000, 0x11)]
            [InlineData(0x09, Register16.IY, Register16.BC, 0x0001, 0xffff, 0xff, 0x0000, 0x0000, 0xd5)]
            [InlineData(0x09, Register16.IY, Register16.BC, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x09, Register16.IY, Register16.BC, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x09, Register16.IY, Register16.BC, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x09, Register16.IY, Register16.BC, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            [InlineData(0x19, Register16.IY, Register16.DE, 0x0fff, 0x0001, 0x00, 0x0f00, 0x1000, 0x10)] // ADD IY, DE
            [InlineData(0x19, Register16.IY, Register16.DE, 0x0fff, 0x0001, 0xff, 0x0f00, 0x1000, 0xd4)]
            [InlineData(0x19, Register16.IY, Register16.DE, 0x0001, 0xffff, 0x00, 0x0000, 0x0000, 0x11)]
            [InlineData(0x19, Register16.IY, Register16.DE, 0x0001, 0xffff, 0xff, 0x0000, 0x0000, 0xd5)]
            [InlineData(0x19, Register16.IY, Register16.DE, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x19, Register16.IY, Register16.DE, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x19, Register16.IY, Register16.DE, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x19, Register16.IY, Register16.DE, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            [InlineData(0x29, Register16.IY, Register16.IY, 0x0fff, 0x0fff, 0x00, 0x0ffe, 0x1ffe, 0x18)] // ADD IY, IY
            [InlineData(0x29, Register16.IY, Register16.IY, 0x0fff, 0x0fff, 0xff, 0x0ffe, 0x1ffe, 0xdc)]
            [InlineData(0x29, Register16.IY, Register16.IY, 0x0001, 0x0001, 0x00, 0x0002, 0x0002, 0x00)]
            [InlineData(0x29, Register16.IY, Register16.IY, 0x0001, 0x0001, 0xff, 0x0002, 0x0002, 0xc4)]
            [InlineData(0x29, Register16.IY, Register16.IY, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x29, Register16.IY, Register16.IY, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x29, Register16.IY, Register16.IY, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x29, Register16.IY, Register16.IY, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            [InlineData(0x39, Register16.IY, Register16.SP, 0x0fff, 0x0001, 0x00, 0x0f00, 0x1000, 0x10)] // ADD IY, SP
            [InlineData(0x39, Register16.IY, Register16.SP, 0x0fff, 0x0001, 0xff, 0x0f00, 0x1000, 0xd4)]
            [InlineData(0x39, Register16.IY, Register16.SP, 0x0001, 0xffff, 0x00, 0x0000, 0x0000, 0x11)]
            [InlineData(0x39, Register16.IY, Register16.SP, 0x0001, 0xffff, 0xff, 0x0000, 0x0000, 0xd5)]
            [InlineData(0x39, Register16.IY, Register16.SP, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x39, Register16.IY, Register16.SP, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x39, Register16.IY, Register16.SP, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x39, Register16.IY, Register16.SP, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            public void AddIndexReg16_CompletesInFifteenTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 dstReg,
                Register16 srcReg,
                ushort indexValue,
                ushort sourceValue,
                byte flags,
                ushort intermediateValue,
                ushort expectedValue,
                byte expectedFlags
            )
            {
                var prefix = (byte)(dstReg == Register16.IX ? 0xdd : 0xfd);

                var bus = new TestBus();
                bus.LoadAt(0x0000, prefix, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.IX = (ushort)(dstReg == Register16.IX ? indexValue : 0x5678);
                cpu.State.IY = (ushort)(dstReg == Register16.IY ? indexValue : 0x9abc);
                cpu.State.SetRegister(srcReg, sourceValue);
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(dstReg == Register16.IX ? indexValue : 0x5678, cpu.State.IX);
                Assert.Equal(dstReg == Register16.IY ? indexValue : 0x9abc, cpu.State.IY);
                Assert.Equal(sourceValue, cpu.State.GetRegister(srcReg));
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(dstReg == Register16.IX ? indexValue : 0x5678, cpu.State.IX);
                    Assert.Equal(dstReg == Register16.IY ? indexValue : 0x9abc, cpu.State.IY);
                    Assert.Equal(sourceValue, cpu.State.GetRegister(srcReg));
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 8～11 Tステート目：完了し、PCが進んでInternalへ遷移
                for (var t = 8; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 8, 4, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(dstReg == Register16.IX ? indexValue : 0x5678, cpu.State.IX);
                    Assert.Equal(dstReg == Register16.IY ? indexValue : 0x9abc, cpu.State.IY);
                    Assert.Equal(sourceValue, cpu.State.GetRegister(srcReg));
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 12～14 Tステート目：下位レジスタの代入が完了し、次のInternalへ遷移
                for (var t = 12; t <= 14; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 12, 3, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(dstReg == Register16.IX ? intermediateValue : 0x5678, cpu.State.IX);
                    Assert.Equal(dstReg == Register16.IY ? intermediateValue : 0x9abc, cpu.State.IY);
                    if (srcReg != dstReg)
                    {
                        Assert.Equal(sourceValue, cpu.State.GetRegister(srcReg));
                    }
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal((ushort)(indexValue + 1), cpu.State.WZ);
                }

                // 15 Tステート目：上位レジスタの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(dstReg == Register16.IX ? expectedValue : 0x5678, cpu.State.IX);
                Assert.Equal(dstReg == Register16.IY ? expectedValue : 0x9abc, cpu.State.IY);
                if (srcReg != dstReg)
                {
                    Assert.Equal(sourceValue, cpu.State.GetRegister(srcReg));
                }
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal((ushort)(indexValue + 1), cpu.State.WZ);
            }

            [Theory]
            [InlineData(new byte[] { 0xdd, 0x23 }, Register16.IX, 0x0000, 0x0001)] // INC IX
            [InlineData(new byte[] { 0xdd, 0x23 }, Register16.IX, 0x00ff, 0x0100)]
            [InlineData(new byte[] { 0xdd, 0x23 }, Register16.IX, 0xffff, 0x0000)]
            [InlineData(new byte[] { 0xdd, 0x2b }, Register16.IX, 0x0001, 0x0000)] // DEC IX
            [InlineData(new byte[] { 0xdd, 0x2b }, Register16.IX, 0x0100, 0x00ff)]
            [InlineData(new byte[] { 0xdd, 0x2b }, Register16.IX, 0x0000, 0xffff)]
            [InlineData(new byte[] { 0xfd, 0x23 }, Register16.IY, 0x0000, 0x0001)] // INC IY
            [InlineData(new byte[] { 0xfd, 0x23 }, Register16.IY, 0x00ff, 0x0100)]
            [InlineData(new byte[] { 0xfd, 0x23 }, Register16.IY, 0xffff, 0x0000)]
            [InlineData(new byte[] { 0xfd, 0x2b }, Register16.IY, 0x0001, 0x0000)] // DEC IY
            [InlineData(new byte[] { 0xfd, 0x2b }, Register16.IY, 0x0100, 0x00ff)]
            [InlineData(new byte[] { 0xfd, 0x2b }, Register16.IY, 0x0000, 0xffff)]
            public void IncDecIndex_CompletesInSixTStates_AndAdvancesPcAndR(
                byte[] opCode,
                Register16 register,
                ushort value,
                ushort expected
            )
            {
                var ixValue = register == Register16.IX ? value : (ushort)0x5678;
                var iyValue = register == Register16.IY ? value : (ushort)0x9abc;

                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.IX = ixValue;
                cpu.State.IY = iyValue;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(ixValue, cpu.State.IX);
                Assert.Equal(iyValue, cpu.State.IY);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(ixValue, cpu.State.IX);
                    Assert.Equal(iyValue, cpu.State.IY);
                }

                // 8〜9 Tステート目：PCが進んで必要Tステート数が延長される
                for (var t = 8; t <= 9; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 6, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(ixValue, cpu.State.IX);
                    Assert.Equal(iyValue, cpu.State.IY);
                }

                // 10 Tステート目：レジスタの増減が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(register == Register16.IX ? expected : ixValue, cpu.State.IX);
                Assert.Equal(register == Register16.IY ? expected : iyValue, cpu.State.IY);
            }
        }
    }
}
