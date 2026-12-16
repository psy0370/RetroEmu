using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Load16_Tests
        {
            public static TheoryData<byte, Register16> LoadRegImm16Cases =>
                new()
                {
                    { 0x01, Register16.BC }, // LD BC, nn
                    { 0x11, Register16.DE }, // LD DE, nn
                    { 0x21, Register16.HL }, // LD HL, nn
                    { 0x31, Register16.SP }, // LD SP, nn
                };

            [Theory]
            [MemberData(nameof(LoadRegImm16Cases))]
            public void LoadRegImm16_CompletesInTenTStates_AndAdvancesPcAndR(byte opCode, Register16 dstReg)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode, 0x10, 0xfe);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.SP = 0xdef0;
                cpu.Reset();

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.SP);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0x1234, cpu.State.BC);
                    Assert.Equal(0x5678, cpu.State.DE);
                    Assert.Equal(0x9abc, cpu.State.HL);
                    Assert.Equal(0xdef0, cpu.State.SP);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(0x1234, cpu.State.BC);
                    Assert.Equal(0x5678, cpu.State.DE);
                    Assert.Equal(0x9abc, cpu.State.HL);
                    Assert.Equal(0xdef0, cpu.State.SP);
                }

                // 7～9 Tステート目：下位レジスタの代入が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 3, pc: 0x0002, r: 0x01);
                    Assert.Equal(dstReg == Register16.BC ? 0x1210 : 0x1234, cpu.State.BC);
                    Assert.Equal(dstReg == Register16.DE ? 0x5610 : 0x5678, cpu.State.DE);
                    Assert.Equal(dstReg == Register16.HL ? 0x9a10 : 0x9abc, cpu.State.HL);
                    Assert.Equal(dstReg == Register16.SP ? 0xde10 : 0xdef0, cpu.State.SP);
                }

                // 10 Tステート目：上位レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0003, r: 0x01);
                Assert.Equal(dstReg == Register16.BC ? 0xfe10 : 0x1234, cpu.State.BC);
                Assert.Equal(dstReg == Register16.DE ? 0xfe10 : 0x5678, cpu.State.DE);
                Assert.Equal(dstReg == Register16.HL ? 0xfe10 : 0x9abc, cpu.State.HL);
                Assert.Equal(dstReg == Register16.SP ? 0xfe10 : 0xdef0, cpu.State.SP);
            }

            [Fact]
            public void LoadSpHl_CompletesInSixTStates_AndAdvancesPcAndR()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xf9); // LD SP, HL

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.SP = 0xdef0;
                cpu.Reset();

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.SP);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0x1234, cpu.State.BC);
                    Assert.Equal(0x5678, cpu.State.DE);
                    Assert.Equal(0x9abc, cpu.State.HL);
                    Assert.Equal(0xdef0, cpu.State.SP);
                }

                // 4～5 Tステート目：PCが進んで必要Tステート数が延長される
                for (var t = 4; t <= 5; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 6, pc: 0x0001, r: 0x01);
                    Assert.Equal(0x1234, cpu.State.BC);
                    Assert.Equal(0x5678, cpu.State.DE);
                    Assert.Equal(0x9abc, cpu.State.HL);
                    Assert.Equal(0xdef0, cpu.State.SP);
                }

                // 6 Tステート目：レジスタの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0x9abc, cpu.State.SP);
            }

            public static TheoryData<byte, StackRegister16, ushort, ushort, ushort> PushCases =>
                new()
                {
                    { 0xc5, StackRegister16.BC, 0xffff, 0xfffe, 0xfffd }, // PUSH BC ;SP=ffffH
                    { 0xc5, StackRegister16.BC, 0x0000, 0xffff, 0xfffe }, // PUSH BC ;SP=0000H
                    { 0xc5, StackRegister16.BC, 0x0001, 0x0000, 0xffff }, // PUSH BC ;SP=0001H
                    { 0xd5, StackRegister16.DE, 0xffff, 0xfffe, 0xfffd }, // PUSH DE ;SP=ffffH
                    { 0xd5, StackRegister16.DE, 0x0000, 0xffff, 0xfffe }, // PUSH DE ;SP=0000H
                    { 0xd5, StackRegister16.DE, 0x0001, 0x0000, 0xffff }, // PUSH DE ;SP=0001H
                    { 0xe5, StackRegister16.HL, 0xffff, 0xfffe, 0xfffd }, // PUSH HL ;SP=ffffH
                    { 0xe5, StackRegister16.HL, 0x0000, 0xffff, 0xfffe }, // PUSH HL ;SP=0000H
                    { 0xe5, StackRegister16.HL, 0x0001, 0x0000, 0xffff }, // PUSH HL ;SP=0001H
                    { 0xf5, StackRegister16.AF, 0xffff, 0xfffe, 0xfffd }, // PUSH AF ;SP=ffffH
                    { 0xf5, StackRegister16.AF, 0x0000, 0xffff, 0xfffe }, // PUSH AF ;SP=0000H
                    { 0xf5, StackRegister16.AF, 0x0001, 0x0000, 0xffff }, // PUSH AF ;SP=0001H
                };

            [Theory]
            [MemberData(nameof(PushCases))]
            public void Push_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte opCode,
                StackRegister16 register,
                ushort startAddress,
                ushort highAddress,
                ushort lowAddress
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.SP = startAddress;
                cpu.State.SetRegister(register, 0x1234);
                cpu.Reset();
                cpu.State.PC = 0x0100;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0100, r: 0x00);
                Assert.Equal(startAddress, cpu.State.SP);
                Assert.Equal(0x1234, cpu.State.GetRegister(register));
                Assert.Equal(0x00, bus.ReadByte(highAddress));
                Assert.Equal(0x00, bus.ReadByte(lowAddress));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0100, r: 0x01);
                    Assert.Equal(startAddress, cpu.State.SP);
                    Assert.Equal(0x1234, cpu.State.GetRegister(register));
                    Assert.Equal(0x00, bus.ReadByte(highAddress));
                    Assert.Equal(0x00, bus.ReadByte(lowAddress));
                }

                // 4 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x0101, r: 0x01);
                Assert.Equal(startAddress, cpu.State.SP);
                Assert.Equal(0x1234, cpu.State.GetRegister(register));
                Assert.Equal(0x00, bus.ReadByte(highAddress));
                Assert.Equal(0x00, bus.ReadByte(lowAddress));

                // 5～7 Tステート目：SPのデクリメントが完了し、MemoryWriteへ遷移
                for (var t = 5; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 5, 3, pc: 0x0101, r: 0x01);
                    Assert.Equal(highAddress, cpu.State.SP);
                    Assert.Equal(0x1234, cpu.State.GetRegister(register));
                    Assert.Equal(0x00, bus.ReadByte(highAddress));
                    Assert.Equal(0x00, bus.ReadByte(lowAddress));
                }

                // 8～10 Tステート目：上位レジスタのメモリ書き込みとSPのデクリメントが完了し、次のMemoryWriteへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 8, 3, pc: 0x0101, r: 0x01);
                    Assert.Equal(lowAddress, cpu.State.SP);
                    Assert.Equal(0x1234, cpu.State.GetRegister(register));
                    Assert.Equal(0x12, bus.ReadByte(highAddress));
                    Assert.Equal(0x00, bus.ReadByte(lowAddress));
                }

                // 11 Tステート目：下位レジスタのメモリ書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(lowAddress, cpu.State.SP);
                Assert.Equal(0x1234, cpu.State.GetRegister(register));
                Assert.Equal(0x12, bus.ReadByte(highAddress));
                Assert.Equal(0x34, bus.ReadByte(lowAddress));
            }

            public static TheoryData<byte, StackRegister16, ushort, ushort, ushort> PopCases =>
                new()
                {
                    { 0xc1, StackRegister16.BC, 0xfffe, 0xffff, 0x0000 }, // POP BC ;SP=fffeH
                    { 0xc1, StackRegister16.BC, 0xffff, 0x0000, 0x0001 }, // POP BC ;SP=ffffH
                    { 0xc1, StackRegister16.BC, 0x0000, 0x0001, 0x0002 }, // POP BC ;SP=0000H
                    { 0xd1, StackRegister16.DE, 0xfffe, 0xffff, 0x0000 }, // POP DE ;SP=fffeH
                    { 0xd1, StackRegister16.DE, 0xffff, 0x0000, 0x0001 }, // POP DE ;SP=ffffH
                    { 0xd1, StackRegister16.DE, 0x0000, 0x0001, 0x0002 }, // POP DE ;SP=0000H
                    { 0xe1, StackRegister16.HL, 0xfffe, 0xffff, 0x0000 }, // POP HL ;SP=fffeH
                    { 0xe1, StackRegister16.HL, 0xffff, 0x0000, 0x0001 }, // POP HL ;SP=ffffH
                    { 0xe1, StackRegister16.HL, 0x0000, 0x0001, 0x0002 }, // POP HL ;SP=0000H
                    { 0xf1, StackRegister16.AF, 0xfffe, 0xffff, 0x0000 }, // POP AF ;SP=fffeH
                    { 0xf1, StackRegister16.AF, 0xffff, 0x0000, 0x0001 }, // POP AF ;SP=ffffH
                    { 0xf1, StackRegister16.AF, 0x0000, 0x0001, 0x0002 }, // POP AF ;SP=0000H
                };

            [Theory]
            [MemberData(nameof(PopCases))]
            public void Pop_CompletesInTenTStates_AndAdvancesPcAndR(
                byte opCode,
                StackRegister16 register,
                ushort lowAddress,
                ushort highAddress,
                ushort finishAddress
            )
            {
                var bus = new TestBus();
                bus.LoadAt(lowAddress, 0x34);
                bus.LoadAt(highAddress, 0x12);
                bus.LoadAt(0x0100, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.SP = lowAddress;
                cpu.State.SetRegister(register, 0x9876);
                cpu.Reset();
                cpu.State.PC = 0x0100;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0100, r: 0x00);
                Assert.Equal(lowAddress, cpu.State.SP);
                Assert.Equal(0x9876, cpu.State.GetRegister(register));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0100, r: 0x01);
                    Assert.Equal(lowAddress, cpu.State.SP);
                    Assert.Equal(0x9876, cpu.State.GetRegister(register));
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0101, r: 0x01);
                    Assert.Equal(lowAddress, cpu.State.SP);
                    Assert.Equal(0x9876, cpu.State.GetRegister(register));
                }

                // 7～9 Tステート目：下位レジスタの代入とSPのインクリメントが完了し、次のMemoryReadへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 3, pc: 0x0101, r: 0x01);
                    Assert.Equal(highAddress, cpu.State.SP);
                    Assert.Equal(0x9834, cpu.State.GetRegister(register));
                }

                // 10 Tステート目：上位レジスタの代入とSPのインクリメントが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(finishAddress, cpu.State.SP);
                Assert.Equal(0x1234, cpu.State.GetRegister(register));
            }
        }
    }
}
