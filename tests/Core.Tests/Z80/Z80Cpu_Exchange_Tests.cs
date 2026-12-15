using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Exchange_Tests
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
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.AF);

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
                    Assert.Equal(0x1234, cpu.State.BC);
                    Assert.Equal(0x5678, cpu.State.DE);
                    Assert.Equal(0x9abc, cpu.State.HL);
                    Assert.Equal(0xdef0, cpu.State.AF);
                }

                // 4 Tステート目：レジスタの交換が完了し、PCが進んで次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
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
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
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
                    cpu.Tick();

                    Assert.Equal(0x0000, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - t, cpu.State.RemainingTStates);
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
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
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
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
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
                    cpu.Tick();

                    Assert.Equal(0x0000, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - t, cpu.State.RemainingTStates);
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
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(0xfedc, cpu.State.BC);
                Assert.Equal(0xba98, cpu.State.DE);
                Assert.Equal(0x7654, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.AF);
                Assert.Equal(0x1234, cpu.State.AltBC);
                Assert.Equal(0x5678, cpu.State.AltDE);
                Assert.Equal(0x9abc, cpu.State.AltHL);
                Assert.Equal(0x3210, cpu.State.AltAF);
            }
        }
    }
}
