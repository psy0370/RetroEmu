using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_AddHlReg16_Tests
        {
            public static TheoryData<ushort, ushort, byte, ushort, byte, byte> AddHlReg16Cases =>
                new()
                {
                    { 0x0fff, 0x0001, 0x00, 0x1000, 0x00, 0x10 },
                    { 0x0fff, 0x0001, 0x00, 0x1000, 0xff, 0xd4 },
                    { 0x0001, 0xffff, 0x00, 0x0000, 0x00, 0x11 },
                    { 0x0001, 0xffff, 0x00, 0x0000, 0xff, 0xd5 },
                    { 0x0800, 0x0800, 0x00, 0x1000, 0x00, 0x10 },
                    { 0x0800, 0x0800, 0x00, 0x1000, 0xff, 0xd4 },
                    { 0x1400, 0x1400, 0x00, 0x2800, 0x00, 0x28 },
                    { 0x1400, 0x1400, 0x00, 0x2800, 0xff, 0xec },
                };

            [Theory]
            [MemberData(nameof(AddHlReg16Cases))]
            public void AddHlReg16_CompletesInElevenTStates_AndAdvancesPcAndR(
                ushort value1,
                ushort value2,
                byte result1,
                ushort result2,
                byte flags,
                byte expected
            )
            {
                foreach (var register in Enum.GetValues<Register16>())
                {
                    if (register == Register16.HL && value1 != value2)
                    {
                        continue;
                    }

                    var bus = new TestBus();
                    bus.LoadAt(0x0000, (byte)(0x09 | (byte)register << 4)); // ADD HL, ss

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
            }
        }
    }
}
