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
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.AF = 0xdef0;
                cpu.Reset();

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
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.AF = 0xdef0;
                cpu.State.AltBC = 0xfedc;
                cpu.State.AltDE = 0xba98;
                cpu.State.AltHL = 0x7654;
                cpu.State.AltAF = 0x3210;
                cpu.Reset();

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
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.AF = 0xdef0;
                cpu.State.AltBC = 0xfedc;
                cpu.State.AltDE = 0xba98;
                cpu.State.AltHL = 0x7654;
                cpu.State.AltAF = 0x3210;
                cpu.Reset();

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

            public static TheoryData<ushort, byte> ExchangeIndirectSpHlCases =>
                new() { { 0x1234, 0x00 }, { 0xffff, 0xff } };

            [Theory]
            [MemberData(nameof(ExchangeIndirectSpHlCases))]
            public void ExchangeIndirectSpHl_CompletesInNineteenTStates_AndAdvancesPcAndR(ushort address, byte flags)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xe3); // EX (SP), HL
                bus.LoadAt(address, 0xff, 0xee);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.HL = 0xfedc;
                cpu.State.SP = address;
                cpu.State.F = flags;
                cpu.State.WZ = 0x5a5a;
                cpu.Reset();
                cpu.State.PC = 0x0100;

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
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xeeff, cpu.State.WZ);
                Assert.Equal(0xdc, bus.ReadByte(address));
                Assert.Equal(0xfe, bus.ReadByte((ushort)(address + 1)));
            }
        }
    }
}
