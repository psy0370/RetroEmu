using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Stack_Tests
        {
            public static TheoryData<byte, ushort, ushort, ushort> PushStackCases =>
                new()
                {
                    { 0xc5, 0xffff, 0xfffe, 0xfffd }, // PUSH qq ;SP=ffffH
                    { 0xc5, 0x0000, 0xffff, 0xfffe }, // PUSH qq ;SP=0000H
                    { 0xc5, 0x0001, 0x0000, 0xffff }, // PUSH qq ;SP=0001H
                };

            [Theory]
            [MemberData(nameof(PushStackCases))]
            public void PushStack_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte opBase,
                ushort startAddress,
                ushort highAddress,
                ushort lowAddress
            )
            {
                foreach (var register in Enum.GetValues<StackRegister16>())
                {
                    var bus = new TestBus();
                    bus.LoadAt(0x0100, (byte)(opBase | (byte)register << 4));

                    var cpu = new Z80Cpu(bus, bus);
                    cpu.State.SP = startAddress;
                    cpu.State.SetRegister(register, 0x1234);
                    cpu.Reset();
                    cpu.State.PC = 0x0100;

                    // 1 Tステート目：完了しない
                    cpu.Tick();

                    Assert.Equal(0x0100, cpu.State.PC);
                    Assert.Equal(0x00, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(1, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(3, cpu.State.RemainingTStates);
                    Assert.Equal(startAddress, cpu.State.SP);
                    Assert.Equal(0x1234, cpu.State.GetRegister(register));
                    Assert.Equal(0x00, bus.ReadByte(highAddress));
                    Assert.Equal(0x00, bus.ReadByte(lowAddress));

                    // 2〜3 Tステート目：Rが進む
                    for (var t = 2; t <= 3; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x0100, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                        Assert.Equal(t, cpu.State.ElapsedTStates);
                        Assert.Equal(4, cpu.State.RequiredTStates);
                        Assert.Equal(4 - t, cpu.State.RemainingTStates);
                        Assert.Equal(startAddress, cpu.State.SP);
                        Assert.Equal(0x1234, cpu.State.GetRegister(register));
                        Assert.Equal(0x00, bus.ReadByte(highAddress));
                        Assert.Equal(0x00, bus.ReadByte(lowAddress));
                    }

                    // 4 Tステート目：PCが進んで必要Tステート数が延長される
                    cpu.Tick();

                    Assert.Equal(0x0101, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(4, cpu.State.ElapsedTStates);
                    Assert.Equal(5, cpu.State.RequiredTStates);
                    Assert.Equal(1, cpu.State.RemainingTStates);
                    Assert.Equal(startAddress, cpu.State.SP);
                    Assert.Equal(0x1234, cpu.State.GetRegister(register));
                    Assert.Equal(0x00, bus.ReadByte(highAddress));
                    Assert.Equal(0x00, bus.ReadByte(lowAddress));

                    // 5～7 Tステート目：SPのデクリメントが完了し、MemoryWriteへ遷移
                    for (var t = 5; t <= 7; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x0101, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.MemoryWrite, cpu.State.MachineCycle);
                        Assert.Equal(t - 5, cpu.State.ElapsedTStates);
                        Assert.Equal(3, cpu.State.RequiredTStates);
                        Assert.Equal(3 - (t - 5), cpu.State.RemainingTStates);
                        Assert.Equal(highAddress, cpu.State.SP);
                        Assert.Equal(0x1234, cpu.State.GetRegister(register));
                        Assert.Equal(0x00, bus.ReadByte(highAddress));
                        Assert.Equal(0x00, bus.ReadByte(lowAddress));
                    }

                    // 8～10 Tステート目：上位レジスタのメモリ書き込みとSPのデクリメントが完了し、次のMemoryWriteへ遷移
                    for (var t = 8; t <= 10; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x0101, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.MemoryWrite, cpu.State.MachineCycle);
                        Assert.Equal(t - 8, cpu.State.ElapsedTStates);
                        Assert.Equal(3, cpu.State.RequiredTStates);
                        Assert.Equal(3 - (t - 8), cpu.State.RemainingTStates);
                        Assert.Equal(lowAddress, cpu.State.SP);
                        Assert.Equal(0x1234, cpu.State.GetRegister(register));
                        Assert.Equal(0x12, bus.ReadByte(highAddress));
                        Assert.Equal(0x00, bus.ReadByte(lowAddress));
                    }

                    // 11 Tステート目：下位レジスタのメモリ書き込みが完了し、次のOpCodeFetchへ遷移
                    cpu.Tick();

                    Assert.Equal(0x0101, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(0, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4, cpu.State.RemainingTStates);
                    Assert.Equal(lowAddress, cpu.State.SP);
                    Assert.Equal(0x1234, cpu.State.GetRegister(register));
                    Assert.Equal(0x12, bus.ReadByte(highAddress));
                    Assert.Equal(0x34, bus.ReadByte(lowAddress));
                }
            }

            public static TheoryData<byte, ushort, ushort, ushort> PopStackCases =>
                new()
                {
                    { 0xc1, 0xfffe, 0xffff, 0x0000 }, // POP qq ;SP=fffeH
                    { 0xc1, 0xffff, 0x0000, 0x0001 }, // POP qq ;SP=ffffH
                    { 0xc1, 0x0000, 0x0001, 0x0002 }, // POP qq ;SP=0000H
                };

            [Theory]
            [MemberData(nameof(PopStackCases))]
            public void PopStack_CompletesInTenTStates_AndAdvancesPcAndR(
                byte opBase,
                ushort lowAddress,
                ushort highAddress,
                ushort finishAddress
            )
            {
                foreach (var register in Enum.GetValues<StackRegister16>())
                {
                    var bus = new TestBus();
                    bus.LoadAt(lowAddress, 0x34);
                    bus.LoadAt(highAddress, 0x12);
                    bus.LoadAt(0x0100, (byte)(opBase | (byte)register << 4));

                    var cpu = new Z80Cpu(bus, bus);
                    cpu.State.SP = lowAddress;
                    cpu.State.SetRegister(register, 0x9876);
                    cpu.Reset();
                    cpu.State.PC = 0x0100;

                    // 1 Tステート目：完了しない
                    cpu.Tick();

                    Assert.Equal(0x0100, cpu.State.PC);
                    Assert.Equal(0x00, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(1, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(3, cpu.State.RemainingTStates);
                    Assert.Equal(lowAddress, cpu.State.SP);
                    Assert.Equal(0x9876, cpu.State.GetRegister(register));

                    // 2〜3 Tステート目：Rが進む
                    for (var t = 2; t <= 3; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x0100, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                        Assert.Equal(t, cpu.State.ElapsedTStates);
                        Assert.Equal(4, cpu.State.RequiredTStates);
                        Assert.Equal(4 - t, cpu.State.RemainingTStates);
                        Assert.Equal(lowAddress, cpu.State.SP);
                        Assert.Equal(0x9876, cpu.State.GetRegister(register));
                    }

                    // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                    for (var t = 4; t <= 6; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x0101, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                        Assert.Equal(t - 4, cpu.State.ElapsedTStates);
                        Assert.Equal(3, cpu.State.RequiredTStates);
                        Assert.Equal(3 - (t - 4), cpu.State.RemainingTStates);
                        Assert.Equal(lowAddress, cpu.State.SP);
                        Assert.Equal(0x9876, cpu.State.GetRegister(register));
                    }

                    // 7～9 Tステート目：下位レジスタの代入とSPのインクリメントが完了し、次のMemoryReadへ遷移
                    for (var t = 7; t <= 9; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x0101, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                        Assert.Equal(t - 7, cpu.State.ElapsedTStates);
                        Assert.Equal(3, cpu.State.RequiredTStates);
                        Assert.Equal(3 - (t - 7), cpu.State.RemainingTStates);
                        Assert.Equal(highAddress, cpu.State.SP);
                        Assert.Equal(0x9834, cpu.State.GetRegister(register));
                    }

                    // 10 Tステート目：上位レジスタの代入とSPのインクリメントが完了し、次のOpCodeFetchへ遷移
                    cpu.Tick();

                    Assert.Equal(0x0101, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(0, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4, cpu.State.RemainingTStates);
                    Assert.Equal(finishAddress, cpu.State.SP);
                    Assert.Equal(0x1234, cpu.State.GetRegister(register));
                }
            }
        }
    }
}
