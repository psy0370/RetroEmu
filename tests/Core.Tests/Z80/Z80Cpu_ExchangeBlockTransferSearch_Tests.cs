using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_ExchangeBlockTransferSearch_Tests
        {
            [Fact]
            public void ExchangeDeHl_CompletesInFourTStates_AndAdvancesPcAndR()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xeb); // EX DE, HL

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.AF = 0xdef0;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.AF);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0x1234, cpu.State.BC);
                    Assert.Equal(0x5678, cpu.State.DE);
                    Assert.Equal(0x9abc, cpu.State.HL);
                    Assert.Equal(0xdef0, cpu.State.AF);
                }

                // 4 Tステート目：レジスタの交換が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x9abc, cpu.State.DE);
                Assert.Equal(0x5678, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.AF);
            }

            [Fact]
            public void ExchangeAfAltAf_CompletesInFourTStates_AndAdvancesPcAndR()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x08); // EX AF, AF'

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.AF = 0xdef0;
                cpu.State.AltBC = 0xfedc;
                cpu.State.AltDE = 0xba98;
                cpu.State.AltHL = 0x7654;
                cpu.State.AltAF = 0x3210;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.AF);
                Assert.Equal(0xfedc, cpu.State.AltBC);
                Assert.Equal(0xba98, cpu.State.AltDE);
                Assert.Equal(0x7654, cpu.State.AltHL);
                Assert.Equal(0x3210, cpu.State.AltAF);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0x1234, cpu.State.BC);
                    Assert.Equal(0x5678, cpu.State.DE);
                    Assert.Equal(0x9abc, cpu.State.HL);
                    Assert.Equal(0xdef0, cpu.State.AF);
                    Assert.Equal(0xfedc, cpu.State.AltBC);
                    Assert.Equal(0xba98, cpu.State.AltDE);
                    Assert.Equal(0x7654, cpu.State.AltHL);
                    Assert.Equal(0x3210, cpu.State.AltAF);
                }

                // 4 Tステート目：レジスタの交換が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0x3210, cpu.State.AF);
                Assert.Equal(0xfedc, cpu.State.AltBC);
                Assert.Equal(0xba98, cpu.State.AltDE);
                Assert.Equal(0x7654, cpu.State.AltHL);
                Assert.Equal(0xdef0, cpu.State.AltAF);
            }

            [Fact]
            public void ExchangeExx_CompletesInFourTStates_AndAdvancesPcAndR()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xd9); // EXX

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.AF = 0xdef0;
                cpu.State.AltBC = 0xfedc;
                cpu.State.AltDE = 0xba98;
                cpu.State.AltHL = 0x7654;
                cpu.State.AltAF = 0x3210;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.AF);
                Assert.Equal(0xfedc, cpu.State.AltBC);
                Assert.Equal(0xba98, cpu.State.AltDE);
                Assert.Equal(0x7654, cpu.State.AltHL);
                Assert.Equal(0x3210, cpu.State.AltAF);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0x1234, cpu.State.BC);
                    Assert.Equal(0x5678, cpu.State.DE);
                    Assert.Equal(0x9abc, cpu.State.HL);
                    Assert.Equal(0xdef0, cpu.State.AF);
                    Assert.Equal(0xfedc, cpu.State.AltBC);
                    Assert.Equal(0xba98, cpu.State.AltDE);
                    Assert.Equal(0x7654, cpu.State.AltHL);
                    Assert.Equal(0x3210, cpu.State.AltAF);
                }

                // 4 Tステート目：レジスタの交換が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0xfedc, cpu.State.BC);
                Assert.Equal(0xba98, cpu.State.DE);
                Assert.Equal(0x7654, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.AF);
                Assert.Equal(0x1234, cpu.State.AltBC);
                Assert.Equal(0x5678, cpu.State.AltDE);
                Assert.Equal(0x9abc, cpu.State.AltHL);
                Assert.Equal(0x3210, cpu.State.AltAF);
            }

            [Theory]
            [InlineData(0x1234)]
            [InlineData(0xffff)]
            public void ExchangeIndirectSpHl_CompletesInNineteenTStates_AndAdvancesPcAndR(ushort address)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xe3); // EX (SP), HL
                bus.LoadAt(address, 0xff, 0xee);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0xfedc;
                cpu.State.PC = 0x0100;
                cpu.State.SP = address;
                cpu.State.WZ = 0x5a5a;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0100, r: 0x00);
                Assert.Equal(0xfedc, cpu.State.HL);
                Assert.Equal(address, cpu.State.SP);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte(address));
                Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0100, r: 0x01);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0101, r: 0x01);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 7～10 Tステート目：スタックから下位アドレスの取得が完了し、次のMemoryReadへ遷移
                for (var t = 7; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 4, pc: 0x0101, r: 0x01);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0x5aff, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 11～13 Tステート目：スタックから上位アドレスの取得が完了し、MemoryWriteへ遷移
                for (var t = 11; t <= 13; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 11, 3, pc: 0x0101, r: 0x01);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0xeeff, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 14～18 Tステート目：スタックに上位アドレスの書き込みが完了し、次のMemoryWriteへ遷移
                for (var t = 14; t <= 18; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 14, 5, pc: 0x0101, r: 0x01);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0xeeff, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xfe, bus.ReadByte((ushort)(address + 1)));
                }

                // 19 Tステート目：スタックに下位データの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(0xeeff, cpu.State.HL);
                Assert.Equal(address, cpu.State.SP);
                Assert.Equal(0xeeff, cpu.State.WZ);
                Assert.Equal(0xdc, bus.ReadByte(address));
                Assert.Equal(0xfe, bus.ReadByte((ushort)(address + 1)));
            }

            [Theory]
            [InlineData(0xa0, 1, 0x00, 0x0002, 0x2000, 0x1000, 0x00, 0x00, 0x04)] // LDI
            [InlineData(0xa0, 1, 0x00, 0x0002, 0x2000, 0x1000, 0x00, 0xff, 0xc5)]
            [InlineData(0xa0, 1, 0x00, 0x0001, 0x2000, 0x1000, 0x00, 0x00, 0x00)]
            [InlineData(0xa0, 1, 0x00, 0x0001, 0x2000, 0x1000, 0x00, 0xff, 0xc1)]
            [InlineData(0xa0, 1, 0x00, 0x0000, 0x2000, 0x1000, 0x00, 0x00, 0x04)]
            [InlineData(0xa0, 1, 0x00, 0x0002, 0x2000, 0xffff, 0x77, 0x00, 0x24)]
            [InlineData(0xa0, 1, 0x00, 0x0002, 0xffff, 0x1000, 0x88, 0x00, 0x0c)]
            [InlineData(0xa0, 1, 0x00, 0x0002, 0xffff, 0xffff, 0x99, 0x00, 0x0c)]
            [InlineData(0xa0, 1, 0x01, 0x0001, 0x2000, 0x1000, 0x01, 0x00, 0x20)]
            [InlineData(0xa0, 1, 0x02, 0x0001, 0x2000, 0x1000, 0x00, 0x00, 0x20)]
            [InlineData(0xa0, 1, 0x05, 0x0001, 0x2000, 0x1000, 0x03, 0x00, 0x08)]
            [InlineData(0xa0, 1, 0x09, 0x0001, 0x2000, 0x1000, 0x01, 0x00, 0x28)]
            [InlineData(0xa0, 1, 0x20, 0x0001, 0x2000, 0x1000, 0x00, 0x00, 0x00)]
            [InlineData(0xa0, 1, 0xff, 0x0001, 0x2000, 0x1000, 0x03, 0x00, 0x20)]
            [InlineData(0xa8, -1, 0x00, 0x0000, 0x2000, 0x1000, 0x00, 0x00, 0x04)] // LDD
            [InlineData(0xa8, -1, 0x00, 0x0001, 0x2000, 0x1000, 0x00, 0x00, 0x00)]
            [InlineData(0xa8, -1, 0x00, 0x0001, 0x2000, 0x1000, 0x00, 0xff, 0xc1)]
            [InlineData(0xa8, -1, 0x00, 0x0002, 0x2000, 0x1000, 0x00, 0x00, 0x04)]
            [InlineData(0xa8, -1, 0x00, 0x0002, 0x2000, 0x1000, 0x00, 0xff, 0xc5)]
            [InlineData(0xa8, -1, 0x00, 0x0002, 0x0000, 0x1000, 0x88, 0x00, 0x0c)]
            [InlineData(0xa8, -1, 0x00, 0x0002, 0x0000, 0x0000, 0x99, 0x00, 0x0c)]
            [InlineData(0xa8, -1, 0x00, 0x0002, 0x2000, 0x0000, 0x77, 0x00, 0x24)]
            [InlineData(0xa8, -1, 0x02, 0x0001, 0x2000, 0x1000, 0x00, 0x00, 0x20)]
            [InlineData(0xa8, -1, 0x09, 0x0001, 0x2000, 0x1000, 0x01, 0x00, 0x28)]
            [InlineData(0xa8, -1, 0x20, 0x0001, 0x2000, 0x1000, 0x00, 0x00, 0x00)]
            public void LdiLdd_CompletesInSixteenTStates_AndAdvancesPcAndR(
                byte opCode,
                int direction,
                byte a,
                ushort bc,
                ushort de,
                ushort hl,
                byte data,
                byte flags,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode);
                bus.LoadAt(de, 0x55);
                bus.LoadAt(hl, data);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.DE = de;
                cpu.State.HL = hl;
                cpu.State.A = a;
                cpu.State.F = flags;
                cpu.State.PC = 0x0100;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(de, cpu.State.DE);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(a, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(data, bus.ReadByte(hl));
                Assert.Equal(de == hl ? data : 0x55, bus.ReadByte(de));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(de, cpu.State.DE);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(data, bus.ReadByte(hl));
                    Assert.Equal(de == hl ? data : 0x55, bus.ReadByte(de));
                }

                // 8〜10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(de, cpu.State.DE);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(data, bus.ReadByte(hl));
                    Assert.Equal(de == hl ? data : 0x55, bus.ReadByte(de));
                }

                // 11〜15 Tステート目：メモリの読み込みが完了し、MemoryWriteへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 11, 5, pc: 0x0102, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(de, cpu.State.DE);
                    Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(data, bus.ReadByte(hl));
                    Assert.Equal(de == hl ? data : 0x55, bus.ReadByte(de));
                }

                // 16 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                Assert.Equal((ushort)(bc - 1), cpu.State.BC);
                Assert.Equal((ushort)(de + direction), cpu.State.DE);
                Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                Assert.Equal(a, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal(data, bus.ReadByte(hl));
                Assert.Equal(data, bus.ReadByte(de));
            }

            [Theory]
            [InlineData(0xb0, 1, 0x0100, 0x00, 0x0001, 0x2000, 0x1000, 0x00, 0x00, 0x00, 0x00, true)] // LDIR
            [InlineData(0xb0, 1, 0x0100, 0x09, 0x0001, 0x2000, 0x1000, 0x01, 0x00, 0x00, 0x28, true)]
            [InlineData(0xb0, 1, 0x0100, 0x09, 0x0002, 0x2000, 0x1000, 0x01, 0x00, 0x2c, 0x04, false)]
            [InlineData(0xb0, 1, 0x2800, 0x00, 0x0002, 0x2000, 0x1000, 0x00, 0x00, 0x04, 0x2c, false)]
            [InlineData(0xb8, -1, 0x0100, 0x00, 0x0001, 0x2000, 0x1000, 0x00, 0x00, 0x00, 0x00, true)] // LDDR
            [InlineData(0xb8, -1, 0x0100, 0x09, 0x0001, 0x2000, 0x1000, 0x01, 0x00, 0x00, 0x28, true)]
            [InlineData(0xb8, -1, 0x0100, 0x09, 0x0002, 0x2000, 0x1000, 0x01, 0x00, 0x2c, 0x04, false)]
            [InlineData(0xb8, -1, 0x2800, 0x00, 0x0002, 0x2000, 0x1000, 0x00, 0x00, 0x04, 0x2c, false)]
            public void LdirLddr_SingleIteration_AndAdvancesPcAndR(
                byte opCode,
                int direction,
                ushort pc,
                byte a,
                ushort bc,
                ushort de,
                ushort hl,
                byte data,
                byte flags,
                byte intermediateFlags,
                byte expectedFlags,
                bool isLastIteration
            )
            {
                var bus = new TestBus();
                bus.LoadAt(pc, 0xed, opCode);
                bus.LoadAt(de, 0x55);
                bus.LoadAt(hl, data);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.DE = de;
                cpu.State.HL = hl;
                cpu.State.A = a;
                cpu.State.F = flags;
                cpu.State.PC = pc;
                cpu.State.WZ = 0x5a5a;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: (ushort)(pc + 1), r: 0x01);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(de, cpu.State.DE);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(a, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(data, bus.ReadByte(hl));
                Assert.Equal(de == hl ? data : 0x55, bus.ReadByte(de));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: (ushort)(pc + 1), r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(de, cpu.State.DE);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                    Assert.Equal(de == hl ? data : 0x55, bus.ReadByte(de));
                }

                // 8〜10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: (ushort)(pc + 2), r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(de, cpu.State.DE);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                    Assert.Equal(de == hl ? data : 0x55, bus.ReadByte(de));
                }

                // 11〜15 Tステート目：メモリの読み込みが完了し、MemoryWriteへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 11, 5, pc: (ushort)(pc + 2), r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(de, cpu.State.DE);
                    Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                    Assert.Equal(de == hl ? data : 0x55, bus.ReadByte(de));
                }

                if (isLastIteration)
                {
                    // 16 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: (ushort)(pc + 2), r: 0x02);
                    Assert.Equal((ushort)(bc - 1), cpu.State.BC);
                    Assert.Equal((ushort)(de + direction), cpu.State.DE);
                    Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                    Assert.Equal(expectedFlags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                    Assert.Equal(data, bus.ReadByte(de));
                }
                else
                {
                    // 16〜20 Tステート目：メモリの書き込みが完了し、Internalへ遷移
                    for (var t = 16; t <= 20; t++)
                    {
                        TestHelper.AssertCycle(
                            cpu,
                            MachineCycleKind.Internal,
                            t - 16,
                            5,
                            pc: (ushort)(pc + 2),
                            r: 0x02
                        );
                        Assert.Equal((ushort)(bc - 1), cpu.State.BC);
                        Assert.Equal((ushort)(de + direction), cpu.State.DE);
                        Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                        Assert.Equal(intermediateFlags, cpu.State.F);
                        Assert.Equal(0x5a5a, cpu.State.WZ);
                        Assert.Equal(data, bus.ReadByte(hl));
                        Assert.Equal(data, bus.ReadByte(de));
                    }

                    // 21 Tステート目：ループ用の演算が完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: pc, r: 0x02);
                    Assert.Equal((ushort)(bc - 1), cpu.State.BC);
                    Assert.Equal((ushort)(de + direction), cpu.State.DE);
                    Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                    Assert.Equal(expectedFlags, cpu.State.F);
                    Assert.Equal((ushort)(pc + 1), cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(de));
                }
            }

            [Theory]
            [InlineData(0xb0, 1, 0x2000, 0x1000, false)]
            [InlineData(0xb0, 1, 0x1001, 0x1000, true)]
            [InlineData(0xb8, -1, 0x2002, 0x1002, false)]
            public void LdirLddr_TransfersMultipleBytes(
                byte opCode,
                int direction,
                ushort de,
                ushort hl,
                bool isOverlap
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode);
                bus.LoadAt(hl, 0x11);
                bus.LoadAt((ushort)(hl + direction), 0x22);
                bus.LoadAt((ushort)(hl + (direction * 2)), 0x33);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x0003;
                cpu.State.DE = de;
                cpu.State.HL = hl;
                cpu.State.PC = 0x0100;

                // 1回目(21T) + 2回目(21T) + 3回目(16T) = 58 Tステートで完了
                TestHelper.AdvanceTicks(cpu, 57);
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x06);
                Assert.Equal(0x0000, cpu.State.BC);
                Assert.Equal((ushort)(de + (direction * 3)), cpu.State.DE);
                Assert.Equal((ushort)(hl + (direction * 3)), cpu.State.HL);
                Assert.Equal(0x11, bus.ReadByte(de));
                Assert.Equal(isOverlap ? 0x11 : 0x22, bus.ReadByte((ushort)(de + direction)));
                Assert.Equal(isOverlap ? 0x11 : 0x33, bus.ReadByte((ushort)(de + (direction * 2))));
            }

            [Theory]
            [InlineData(0xa1, 1, 0x00, 0x0002, 0xffff, 0x5a5a, 0x00, 0x00, 0x46)] // CPI
            [InlineData(0xa1, 1, 0x00, 0x0002, 0xffff, 0x5a5a, 0x00, 0xff, 0x47)]
            [InlineData(0xa1, 1, 0x10, 0x0002, 0x1000, 0x5a5a, 0x11, 0x00, 0xbe)]
            [InlineData(0xa1, 1, 0x10, 0x0002, 0x1000, 0x5a5a, 0x11, 0xff, 0xbf)]
            [InlineData(0xa1, 1, 0x20, 0x0002, 0x1000, 0x5a5a, 0x10, 0x00, 0x06)]
            [InlineData(0xa1, 1, 0x20, 0x0002, 0x1000, 0x5a5a, 0x10, 0xff, 0x07)]
            [InlineData(0xa1, 1, 0x42, 0x0000, 0x1000, 0x5a5a, 0x42, 0x00, 0x46)]
            [InlineData(0xa1, 1, 0x42, 0x0000, 0x1000, 0x5a5a, 0x42, 0xff, 0x47)]
            [InlineData(0xa1, 1, 0x42, 0x0001, 0x1000, 0x5a5a, 0x42, 0x00, 0x42)]
            [InlineData(0xa1, 1, 0x42, 0x0001, 0x1000, 0x5a5a, 0x42, 0xff, 0x43)]
            [InlineData(0xa1, 1, 0x42, 0x0002, 0x1000, 0x5a5a, 0x42, 0x00, 0x46)]
            [InlineData(0xa1, 1, 0x42, 0x0002, 0x1000, 0xffff, 0x42, 0xff, 0x47)]
            [InlineData(0xa9, -1, 0x00, 0x0002, 0x0000, 0x5a5a, 0x00, 0x00, 0x46)] // CPD
            [InlineData(0xa9, -1, 0x00, 0x0002, 0x0000, 0x5a5a, 0x00, 0xff, 0x47)]
            [InlineData(0xa9, -1, 0x10, 0x0002, 0x1000, 0x5a5a, 0x11, 0x00, 0xbe)]
            [InlineData(0xa9, -1, 0x10, 0x0002, 0x1000, 0x5a5a, 0x11, 0xff, 0xbf)]
            [InlineData(0xa9, -1, 0x42, 0x0001, 0x1000, 0x5a5a, 0x42, 0x00, 0x42)]
            [InlineData(0xa9, -1, 0x42, 0x0001, 0x1000, 0x5a5a, 0x42, 0xff, 0x43)]
            [InlineData(0xa9, -1, 0x42, 0x0002, 0x1000, 0x5a5a, 0x42, 0x00, 0x46)]
            [InlineData(0xa9, -1, 0x42, 0x0002, 0x1000, 0x0000, 0x42, 0xff, 0x47)]
            public void CpiCpd_CompletesInSixteenTStates_AndAdvancesPcAndR(
                byte opCode,
                int direction,
                byte a,
                ushort bc,
                ushort hl,
                ushort wz,
                byte data,
                byte flags,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode);
                bus.LoadAt(hl, data);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.HL = hl;
                cpu.State.A = a;
                cpu.State.F = flags;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = wz;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(a, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(wz, cpu.State.WZ);
                Assert.Equal(data, bus.ReadByte(hl));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(wz, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                }

                // 8〜10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(wz, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                }

                // 11〜15 Tステート目：メモリの読み込みが完了し、Internalへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 11, 5, pc: 0x0102, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(wz, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                }

                // 16 Tステート目：比較が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                Assert.Equal((ushort)(bc - 1), cpu.State.BC);
                Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                Assert.Equal(a, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal((ushort)(wz + direction), cpu.State.WZ);
                Assert.Equal(data, bus.ReadByte(hl));
            }

            [Theory]
            [InlineData(0xb1, 1, 0x0100, 0x42, 0x0001, 0x1000, 0x10, 0x00, 0x22, true)] // CPIR
            [InlineData(0xb1, 1, 0x0100, 0x42, 0x0002, 0x1000, 0x10, 0x00, 0x06, false)]
            [InlineData(0xb1, 1, 0x0100, 0x42, 0x0002, 0x1000, 0x42, 0x00, 0x46, true)]
            [InlineData(0xb1, 1, 0x2800, 0x42, 0x0002, 0x1000, 0x10, 0x00, 0x2e, false)]
            [InlineData(0xb9, -1, 0x0100, 0x42, 0x0001, 0x1000, 0x10, 0x00, 0x22, true)] // CPDR
            [InlineData(0xb9, -1, 0x0100, 0x42, 0x0002, 0x1000, 0x10, 0x00, 0x06, false)]
            [InlineData(0xb9, -1, 0x0100, 0x42, 0x0002, 0x1000, 0x42, 0x00, 0x46, true)]
            [InlineData(0xb9, -1, 0x2800, 0x42, 0x0002, 0x1000, 0x10, 0x00, 0x2e, false)]
            public void CpirCpdr_SingleIteration_AndAdvancesPcAndR(
                byte opCode,
                int direction,
                ushort pc,
                byte a,
                ushort bc,
                ushort hl,
                byte data,
                byte flags,
                byte expectedFlags,
                bool isLastIteration
            )
            {
                var bus = new TestBus();
                bus.LoadAt(pc, 0xed, opCode);
                bus.LoadAt(hl, data);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.HL = hl;
                cpu.State.A = a;
                cpu.State.F = flags;
                cpu.State.PC = pc;
                cpu.State.WZ = 0x5a5a;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: (ushort)(pc + 1), r: 0x01);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(a, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(data, bus.ReadByte(hl));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: (ushort)(pc + 1), r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                }

                // 8〜10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: (ushort)(pc + 2), r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                }

                // 11〜15 Tステート目：メモリの読み込みが完了し、Internalへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 11, 5, pc: (ushort)(pc + 2), r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                }

                if (isLastIteration)
                {
                    // 16 Tステート目：比較が完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: (ushort)(pc + 2), r: 0x02);
                    Assert.Equal((ushort)(bc - 1), cpu.State.BC);
                    Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                    Assert.Equal(expectedFlags, cpu.State.F);
                    Assert.Equal((ushort)(0x5a5a + direction), cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                }
                else
                {
                    // 16〜20 Tステート目：比較が完了し、Internalへ遷移
                    for (var t = 16; t <= 20; t++)
                    {
                        TestHelper.AssertCycle(
                            cpu,
                            MachineCycleKind.Internal,
                            t - 16,
                            5,
                            pc: (ushort)(pc + 2),
                            r: 0x02
                        );
                        Assert.Equal((ushort)(bc - 1), cpu.State.BC);
                        Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                        Assert.Equal((ushort)(0x5a5a + direction), cpu.State.WZ);
                        Assert.Equal(data, bus.ReadByte(hl));
                    }

                    // 21 Tステート目：ループ用の演算が完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: pc, r: 0x02);
                    Assert.Equal((ushort)(bc - 1), cpu.State.BC);
                    Assert.Equal((ushort)(hl + direction), cpu.State.HL);
                    Assert.Equal(expectedFlags, cpu.State.F);
                    Assert.Equal((ushort)(pc + 1), cpu.State.WZ);
                }
            }

            [Theory]
            [InlineData(0xb1, 0x11, 0x0003, 0x1000, 16, 0x0002, 0x1001, 0x02)]
            [InlineData(0xb1, 0x22, 0x0003, 0x1000, 37, 0x0001, 0x1002, 0x04)]
            [InlineData(0xb1, 0x33, 0x0003, 0x1000, 58, 0x0000, 0x1003, 0x06)]
            [InlineData(0xb1, 0x99, 0x0003, 0x1000, 58, 0x0000, 0x1003, 0x06)]
            [InlineData(0xb1, 0x33, 0x0002, 0x1000, 37, 0x0000, 0x1002, 0x04)]
            [InlineData(0xb9, 0x33, 0x0003, 0x1002, 16, 0x0002, 0x1001, 0x02)]
            [InlineData(0xb9, 0x22, 0x0003, 0x1002, 37, 0x0001, 0x1000, 0x04)]
            [InlineData(0xb9, 0x11, 0x0003, 0x1002, 58, 0x0000, 0x0fff, 0x06)]
            [InlineData(0xb9, 0x99, 0x0003, 0x1002, 58, 0x0000, 0x0fff, 0x06)]
            [InlineData(0xb9, 0x11, 0x0002, 0x1002, 37, 0x0000, 0x1000, 0x04)]
            public void CpirCpdr_ComparesMultipleBytes(
                byte opCode,
                byte a,
                ushort bc,
                ushort hl,
                int tStates,
                ushort expectedBC,
                ushort expectedHL,
                byte expectedR
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode);
                bus.LoadAt(0x1000, 0x11, 0x22, 0x33);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.HL = hl;
                cpu.State.A = a;
                cpu.State.PC = 0x0100;

                TestHelper.AdvanceTicks(cpu, tStates - 1);
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: expectedR);
                Assert.Equal(expectedBC, cpu.State.BC);
                Assert.Equal(expectedHL, cpu.State.HL);
            }

            [Theory]
            [InlineData(Register16.IX, 0x1234)] // EX (SP), IX
            [InlineData(Register16.IX, 0xffff)]
            [InlineData(Register16.IY, 0x1234)] // EX (SP), IY
            [InlineData(Register16.IY, 0xffff)]
            public void ExchangeIndirectSpIndex_CompletesInTwentyThreeTStates_AndAdvancesPcAndR(
                Register16 register,
                ushort address
            )
            {
                var prefix = (byte)(register == Register16.IX ? 0xdd : 0xfd);

                var bus = new TestBus();
                bus.LoadAt(0x0100, prefix, 0xe3);
                bus.LoadAt(address, 0xff, 0xee);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0xfedc;
                cpu.State.IX = 0xba98;
                cpu.State.IY = 0x7654;
                cpu.State.PC = 0x0100;
                cpu.State.SP = address;
                cpu.State.WZ = 0x5a5a;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(0xfedc, cpu.State.HL);
                Assert.Equal(0xba98, cpu.State.IX);
                Assert.Equal(0x7654, cpu.State.IY);
                Assert.Equal(address, cpu.State.SP);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte(address));
                Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(0xba98, cpu.State.IX);
                    Assert.Equal(0x7654, cpu.State.IY);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(0xba98, cpu.State.IX);
                    Assert.Equal(0x7654, cpu.State.IY);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 11～14 Tステート目：スタックから下位アドレスの取得が完了し、次のMemoryReadへ遷移
                for (var t = 11; t <= 14; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 4, pc: 0x0102, r: 0x02);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(0xba98, cpu.State.IX);
                    Assert.Equal(0x7654, cpu.State.IY);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0x5aff, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 15～17 Tステート目：スタックから上位アドレスの取得が完了し、MemoryWriteへ遷移
                for (var t = 15; t <= 17; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 15, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(0xba98, cpu.State.IX);
                    Assert.Equal(0x7654, cpu.State.IY);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0xeeff, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 18～22 Tステート目：スタックに上位アドレスの書き込みが完了し、次のMemoryWriteへ遷移
                for (var t = 18; t <= 22; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 18, 5, pc: 0x0102, r: 0x02);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(0xba98, cpu.State.IX);
                    Assert.Equal(0x7654, cpu.State.IY);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0xeeff, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(register == Register16.IX ? 0xba : 0x76, bus.ReadByte((ushort)(address + 1)));
                }

                // 23 Tステート目：スタックに下位データの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                Assert.Equal(0xfedc, cpu.State.HL);
                Assert.Equal(register == Register16.IX ? 0xeeff : 0xba98, cpu.State.IX);
                Assert.Equal(register == Register16.IY ? 0xeeff : 0x7654, cpu.State.IY);
                Assert.Equal(address, cpu.State.SP);
                Assert.Equal(0xeeff, cpu.State.WZ);
                Assert.Equal(register == Register16.IX ? 0x98 : 0x54, bus.ReadByte(address));
                Assert.Equal(register == Register16.IX ? 0xba : 0x76, bus.ReadByte((ushort)(address + 1)));
            }
        }
    }
}
