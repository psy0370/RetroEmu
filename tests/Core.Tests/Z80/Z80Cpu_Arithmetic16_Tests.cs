using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Arithmetic16_Tests
        {
            public static TheoryData<
                byte,
                Register16,
                ushort,
                ushort,
                byte,
                ushort,
                byte,
                byte
            > AddHlReg16Cases =>
                new()
                {
                    { 0x09, Register16.BC, 0x0fff, 0x0001, 0x00, 0x1000, 0x00, 0x10 }, // ADD HL, BC
                    { 0x09, Register16.BC, 0x0fff, 0x0001, 0x00, 0x1000, 0xff, 0xd4 },
                    { 0x09, Register16.BC, 0x0001, 0xffff, 0x00, 0x0000, 0x00, 0x11 },
                    { 0x09, Register16.BC, 0x0001, 0xffff, 0x00, 0x0000, 0xff, 0xd5 },
                    { 0x09, Register16.BC, 0x0800, 0x0800, 0x00, 0x1000, 0x00, 0x10 },
                    { 0x09, Register16.BC, 0x0800, 0x0800, 0x00, 0x1000, 0xff, 0xd4 },
                    { 0x09, Register16.BC, 0x1400, 0x1400, 0x00, 0x2800, 0x00, 0x28 },
                    { 0x09, Register16.BC, 0x1400, 0x1400, 0x00, 0x2800, 0xff, 0xec },
                    { 0x19, Register16.DE, 0x0fff, 0x0001, 0x00, 0x1000, 0x00, 0x10 }, // ADD HL, DE
                    { 0x19, Register16.DE, 0x0fff, 0x0001, 0x00, 0x1000, 0xff, 0xd4 },
                    { 0x19, Register16.DE, 0x0001, 0xffff, 0x00, 0x0000, 0x00, 0x11 },
                    { 0x19, Register16.DE, 0x0001, 0xffff, 0x00, 0x0000, 0xff, 0xd5 },
                    { 0x19, Register16.DE, 0x0800, 0x0800, 0x00, 0x1000, 0x00, 0x10 },
                    { 0x19, Register16.DE, 0x0800, 0x0800, 0x00, 0x1000, 0xff, 0xd4 },
                    { 0x19, Register16.DE, 0x1400, 0x1400, 0x00, 0x2800, 0x00, 0x28 },
                    { 0x19, Register16.DE, 0x1400, 0x1400, 0x00, 0x2800, 0xff, 0xec },
                    { 0x29, Register16.HL, 0x0fff, 0x0fff, 0xfe, 0x1ffe, 0x00, 0x18 }, // ADD HL, HL
                    { 0x29, Register16.HL, 0x0fff, 0x0fff, 0xfe, 0x1ffe, 0xff, 0xdc },
                    { 0x29, Register16.HL, 0x0001, 0x0001, 0x02, 0x0002, 0x00, 0x00 },
                    { 0x29, Register16.HL, 0x0001, 0x0001, 0x02, 0x0002, 0xff, 0xc4 },
                    { 0x29, Register16.HL, 0x0800, 0x0800, 0x00, 0x1000, 0x00, 0x10 },
                    { 0x29, Register16.HL, 0x0800, 0x0800, 0x00, 0x1000, 0xff, 0xd4 },
                    { 0x29, Register16.HL, 0x1400, 0x1400, 0x00, 0x2800, 0x00, 0x28 },
                    { 0x29, Register16.HL, 0x1400, 0x1400, 0x00, 0x2800, 0xff, 0xec },
                    { 0x39, Register16.SP, 0x0fff, 0x0001, 0x00, 0x1000, 0x00, 0x10 }, // ADD HL, SP
                    { 0x39, Register16.SP, 0x0fff, 0x0001, 0x00, 0x1000, 0xff, 0xd4 },
                    { 0x39, Register16.SP, 0x0001, 0xffff, 0x00, 0x0000, 0x00, 0x11 },
                    { 0x39, Register16.SP, 0x0001, 0xffff, 0x00, 0x0000, 0xff, 0xd5 },
                    { 0x39, Register16.SP, 0x0800, 0x0800, 0x00, 0x1000, 0x00, 0x10 },
                    { 0x39, Register16.SP, 0x0800, 0x0800, 0x00, 0x1000, 0xff, 0xd4 },
                    { 0x39, Register16.SP, 0x1400, 0x1400, 0x00, 0x2800, 0x00, 0x28 },
                    { 0x39, Register16.SP, 0x1400, 0x1400, 0x00, 0x2800, 0xff, 0xec },
                };

            [Theory]
            [MemberData(nameof(AddHlReg16Cases))]
            public void AddHlReg16_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 register,
                ushort value1,
                ushort value2,
                byte result1,
                ushort result2,
                byte flags,
                byte expected
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.HL = value1;
                cpu.State.SetRegister(register, value2);
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(value1, cpu.State.HL);
                Assert.Equal(value2, cpu.State.GetRegister(register));
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xa5a5, cpu.State.WZ);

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
                    Assert.Equal(value1, cpu.State.HL);
                    Assert.Equal(value2, cpu.State.GetRegister(register));
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～7 Tステート目：完了し、PCが進んでInternalへ遷移
                for (var t = 4; t <= 7; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.Internal, cpu.State.MachineCycle);
                    Assert.Equal(t - 4, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - (t - 4), cpu.State.RemainingTStates);
                    Assert.Equal(value1, cpu.State.HL);
                    Assert.Equal(value2, cpu.State.GetRegister(register));
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 8～10 Tステート目：下位レジスタの代入が完了し、次のInternalへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.Internal, cpu.State.MachineCycle);
                    Assert.Equal(t - 8, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 8), cpu.State.RemainingTStates);
                    Assert.Equal(value1 >> 8, cpu.State.H);
                    Assert.Equal(result1, cpu.State.L);
                    if (register != Register16.HL)
                    {
                        Assert.Equal(value2, cpu.State.GetRegister(register));
                    }
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(value1 + 1, cpu.State.WZ);
                }

                // 11 Tステート目：上位レジスタの代入が完了し、次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(result2, cpu.State.HL);
                if (register != Register16.HL)
                {
                    Assert.Equal(value2, cpu.State.GetRegister(register));
                }
                Assert.Equal(expected, cpu.State.F);
                Assert.Equal(value1 + 1, cpu.State.WZ);
            }

            public static TheoryData<byte, Register16, ushort, ushort> IncDecReg16Cases =>
                new()
                {
                    { 0x03, Register16.BC, 0x0000, 0x0001 }, // INC BC
                    { 0x03, Register16.BC, 0x00ff, 0x0100 },
                    { 0x03, Register16.BC, 0xffff, 0x0000 },
                    { 0x13, Register16.DE, 0x0000, 0x0001 }, // INC DE
                    { 0x13, Register16.DE, 0x00ff, 0x0100 },
                    { 0x13, Register16.DE, 0xffff, 0x0000 },
                    { 0x23, Register16.HL, 0x0000, 0x0001 }, // INC HL
                    { 0x23, Register16.HL, 0x00ff, 0x0100 },
                    { 0x23, Register16.HL, 0xffff, 0x0000 },
                    { 0x33, Register16.SP, 0x0000, 0x0001 }, // INC SP
                    { 0x33, Register16.SP, 0x00ff, 0x0100 },
                    { 0x33, Register16.SP, 0xffff, 0x0000 },
                    { 0x0b, Register16.BC, 0x0001, 0x0000 }, // DEC BC
                    { 0x0b, Register16.BC, 0x0100, 0x00ff },
                    { 0x0b, Register16.BC, 0x0000, 0xffff },
                    { 0x1b, Register16.DE, 0x0001, 0x0000 }, // DEC DE
                    { 0x1b, Register16.DE, 0x0100, 0x00ff },
                    { 0x1b, Register16.DE, 0x0000, 0xffff },
                    { 0x2b, Register16.HL, 0x0001, 0x0000 }, // DEC HL
                    { 0x2b, Register16.HL, 0x0100, 0x00ff },
                    { 0x2b, Register16.HL, 0x0000, 0xffff },
                    { 0x3b, Register16.SP, 0x0001, 0x0000 }, // DEC SP
                    { 0x3b, Register16.SP, 0x0100, 0x00ff },
                    { 0x3b, Register16.SP, 0x0000, 0xffff },
                };

            [Theory]
            [MemberData(nameof(IncDecReg16Cases))]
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
                cpu.State.BC = bcValue;
                cpu.State.DE = deValue;
                cpu.State.HL = hlValue;
                cpu.State.SP = spValue;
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
                Assert.Equal(bcValue, cpu.State.BC);
                Assert.Equal(deValue, cpu.State.DE);
                Assert.Equal(hlValue, cpu.State.HL);
                Assert.Equal(spValue, cpu.State.SP);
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
                    Assert.Equal(bcValue, cpu.State.BC);
                    Assert.Equal(deValue, cpu.State.DE);
                    Assert.Equal(hlValue, cpu.State.HL);
                    Assert.Equal(spValue, cpu.State.SP);
                    Assert.Equal(0xff, cpu.State.F);
                }

                // 4〜5 Tステート目：PCが進んで必要Tステート数が延長される
                for (var t = 4; t <= 5; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(6, cpu.State.RequiredTStates);
                    Assert.Equal(6 - t, cpu.State.RemainingTStates);
                    Assert.Equal(bcValue, cpu.State.BC);
                    Assert.Equal(deValue, cpu.State.DE);
                    Assert.Equal(hlValue, cpu.State.HL);
                    Assert.Equal(spValue, cpu.State.SP);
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
                Assert.Equal(register == Register16.BC ? expected : bcValue, cpu.State.BC);
                Assert.Equal(register == Register16.DE ? expected : deValue, cpu.State.DE);
                Assert.Equal(register == Register16.HL ? expected : hlValue, cpu.State.HL);
                Assert.Equal(register == Register16.SP ? expected : spValue, cpu.State.SP);
                Assert.Equal(0xff, cpu.State.F);
            }
        }
    }
}
