using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Arithmetic16_Tests
        {
            [Theory]
            [InlineData(0x09, Register16.BC, 0x0fff, 0x0001, 0x00, 0x0f00, 0x1000, 0x10)] // ADD HL, BC
            [InlineData(0x09, Register16.BC, 0x0fff, 0x0001, 0xff, 0x0f00, 0x1000, 0xd4)]
            [InlineData(0x09, Register16.BC, 0x0001, 0xffff, 0x00, 0x0000, 0x0000, 0x11)]
            [InlineData(0x09, Register16.BC, 0x0001, 0xffff, 0xff, 0x0000, 0x0000, 0xd5)]
            [InlineData(0x09, Register16.BC, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x09, Register16.BC, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x09, Register16.BC, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x09, Register16.BC, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            [InlineData(0x19, Register16.DE, 0x0fff, 0x0001, 0x00, 0x0f00, 0x1000, 0x10)] // ADD HL, DE
            [InlineData(0x19, Register16.DE, 0x0fff, 0x0001, 0xff, 0x0f00, 0x1000, 0xd4)]
            [InlineData(0x19, Register16.DE, 0x0001, 0xffff, 0x00, 0x0000, 0x0000, 0x11)]
            [InlineData(0x19, Register16.DE, 0x0001, 0xffff, 0xff, 0x0000, 0x0000, 0xd5)]
            [InlineData(0x19, Register16.DE, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x19, Register16.DE, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x19, Register16.DE, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x19, Register16.DE, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            [InlineData(0x29, Register16.HL, 0x0fff, 0x0fff, 0x00, 0x0ffe, 0x1ffe, 0x18)] // ADD HL, HL
            [InlineData(0x29, Register16.HL, 0x0fff, 0x0fff, 0xff, 0x0ffe, 0x1ffe, 0xdc)]
            [InlineData(0x29, Register16.HL, 0x0001, 0x0001, 0x00, 0x0002, 0x0002, 0x00)]
            [InlineData(0x29, Register16.HL, 0x0001, 0x0001, 0xff, 0x0002, 0x0002, 0xc4)]
            [InlineData(0x29, Register16.HL, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x29, Register16.HL, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x29, Register16.HL, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x29, Register16.HL, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            [InlineData(0x39, Register16.SP, 0x0fff, 0x0001, 0x00, 0x0f00, 0x1000, 0x10)] // ADD HL, SP
            [InlineData(0x39, Register16.SP, 0x0fff, 0x0001, 0xff, 0x0f00, 0x1000, 0xd4)]
            [InlineData(0x39, Register16.SP, 0x0001, 0xffff, 0x00, 0x0000, 0x0000, 0x11)]
            [InlineData(0x39, Register16.SP, 0x0001, 0xffff, 0xff, 0x0000, 0x0000, 0xd5)]
            [InlineData(0x39, Register16.SP, 0x0800, 0x0800, 0x00, 0x0800, 0x1000, 0x10)]
            [InlineData(0x39, Register16.SP, 0x0800, 0x0800, 0xff, 0x0800, 0x1000, 0xd4)]
            [InlineData(0x39, Register16.SP, 0x1400, 0x1400, 0x00, 0x1400, 0x2800, 0x28)]
            [InlineData(0x39, Register16.SP, 0x1400, 0x1400, 0xff, 0x1400, 0x2800, 0xec)]
            public void AddHlReg16_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 register,
                ushort hl,
                ushort sourceValue,
                byte flags,
                ushort intermediateValue,
                ushort expectedHl,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = hl;
                cpu.State.SetRegister(register, sourceValue);
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(sourceValue, cpu.State.GetRegister(register));
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(sourceValue, cpu.State.GetRegister(register));
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～7 Tステート目：完了し、PCが進んでInternalへ遷移
                for (var t = 4; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 4, 4, pc: 0x0001, r: 0x01);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(sourceValue, cpu.State.GetRegister(register));
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 8～10 Tステート目：下位レジスタの代入が完了し、次のInternalへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 8, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(intermediateValue, cpu.State.HL);
                    if (register != Register16.HL)
                    {
                        Assert.Equal(sourceValue, cpu.State.GetRegister(register));
                    }
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal((ushort)(hl + 1), cpu.State.WZ);
                }

                // 11 Tステート目：上位レジスタの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(expectedHl, cpu.State.HL);
                if (register != Register16.HL)
                {
                    Assert.Equal(sourceValue, cpu.State.GetRegister(register));
                }
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal((ushort)(hl + 1), cpu.State.WZ);
            }

            [Theory]
            [InlineData(0x03, Register16.BC, 0x0000, 0x0001)] // INC BC
            [InlineData(0x03, Register16.BC, 0x00ff, 0x0100)]
            [InlineData(0x03, Register16.BC, 0xffff, 0x0000)]
            [InlineData(0x0b, Register16.BC, 0x0001, 0x0000)] // DEC BC
            [InlineData(0x0b, Register16.BC, 0x0100, 0x00ff)]
            [InlineData(0x0b, Register16.BC, 0x0000, 0xffff)]
            [InlineData(0x13, Register16.DE, 0x0000, 0x0001)] // INC DE
            [InlineData(0x13, Register16.DE, 0x00ff, 0x0100)]
            [InlineData(0x13, Register16.DE, 0xffff, 0x0000)]
            [InlineData(0x1b, Register16.DE, 0x0001, 0x0000)] // DEC DE
            [InlineData(0x1b, Register16.DE, 0x0100, 0x00ff)]
            [InlineData(0x1b, Register16.DE, 0x0000, 0xffff)]
            [InlineData(0x23, Register16.HL, 0x0000, 0x0001)] // INC HL
            [InlineData(0x23, Register16.HL, 0x00ff, 0x0100)]
            [InlineData(0x23, Register16.HL, 0xffff, 0x0000)]
            [InlineData(0x2b, Register16.HL, 0x0001, 0x0000)] // DEC HL
            [InlineData(0x2b, Register16.HL, 0x0100, 0x00ff)]
            [InlineData(0x2b, Register16.HL, 0x0000, 0xffff)]
            [InlineData(0x33, Register16.SP, 0x0000, 0x0001)] // INC SP
            [InlineData(0x33, Register16.SP, 0x00ff, 0x0100)]
            [InlineData(0x33, Register16.SP, 0xffff, 0x0000)]
            [InlineData(0x3b, Register16.SP, 0x0001, 0x0000)] // DEC SP
            [InlineData(0x3b, Register16.SP, 0x0100, 0x00ff)]
            [InlineData(0x3b, Register16.SP, 0x0000, 0xffff)]
            public void IncDecReg16_CompletesInSixTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 register,
                ushort value,
                ushort expected
            )
            {
                var bcValue = register == Register16.BC ? value : (ushort)0x1234;
                var deValue = register == Register16.DE ? value : (ushort)0x5678;
                var hlValue = register == Register16.HL ? value : (ushort)0x9abc;
                var spValue = register == Register16.SP ? value : (ushort)0xdef0;

                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bcValue;
                cpu.State.DE = deValue;
                cpu.State.HL = hlValue;
                cpu.State.SP = spValue;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(bcValue, cpu.State.BC);
                Assert.Equal(deValue, cpu.State.DE);
                Assert.Equal(hlValue, cpu.State.HL);
                Assert.Equal(spValue, cpu.State.SP);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(bcValue, cpu.State.BC);
                    Assert.Equal(deValue, cpu.State.DE);
                    Assert.Equal(hlValue, cpu.State.HL);
                    Assert.Equal(spValue, cpu.State.SP);
                }

                // 4〜5 Tステート目：PCが進んで必要Tステート数が延長される
                for (var t = 4; t <= 5; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 6, pc: 0x0001, r: 0x01);
                    Assert.Equal(bcValue, cpu.State.BC);
                    Assert.Equal(deValue, cpu.State.DE);
                    Assert.Equal(hlValue, cpu.State.HL);
                    Assert.Equal(spValue, cpu.State.SP);
                }

                // 6 Tステート目：レジスタの増減が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(register == Register16.BC ? expected : bcValue, cpu.State.BC);
                Assert.Equal(register == Register16.DE ? expected : deValue, cpu.State.DE);
                Assert.Equal(register == Register16.HL ? expected : hlValue, cpu.State.HL);
                Assert.Equal(register == Register16.SP ? expected : spValue, cpu.State.SP);
            }

            [Theory]
            [InlineData(0x42, Register16.BC, 0x0000, 0x0000, 0xff, 0x00ff, 0xffff, 0xbb)] // SBC HL, BC
            [InlineData(0x42, Register16.BC, 0x0100, 0x00ff, 0xff, 0x0100, 0x0000, 0x42)]
            [InlineData(0x42, Register16.BC, 0x1000, 0x0800, 0x00, 0x1000, 0x0800, 0x1a)]
            [InlineData(0x42, Register16.BC, 0x7fff, 0xffff, 0x00, 0x7f00, 0x8000, 0x87)]
            [InlineData(0x42, Register16.BC, 0x8000, 0x0001, 0x00, 0x80ff, 0x7fff, 0x3e)]
            [InlineData(0x4a, Register16.BC, 0x00ff, 0xff00, 0x00, 0x00ff, 0xffff, 0xa8)] // ADC HL, BC
            [InlineData(0x4a, Register16.BC, 0x0800, 0x1800, 0x00, 0x0800, 0x2000, 0x30)]
            [InlineData(0x4a, Register16.BC, 0x7fff, 0x0000, 0xff, 0x7f00, 0x8000, 0x94)]
            [InlineData(0x4a, Register16.BC, 0x8000, 0x8000, 0x00, 0x8000, 0x0000, 0x45)]
            [InlineData(0x4a, Register16.BC, 0xffff, 0x0000, 0xff, 0xff00, 0x0000, 0x51)]
            [InlineData(0x52, Register16.DE, 0x0000, 0x0000, 0xff, 0x00ff, 0xffff, 0xbb)] // SBC HL, DE
            [InlineData(0x52, Register16.DE, 0x0100, 0x00ff, 0xff, 0x0100, 0x0000, 0x42)]
            [InlineData(0x52, Register16.DE, 0x1000, 0x0800, 0x00, 0x1000, 0x0800, 0x1a)]
            [InlineData(0x52, Register16.DE, 0x7fff, 0xffff, 0x00, 0x7f00, 0x8000, 0x87)]
            [InlineData(0x52, Register16.DE, 0x8000, 0x0001, 0x00, 0x80ff, 0x7fff, 0x3e)]
            [InlineData(0x5a, Register16.DE, 0x00ff, 0xff00, 0x00, 0x00ff, 0xffff, 0xa8)] // ADC HL, DE
            [InlineData(0x5a, Register16.DE, 0x0800, 0x1800, 0x00, 0x0800, 0x2000, 0x30)]
            [InlineData(0x5a, Register16.DE, 0x7fff, 0x0000, 0xff, 0x7f00, 0x8000, 0x94)]
            [InlineData(0x5a, Register16.DE, 0x8000, 0x8000, 0x00, 0x8000, 0x0000, 0x45)]
            [InlineData(0x5a, Register16.DE, 0xffff, 0x0000, 0xff, 0xff00, 0x0000, 0x51)]
            [InlineData(0x62, Register16.HL, 0x55aa, 0x55aa, 0x00, 0x5500, 0x0000, 0x42)] // SBC HL, HL
            [InlineData(0x62, Register16.HL, 0x55aa, 0x55aa, 0xff, 0x55ff, 0xffff, 0xbb)]
            [InlineData(0x6a, Register16.HL, 0x4800, 0x4800, 0x00, 0x4800, 0x9000, 0x94)] // ADC HL, HL
            [InlineData(0x6a, Register16.HL, 0x8000, 0x8000, 0xff, 0x8001, 0x0001, 0x05)]
            [InlineData(0x72, Register16.SP, 0x0000, 0x0000, 0xff, 0x00ff, 0xffff, 0xbb)] // SBC HL, SP
            [InlineData(0x72, Register16.SP, 0x0100, 0x00ff, 0xff, 0x0100, 0x0000, 0x42)]
            [InlineData(0x72, Register16.SP, 0x1000, 0x0800, 0x00, 0x1000, 0x0800, 0x1a)]
            [InlineData(0x72, Register16.SP, 0x7fff, 0xffff, 0x00, 0x7f00, 0x8000, 0x87)]
            [InlineData(0x72, Register16.SP, 0x8000, 0x0001, 0x00, 0x80ff, 0x7fff, 0x3e)]
            [InlineData(0x7a, Register16.SP, 0x00ff, 0xff00, 0x00, 0x00ff, 0xffff, 0xa8)] // ADC HL, SP
            [InlineData(0x7a, Register16.SP, 0x0800, 0x1800, 0x00, 0x0800, 0x2000, 0x30)]
            [InlineData(0x7a, Register16.SP, 0x7fff, 0x0000, 0xff, 0x7f00, 0x8000, 0x94)]
            [InlineData(0x7a, Register16.SP, 0x8000, 0x8000, 0x00, 0x8000, 0x0000, 0x45)]
            [InlineData(0x7a, Register16.SP, 0xffff, 0x0000, 0xff, 0xff00, 0x0000, 0x51)]
            public void AdcSbcHlReg16_CompletesInFifteenTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 register,
                ushort hl,
                ushort sourceValue,
                byte flags,
                ushort intermediateValue,
                ushort expectedHl,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xed, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = hl;
                cpu.State.SetRegister(register, sourceValue);
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(sourceValue, cpu.State.GetRegister(register));
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(sourceValue, cpu.State.GetRegister(register));
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 8～11 Tステート目：完了し、PCが進んでInternalへ遷移
                for (var t = 8; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 8, 4, pc: 0x0002, r: 0x02);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(sourceValue, cpu.State.GetRegister(register));
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 12～14 Tステート目：下位レジスタの代入が完了し、次のInternalへ遷移
                for (var t = 12; t <= 14; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 12, 3, pc: 0x0002, r: 0x02);
                    Assert.Equal(intermediateValue, cpu.State.HL);
                    if (register != Register16.HL)
                    {
                        Assert.Equal(sourceValue, cpu.State.GetRegister(register));
                    }
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal((ushort)(hl + 1), cpu.State.WZ);
                }

                // 15 Tステート目：上位レジスタの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(expectedHl, cpu.State.HL);
                if (register != Register16.HL)
                {
                    Assert.Equal(sourceValue, cpu.State.GetRegister(register));
                }
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal((ushort)(hl + 1), cpu.State.WZ);
            }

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
