using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Load16_Index_Tests
        {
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
