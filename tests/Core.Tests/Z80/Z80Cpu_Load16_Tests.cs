using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Load16_Tests
        {
            [Theory]
            [InlineData(0x01, Register16.BC)] // LD BC, nn
            [InlineData(0x11, Register16.DE)] // LD DE, nn
            [InlineData(0x21, Register16.HL)] // LD HL, nn
            [InlineData(0x31, Register16.SP)] // LD SP, nn
            public void LoadRegImm16_CompletesInTenTStates_AndAdvancesPcAndR(byte opCode, Register16 dstReg)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode, 0x10, 0xfe);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.SP = 0xdef0;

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

            [Theory]
            [InlineData(0x1234)]
            [InlineData(0x12ff)]
            [InlineData(0xffff)]
            public void LoadReg16Direct_CompletesInSixteenTStates_AndAdvancesPcAndR(ushort address)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0x2a, (byte)address, (byte)(address >> 8)); // LD HL, (nn)
                bus.LoadAt(address, 0xdc, 0xfe);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1122;
                cpu.State.DE = 0x3344;
                cpu.State.HL = 0x5566;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0xa5a5;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0100, r: 0x00);
                Assert.Equal(0x1122, cpu.State.BC);
                Assert.Equal(0x3344, cpu.State.DE);
                Assert.Equal(0x5566, cpu.State.HL);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0100, r: 0x01);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0101, r: 0x01);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 7～9 Tステート目：下位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 3, pc: 0x0102, r: 0x01);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal((byte)address, cpu.State.Z);
                }

                // 10～12 Tステート目：上位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 10; t <= 12; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 10, 3, pc: 0x0103, r: 0x01);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(address, cpu.State.WZ);
                }

                // 13～15 Tステート目：下位レジスタの代入が完了し、次のMemoryReadへ遷移
                for (var t = 13; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 13, 3, pc: 0x0103, r: 0x01);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0xdc, cpu.State.L);
                    Assert.Equal((ushort)(address + 1), cpu.State.WZ);
                }

                // 16 Tステート目：上位レジスタの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0103, r: 0x01);
                Assert.Equal(0x1122, cpu.State.BC);
                Assert.Equal(0x3344, cpu.State.DE);
                Assert.Equal(0xfedc, cpu.State.HL);
                Assert.Equal((ushort)(address + 1), cpu.State.WZ);
            }

            [Theory]
            [InlineData(0x1234)]
            [InlineData(0x12ff)]
            [InlineData(0xffff)]
            public void LoadDirectReg16_CompletesInSixteenTStates_AndAdvancesPcAndR(ushort address)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0x22, (byte)address, (byte)(address >> 8)); // LD (nn), HL
                bus.LoadAt(address, 0xff, 0xee);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0xfedc;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0xa5a5;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0100, r: 0x00);
                Assert.Equal(0xa5a5, cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte(address));
                Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0100, r: 0x01);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0101, r: 0x01);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 7～9 Tステート目：下位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 3, pc: 0x0102, r: 0x01);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal((byte)address, cpu.State.Z);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 10～12 Tステート目：上位アドレスの取得が完了し、PCが進んでMemoryWriteへ遷移
                for (var t = 10; t <= 12; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 10, 3, pc: 0x0103, r: 0x01);
                    Assert.Equal(address, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 13～15 Tステート目：下位データの書き込みが完了し、次のMemoryWriteへ遷移
                for (var t = 13; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 13, 3, pc: 0x0103, r: 0x01);
                    Assert.Equal((ushort)(address + 1), cpu.State.WZ);
                    Assert.Equal(0xdc, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 16 Tステート目：上位データの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0103, r: 0x01);
                Assert.Equal(0xfedc, cpu.State.HL);
                Assert.Equal((ushort)(address + 1), cpu.State.WZ);
                Assert.Equal(0xdc, bus.ReadByte(address));
                Assert.Equal(0xfe, bus.ReadByte((ushort)(address + 1)));
            }

            [Fact]
            public void LoadSpHl_CompletesInSixTStates_AndAdvancesPcAndR()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xf9); // LD SP, HL

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.SP = 0xdef0;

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

            [Theory]
            [InlineData(0xc5, Register16.BC, 0xffff, 0xfffe, 0xfffd)] // PUSH BC ;SP=ffffH
            [InlineData(0xc5, Register16.BC, 0x0000, 0xffff, 0xfffe)] // PUSH BC ;SP=0000H
            [InlineData(0xc5, Register16.BC, 0x0001, 0x0000, 0xffff)] // PUSH BC ;SP=0001H
            [InlineData(0xd5, Register16.DE, 0xffff, 0xfffe, 0xfffd)] // PUSH DE ;SP=ffffH
            [InlineData(0xd5, Register16.DE, 0x0000, 0xffff, 0xfffe)] // PUSH DE ;SP=0000H
            [InlineData(0xd5, Register16.DE, 0x0001, 0x0000, 0xffff)] // PUSH DE ;SP=0001H
            [InlineData(0xe5, Register16.HL, 0xffff, 0xfffe, 0xfffd)] // PUSH HL ;SP=ffffH
            [InlineData(0xe5, Register16.HL, 0x0000, 0xffff, 0xfffe)] // PUSH HL ;SP=0000H
            [InlineData(0xe5, Register16.HL, 0x0001, 0x0000, 0xffff)] // PUSH HL ;SP=0001H
            [InlineData(0xf5, Register16.AF, 0xffff, 0xfffe, 0xfffd)] // PUSH AF ;SP=ffffH
            [InlineData(0xf5, Register16.AF, 0x0000, 0xffff, 0xfffe)] // PUSH AF ;SP=0000H
            [InlineData(0xf5, Register16.AF, 0x0001, 0x0000, 0xffff)] // PUSH AF ;SP=0001H
            public void Push_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 register,
                ushort startAddress,
                ushort highAddress,
                ushort lowAddress
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.PC = 0x0100;
                cpu.State.SP = startAddress;
                cpu.State.SetRegister(register, 0x1234);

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

            [Theory]
            [InlineData(0xc1, Register16.BC, 0xfffe, 0xffff, 0x0000)] // POP BC ;SP=fffeH
            [InlineData(0xc1, Register16.BC, 0xffff, 0x0000, 0x0001)] // POP BC ;SP=ffffH
            [InlineData(0xc1, Register16.BC, 0x0000, 0x0001, 0x0002)] // POP BC ;SP=0000H
            [InlineData(0xd1, Register16.DE, 0xfffe, 0xffff, 0x0000)] // POP DE ;SP=fffeH
            [InlineData(0xd1, Register16.DE, 0xffff, 0x0000, 0x0001)] // POP DE ;SP=ffffH
            [InlineData(0xd1, Register16.DE, 0x0000, 0x0001, 0x0002)] // POP DE ;SP=0000H
            [InlineData(0xe1, Register16.HL, 0xfffe, 0xffff, 0x0000)] // POP HL ;SP=fffeH
            [InlineData(0xe1, Register16.HL, 0xffff, 0x0000, 0x0001)] // POP HL ;SP=ffffH
            [InlineData(0xe1, Register16.HL, 0x0000, 0x0001, 0x0002)] // POP HL ;SP=0000H
            [InlineData(0xf1, Register16.AF, 0xfffe, 0xffff, 0x0000)] // POP AF ;SP=fffeH
            [InlineData(0xf1, Register16.AF, 0xffff, 0x0000, 0x0001)] // POP AF ;SP=ffffH
            [InlineData(0xf1, Register16.AF, 0x0000, 0x0001, 0x0002)] // POP AF ;SP=0000H
            public void Pop_CompletesInTenTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 register,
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
                cpu.Reset();
                cpu.State.PC = 0x0100;
                cpu.State.SP = lowAddress;
                cpu.State.SetRegister(register, 0x9876);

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

            [Theory]
            [InlineData(0x4b, Register16.BC, 0x1234)] // LD BC, (nn)
            [InlineData(0x4b, Register16.BC, 0x12ff)]
            [InlineData(0x4b, Register16.BC, 0xffff)]
            [InlineData(0x5b, Register16.DE, 0x1234)] // LD DE, (nn)
            [InlineData(0x5b, Register16.DE, 0x12ff)]
            [InlineData(0x5b, Register16.DE, 0xffff)]
            [InlineData(0x6b, Register16.HL, 0x1234)] // LD HL, (nn)
            [InlineData(0x6b, Register16.HL, 0x12ff)]
            [InlineData(0x6b, Register16.HL, 0xffff)]
            [InlineData(0x7b, Register16.SP, 0x1234)] // LD SP, (nn)
            [InlineData(0x7b, Register16.SP, 0x12ff)]
            [InlineData(0x7b, Register16.SP, 0xffff)]
            public void EdPrefixLoadReg16Direct_CompletesInTwentyTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 register,
                ushort address
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode, (byte)address, (byte)(address >> 8));
                bus.LoadAt(address, 0xdc, 0xfe);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1122;
                cpu.State.DE = 0x3344;
                cpu.State.HL = 0x5566;
                cpu.State.SP = 0x7788;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0xa5a5;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(0x1122, cpu.State.BC);
                Assert.Equal(0x3344, cpu.State.DE);
                Assert.Equal(0x5566, cpu.State.HL);
                Assert.Equal(0x7788, cpu.State.SP);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x7788, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x7788, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 11～13 Tステート目：下位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 11; t <= 13; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 3, pc: 0x0103, r: 0x02);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x7788, cpu.State.SP);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal((byte)address, cpu.State.Z);
                }

                // 14～16 Tステート目：上位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 14; t <= 16; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 14, 3, pc: 0x0104, r: 0x02);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x7788, cpu.State.SP);
                    Assert.Equal(address, cpu.State.WZ);
                }

                // 17～19 Tステート目：下位レジスタの代入が完了し、次のMemoryReadへ遷移
                for (var t = 17; t <= 19; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 17, 3, pc: 0x0104, r: 0x02);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(register == Register16.BC ? 0xdc : 0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(register == Register16.DE ? 0xdc : 0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(register == Register16.HL ? 0xdc : 0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.SPH);
                    Assert.Equal(register == Register16.SP ? 0xdc : 0x88, cpu.State.SPL);
                    Assert.Equal((ushort)(address + 1), cpu.State.WZ);
                }

                // 20 Tステート目：上位レジスタの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0104, r: 0x02);
                Assert.Equal(register == Register16.BC ? 0xfedc : 0x1122, cpu.State.BC);
                Assert.Equal(register == Register16.DE ? 0xfedc : 0x3344, cpu.State.DE);
                Assert.Equal(register == Register16.HL ? 0xfedc : 0x5566, cpu.State.HL);
                Assert.Equal(register == Register16.SP ? 0xfedc : 0x7788, cpu.State.SP);
                Assert.Equal((ushort)(address + 1), cpu.State.WZ);
            }

            [Theory]
            [InlineData(0x43, Register16.BC, 0x1234)] // LD (nn), BC
            [InlineData(0x43, Register16.BC, 0x12ff)]
            [InlineData(0x43, Register16.BC, 0xffff)]
            [InlineData(0x53, Register16.DE, 0x1234)] // LD (nn), DE
            [InlineData(0x53, Register16.DE, 0x12ff)]
            [InlineData(0x53, Register16.DE, 0xffff)]
            [InlineData(0x63, Register16.HL, 0x1234)] // LD (nn), HL
            [InlineData(0x63, Register16.HL, 0x12ff)]
            [InlineData(0x63, Register16.HL, 0xffff)]
            [InlineData(0x73, Register16.SP, 0x1234)] // LD (nn), SP
            [InlineData(0x73, Register16.SP, 0x12ff)]
            [InlineData(0x73, Register16.SP, 0xffff)]
            public void EdPrefixLoadDirectReg16_CompletesInTwentyTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 register,
                ushort address
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode, (byte)address, (byte)(address >> 8));
                bus.LoadAt((ushort)(address - 1), 0xff, 0x99, 0xaa, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1122;
                cpu.State.DE = 0x3344;
                cpu.State.HL = 0x5566;
                cpu.State.SP = 0x7788;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0xa5a5;

                var expectedValue = cpu.State.GetRegister(register);

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(0xa5a5, cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte((ushort)(address - 1)));
                Assert.Equal(0x99, bus.ReadByte(address));
                Assert.Equal(0xaa, bus.ReadByte((ushort)(address + 1)));
                Assert.Equal(0xff, bus.ReadByte((ushort)(address + 2)));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte((ushort)(address - 1)));
                    Assert.Equal(0x99, bus.ReadByte(address));
                    Assert.Equal(0xaa, bus.ReadByte((ushort)(address + 1)));
                    Assert.Equal(0xff, bus.ReadByte((ushort)(address + 2)));
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte((ushort)(address - 1)));
                    Assert.Equal(0x99, bus.ReadByte(address));
                    Assert.Equal(0xaa, bus.ReadByte((ushort)(address + 1)));
                    Assert.Equal(0xff, bus.ReadByte((ushort)(address + 2)));
                }

                // 11～13 Tステート目：下位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 11; t <= 13; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 3, pc: 0x0103, r: 0x02);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal((byte)address, cpu.State.Z);
                    Assert.Equal(0xff, bus.ReadByte((ushort)(address - 1)));
                    Assert.Equal(0x99, bus.ReadByte(address));
                    Assert.Equal(0xaa, bus.ReadByte((ushort)(address + 1)));
                    Assert.Equal(0xff, bus.ReadByte((ushort)(address + 2)));
                }

                // 14～16 Tステート目：上位アドレスの取得が完了し、PCが進んでMemoryWriteへ遷移
                for (var t = 14; t <= 16; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 14, 3, pc: 0x0104, r: 0x02);
                    Assert.Equal(address, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte((ushort)(address - 1)));
                    Assert.Equal(0x99, bus.ReadByte(address));
                    Assert.Equal(0xaa, bus.ReadByte((ushort)(address + 1)));
                    Assert.Equal(0xff, bus.ReadByte((ushort)(address + 2)));
                }

                // 17～19 Tステート目：下位データの書き込みが完了し、次のMemoryWriteへ遷移
                for (var t = 17; t <= 19; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 17, 3, pc: 0x0104, r: 0x02);
                    Assert.Equal((ushort)(address + 1), cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte((ushort)(address - 1)));
                    Assert.Equal((byte)expectedValue, bus.ReadByte(address));
                    Assert.Equal(0xaa, bus.ReadByte((ushort)(address + 1)));
                    Assert.Equal(0xff, bus.ReadByte((ushort)(address + 2)));
                }

                // 20 Tステート目：上位データの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0104, r: 0x02);
                Assert.Equal((ushort)(address + 1), cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte((ushort)(address - 1)));
                Assert.Equal((byte)expectedValue, bus.ReadByte(address));
                Assert.Equal(expectedValue >> 8, bus.ReadByte((ushort)(address + 1)));
                Assert.Equal(0xff, bus.ReadByte((ushort)(address + 2)));
            }

            [Theory]
            [InlineData(0xdd, Register16.IX)] // LD IX, nn
            [InlineData(0xfd, Register16.IY)] // LD IY, nn
            public void LoadIndexImm16_CompletesInFourteenTStates_AndAdvancesPcAndR(byte prefix, Register16 index)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, prefix, 0x21, 0x10, 0xfe);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.IX = 0x5678;
                cpu.State.IY = 0x9abc;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(0x5678, cpu.State.IX);
                Assert.Equal(0x9abc, cpu.State.IY);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                }

                // 11～13 Tステート目：下位レジスタの代入が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 11; t <= 13; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 3, pc: 0x0003, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(index == Register16.IX ? 0x5610 : 0x5678, cpu.State.IX);
                    Assert.Equal(index == Register16.IY ? 0x9a10 : 0x9abc, cpu.State.IY);
                }

                // 14 Tステート目：上位レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0004, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(index == Register16.IX ? 0xfe10 : 0x5678, cpu.State.IX);
                Assert.Equal(index == Register16.IY ? 0xfe10 : 0x9abc, cpu.State.IY);
            }

            [Theory]
            [InlineData(0xdd, Register16.IX)] // LD SP, IX
            [InlineData(0xfd, Register16.IY)] // LD SP, IY
            public void LoadSpIndex_CompletesInTenTStates_AndAdvancesPcAndR(byte prefix, Register16 index)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, prefix, 0xf9);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.IX = 0x5678;
                cpu.State.IY = 0x9abc;
                cpu.State.SP = 0xdef0;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(0x5678, cpu.State.IX);
                Assert.Equal(0x9abc, cpu.State.IY);
                Assert.Equal(0xdef0, cpu.State.SP);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(0xdef0, cpu.State.SP);
                }

                // 8～9 Tステート目：PCが進んで必要Tステート数が延長される
                for (var t = 8; t <= 9; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 6, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(0xdef0, cpu.State.SP);
                }

                // 10 Tステート目：レジスタの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(0x5678, cpu.State.IX);
                Assert.Equal(0x9abc, cpu.State.IY);
                Assert.Equal(index == Register16.IX ? 0x5678 : 0x9abc, cpu.State.SP);
            }

            [Theory]
            [InlineData(Register16.IX, 0x1234)] // LD IX, (nn)
            [InlineData(Register16.IX, 0x12ff)]
            [InlineData(Register16.IX, 0xffff)]
            [InlineData(Register16.IY, 0x1234)] // LD IY, (nn)
            [InlineData(Register16.IY, 0x12ff)]
            [InlineData(Register16.IY, 0xffff)]
            public void LoadIndexDirect_CompletesInTwentyTStates_AndAdvancesPcAndR(Register16 register, ushort address)
            {
                var prefix = (byte)(register == Register16.IX ? 0xdd : 0xfd);

                var bus = new TestBus();
                bus.LoadAt(0x0100, prefix, 0x2a, (byte)address, (byte)(address >> 8));
                bus.LoadAt(address, 0xdc, 0xfe);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1122;
                cpu.State.IX = 0x3344;
                cpu.State.IY = 0x5566;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0xa5a5;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(0x1122, cpu.State.HL);
                Assert.Equal(0x3344, cpu.State.IX);
                Assert.Equal(0x5566, cpu.State.IY);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(0x1122, cpu.State.HL);
                    Assert.Equal(0x3344, cpu.State.IX);
                    Assert.Equal(0x5566, cpu.State.IY);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0x1122, cpu.State.HL);
                    Assert.Equal(0x3344, cpu.State.IX);
                    Assert.Equal(0x5566, cpu.State.IY);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 11～13 Tステート目：下位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 11; t <= 13; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 3, pc: 0x0103, r: 0x02);
                    Assert.Equal(0x1122, cpu.State.HL);
                    Assert.Equal(0x3344, cpu.State.IX);
                    Assert.Equal(0x5566, cpu.State.IY);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal((byte)address, cpu.State.Z);
                }

                // 14～16 Tステート目：上位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 14; t <= 16; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 14, 3, pc: 0x0104, r: 0x02);
                    Assert.Equal(0x1122, cpu.State.HL);
                    Assert.Equal(0x3344, cpu.State.IX);
                    Assert.Equal(0x5566, cpu.State.IY);
                    Assert.Equal(address, cpu.State.WZ);
                }

                // 17～19 Tステート目：下位レジスタの代入が完了し、次のMemoryReadへ遷移
                for (var t = 17; t <= 19; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 17, 3, pc: 0x0104, r: 0x02);
                    Assert.Equal(0x1122, cpu.State.HL);
                    Assert.Equal(register == Register16.IX ? 0x33dc : 0x3344, cpu.State.IX);
                    Assert.Equal(register == Register16.IY ? 0x55dc : 0x5566, cpu.State.IY);
                    Assert.Equal((ushort)(address + 1), cpu.State.WZ);
                }

                // 20 Tステート目：上位レジスタの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0104, r: 0x02);
                Assert.Equal(0x1122, cpu.State.HL);
                Assert.Equal(register == Register16.IX ? 0xfedc : 0x3344, cpu.State.IX);
                Assert.Equal(register == Register16.IY ? 0xfedc : 0x5566, cpu.State.IY);
                Assert.Equal((ushort)(address + 1), cpu.State.WZ);
            }

            [Theory]
            [InlineData(Register16.IX, 0x1234)] // LD (nn), IX
            [InlineData(Register16.IX, 0x12ff)]
            [InlineData(Register16.IX, 0xffff)]
            [InlineData(Register16.IY, 0x1234)] // LD (nn), IY
            [InlineData(Register16.IY, 0x12ff)]
            [InlineData(Register16.IY, 0xffff)]
            public void LoadDirectIndex_CompletesInTwentyTStates_AndAdvancesPcAndR(Register16 register, ushort address)
            {
                var prefix = (byte)(register == Register16.IX ? 0xdd : 0xfd);

                var bus = new TestBus();
                bus.LoadAt(0x0100, prefix, 0x22, (byte)address, (byte)(address >> 8));
                bus.LoadAt(address, 0xff, 0xee);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.IX = 0x5678;
                cpu.State.IY = 0x9abc;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0xa5a5;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(0x5678, cpu.State.IX);
                Assert.Equal(0x9abc, cpu.State.IY);
                Assert.Equal(0xa5a5, cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte(address));
                Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 11～13 Tステート目：下位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 11; t <= 13; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 3, pc: 0x0103, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal((byte)address, cpu.State.Z);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 14～16 Tステート目：上位アドレスの取得が完了し、PCが進んでMemoryWriteへ遷移
                for (var t = 14; t <= 16; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 14, 3, pc: 0x0104, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(address, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 17～19 Tステート目：下位データの書き込みが完了し、次のMemoryWriteへ遷移
                for (var t = 17; t <= 19; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 17, 3, pc: 0x0104, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal((ushort)(address + 1), cpu.State.WZ);
                    Assert.Equal(register == Register16.IX ? 0x78 : 0xbc, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 20 Tステート目：上位データの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0104, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(0x5678, cpu.State.IX);
                Assert.Equal(0x9abc, cpu.State.IY);
                Assert.Equal((ushort)(address + 1), cpu.State.WZ);
                Assert.Equal(register == Register16.IX ? 0x78 : 0xbc, bus.ReadByte(address));
                Assert.Equal(register == Register16.IX ? 0x56 : 0x9a, bus.ReadByte((ushort)(address + 1)));
            }

            [Theory]
            [InlineData(0xdd, Register16.IX, 0xffff, 0xfffe, 0xfffd)] // PUSH IX ;SP=ffffH
            [InlineData(0xdd, Register16.IX, 0x0000, 0xffff, 0xfffe)] // PUSH IX ;SP=0000H
            [InlineData(0xdd, Register16.IX, 0x0001, 0x0000, 0xffff)] // PUSH IX ;SP=0001H
            [InlineData(0xfd, Register16.IY, 0xffff, 0xfffe, 0xfffd)] // PUSH IY ;SP=ffffH
            [InlineData(0xfd, Register16.IY, 0x0000, 0xffff, 0xfffe)] // PUSH IY ;SP=0000H
            [InlineData(0xfd, Register16.IY, 0x0001, 0x0000, 0xffff)] // PUSH IY ;SP=0001H
            public void PushIndex_CompletesInFifteenTStates_AndAdvancesPcAndR(
                byte prefix,
                Register16 register,
                ushort startAddress,
                ushort highAddress,
                ushort lowAddress
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, prefix, 0xe5);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.IX = 0x5678;
                cpu.State.IY = 0x9abc;
                cpu.State.SP = startAddress;
                cpu.State.PC = 0x0100;

                var expectedLowValue = cpu.State.GetRegisterLow(register);
                var expectedHighValue = cpu.State.GetRegisterHigh(register);

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(0x5678, cpu.State.IX);
                Assert.Equal(0x9abc, cpu.State.IY);
                Assert.Equal(startAddress, cpu.State.SP);
                Assert.Equal(0x00, bus.ReadByte(highAddress));
                Assert.Equal(0x00, bus.ReadByte(lowAddress));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(startAddress, cpu.State.SP);
                    Assert.Equal(0x00, bus.ReadByte(highAddress));
                    Assert.Equal(0x00, bus.ReadByte(lowAddress));
                }

                // 8 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x0102, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(0x5678, cpu.State.IX);
                Assert.Equal(0x9abc, cpu.State.IY);
                Assert.Equal(startAddress, cpu.State.SP);
                Assert.Equal(0x00, bus.ReadByte(highAddress));
                Assert.Equal(0x00, bus.ReadByte(lowAddress));

                // 9～11 Tステート目：SPのデクリメントが完了し、MemoryWriteへ遷移
                for (var t = 9; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 9, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(highAddress, cpu.State.SP);
                    Assert.Equal(0x00, bus.ReadByte(highAddress));
                    Assert.Equal(0x00, bus.ReadByte(lowAddress));
                }

                // 12～14 Tステート目：上位レジスタのメモリ書き込みとSPのデクリメントが完了し、次のMemoryWriteへ遷移
                for (var t = 12; t <= 14; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 12, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(lowAddress, cpu.State.SP);
                    Assert.Equal(expectedHighValue, bus.ReadByte(highAddress));
                    Assert.Equal(0x00, bus.ReadByte(lowAddress));
                }

                // 15 Tステート目：下位レジスタのメモリ書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(0x5678, cpu.State.IX);
                Assert.Equal(0x9abc, cpu.State.IY);
                Assert.Equal(lowAddress, cpu.State.SP);
                Assert.Equal(expectedHighValue, bus.ReadByte(highAddress));
                Assert.Equal(expectedLowValue, bus.ReadByte(lowAddress));
            }

            [Theory]
            [InlineData(0xdd, Register16.IX, 0xfffe, 0xffff, 0x0000)] // POP IX ;SP=fffeH
            [InlineData(0xdd, Register16.IX, 0xffff, 0x0000, 0x0001)] // POP IX ;SP=ffffH
            [InlineData(0xdd, Register16.IX, 0x0000, 0x0001, 0x0002)] // POP IX ;SP=0000H
            [InlineData(0xfd, Register16.IY, 0xfffe, 0xffff, 0x0000)] // POP IY ;SP=fffeH
            [InlineData(0xfd, Register16.IY, 0xffff, 0x0000, 0x0001)] // POP IY ;SP=ffffH
            [InlineData(0xfd, Register16.IY, 0x0000, 0x0001, 0x0002)] // POP IY ;SP=0000H
            public void PopIndex_CompletesInFourteenTStates_AndAdvancesPcAndR(
                byte prefix,
                Register16 register,
                ushort lowAddress,
                ushort highAddress,
                ushort finishAddress
            )
            {
                var bus = new TestBus();
                bus.LoadAt(lowAddress, 0x76);
                bus.LoadAt(highAddress, 0x98);
                bus.LoadAt(0x0100, prefix, 0xe1);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.IX = 0x5678;
                cpu.State.IY = 0x9abc;
                cpu.State.SP = lowAddress;
                cpu.State.PC = 0x0100;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(0x5678, cpu.State.IX);
                Assert.Equal(0x9abc, cpu.State.IY);
                Assert.Equal(lowAddress, cpu.State.SP);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(lowAddress, cpu.State.SP);
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(0x5678, cpu.State.IX);
                    Assert.Equal(0x9abc, cpu.State.IY);
                    Assert.Equal(lowAddress, cpu.State.SP);
                }

                // 11～13 Tステート目：下位レジスタの代入とSPのインクリメントが完了し、次のMemoryReadへ遷移
                for (var t = 11; t <= 13; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(register == Register16.IX ? 0x5676 : 0x5678, cpu.State.IX);
                    Assert.Equal(register == Register16.IY ? 0x9a76 : 0x9abc, cpu.State.IY);
                    Assert.Equal(highAddress, cpu.State.SP);
                }

                // 14 Tステート目：上位レジスタの代入とSPのインクリメントが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(register == Register16.IX ? 0x9876 : 0x5678, cpu.State.IX);
                Assert.Equal(register == Register16.IY ? 0x9876 : 0x9abc, cpu.State.IY);
                Assert.Equal(finishAddress, cpu.State.SP);
            }
        }
    }
}
