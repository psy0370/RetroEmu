using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_GeneralPurposeArithmetic_Tests
        {
            [Theory]
            [InlineData(0x2f, 0x00, 0x00, 0xff, 0x3a)] // CPL
            [InlineData(0x2f, 0x00, 0xff, 0xff, 0xff)]
            [InlineData(0x2f, 0xff, 0x00, 0x00, 0x12)]
            [InlineData(0x2f, 0xff, 0xff, 0x00, 0xd7)]
            [InlineData(0x3f, 0x00, 0x00, 0x00, 0x01)] // CCF
            [InlineData(0x3f, 0x00, 0xff, 0x00, 0xd4)]
            [InlineData(0x3f, 0xff, 0x00, 0xff, 0x29)]
            [InlineData(0x3f, 0xff, 0xff, 0xff, 0xfc)]
            [InlineData(0x37, 0x00, 0x00, 0x00, 0x01)] // SCF
            [InlineData(0x37, 0x00, 0xff, 0x00, 0xc5)]
            [InlineData(0x37, 0xff, 0x00, 0xff, 0x29)]
            [InlineData(0x37, 0xff, 0xff, 0xff, 0xed)]
            public void AccumulatorOp_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                byte value,
                byte flags,
                byte expectedValue,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.A = value;
                cpu.State.F = flags;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(value, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                }

                // 4 Tステート目：演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(expectedValue, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
            }

            [Theory]
            [InlineData(new byte[] { 0x3e, 0x15, 0xc6, 0x27 }, 0x3c, 0x28, 0x42, 0x14)]
            [InlineData(new byte[] { 0x3e, 0x99, 0xc6, 0x01 }, 0x9a, 0x88, 0x00, 0x55)]
            [InlineData(new byte[] { 0x3e, 0x12, 0xc6, 0x34 }, 0x46, 0x00, 0x46, 0x00)]
            [InlineData(new byte[] { 0x3e, 0x09, 0xc6, 0x08 }, 0x11, 0x10, 0x17, 0x04)]
            [InlineData(new byte[] { 0x3e, 0x90, 0xc6, 0x10 }, 0xa0, 0xa0, 0x00, 0x45)]
            [InlineData(new byte[] { 0x3e, 0x90, 0xc6, 0x80 }, 0x10, 0x05, 0x70, 0x21)]
            [InlineData(new byte[] { 0x3e, 0x90, 0xc6, 0x09 }, 0x99, 0x88, 0x99, 0x8c)]
            [InlineData(new byte[] { 0x3e, 0x42, 0xd6, 0x15 }, 0x2d, 0x3a, 0x27, 0x26)]
            [InlineData(new byte[] { 0x3e, 0x10, 0xd6, 0x20 }, 0xf0, 0xa3, 0x90, 0x87)]
            [InlineData(new byte[] { 0x3e, 0x00, 0xd6, 0x01 }, 0xff, 0xbb, 0x99, 0x8f)]
            [InlineData(new byte[] { 0x3e, 0x10, 0xd6, 0x09 }, 0x07, 0x12, 0x01, 0x02)]
            [InlineData(new byte[] { 0x3e, 0x10, 0xd6, 0x0f }, 0x01, 0x12, 0xfb, 0xba)]
            public void Daa_CompletesInFourTStates_AndAdvancesPcAndR(
                byte[] preProcess,
                byte value,
                byte flags,
                byte expectedValue,
                byte expectedFlags
            )
            {
                var expectedR = (byte)0x02; // 命令数2固定のため
                var daaAddress = (ushort)preProcess.Length;

                var bus = new TestBus();

                bus.LoadAt(0x0000, preProcess);
                bus.LoadAt(daaAddress, 0x27); // DAA

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();

                // プリプロセスを実行
                do
                {
                    cpu.Tick();
                }
                while (cpu.State.MachineCycle != MachineCycleKind.OpCodeFetch || cpu.State.PC < preProcess.Length);

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: daaAddress, r: expectedR);
                Assert.Equal(value, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(
                        cpu,
                        MachineCycleKind.OpCodeFetch,
                        t,
                        4,
                        pc: daaAddress,
                        r: (byte)(expectedR + 1)
                    );
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                }

                // 4 Tステート目：BCD変換が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(
                    cpu,
                    MachineCycleKind.OpCodeFetch,
                    0,
                    4,
                    pc: (ushort)(daaAddress + 1),
                    r: (byte)(expectedR + 1)
                );
                Assert.Equal(expectedValue, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
            }

            [Fact]
            public void Nop_CompletesInFourTStates_AndAdvancesPcAndR()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x00); // NOP

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.AF = 0xdef0;
                cpu.State.AltBC = 0xfedc;
                cpu.State.AltDE = 0xfedc;
                cpu.State.AltHL = 0xfedc;
                cpu.State.AltAF = 0xfedc;
                cpu.State.IX = 0x1122;
                cpu.State.IY = 0x3344;
                cpu.State.SP = 0x5566;
                cpu.State.WZ = 0x7788;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                }

                // 4 Tステート目：完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.AF);
                Assert.Equal(0xfedc, cpu.State.AltBC);
                Assert.Equal(0xfedc, cpu.State.AltDE);
                Assert.Equal(0xfedc, cpu.State.AltHL);
                Assert.Equal(0xfedc, cpu.State.AltAF);
                Assert.Equal(0x1122, cpu.State.IX);
                Assert.Equal(0x3344, cpu.State.IY);
                Assert.Equal(0x5566, cpu.State.SP);
                Assert.Equal(0x7788, cpu.State.WZ);
            }

            [Fact]
            public void Halt_CompletesInFourTStates_AndAdvancesPcAndR()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x76, 0x3c); // HALT + INC A

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.A = 0x01;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.False(cpu.State.Halted);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                }

                // 4 Tステート目：完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.True(cpu.State.Halted);

                // 10回ループを回して、PCが一定で INC A が実行されないこと
                var r = (byte)0x01;
                for (var i = 0; i < 10; i++)
                {
                    // 1 Tステート目：完了しない
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: r++);
                    Assert.Equal(0x01, cpu.State.A);

                    // 2〜3 Tステート目：Rが進む
                    for (var t = 2; t <= 3; t++)
                    {
                        TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0001, r: r);
                    }

                    // 4 Tステート目：完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: r);
                    Assert.Equal(0x01, cpu.State.A);
                }

                // CPUリセットでPCと停止フラグが初期化される
                cpu.Reset();
                Assert.Equal(0x0000, cpu.State.PC);
                Assert.False(cpu.State.Halted);

                // 4 Tステート経過でPCが進む
                TestHelper.AdvanceTicks(cpu, 4);
                Assert.Equal(0x0001, cpu.State.PC);
            }

            [Theory]
            [InlineData(false, false)]
            [InlineData(false, true)]
            [InlineData(true, false)]
            [InlineData(true, true)]
            public void Di_CompletesInFourTStates_AndAdvancesPcAndR(bool iff1, bool iff2)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xf3); // DI

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.IFF1 = iff1;
                cpu.State.IFF2 = iff2;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                }

                // 4 Tステート目：完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.False(cpu.State.IFF1);
                Assert.False(cpu.State.IFF2);
            }

            [Theory]
            [InlineData(false, false)]
            [InlineData(false, true)]
            [InlineData(true, false)]
            [InlineData(true, true)]
            public void Ei_CompletesInFourTStates_AndAdvancesPcAndR(bool iff1, bool iff2)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xfb); // EI

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.IFF1 = iff1;
                cpu.State.IFF2 = iff2;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                }

                // 4 Tステート目：完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.True(cpu.State.IFF1);
                Assert.True(cpu.State.IFF2);
            }

            [Theory]
            [InlineData(0x44, 0x00, 0x00, 0x00, 0x42)]
            [InlineData(0x44, 0x00, 0xff, 0x00, 0x42)]
            [InlineData(0x44, 0x01, 0x00, 0xff, 0xbb)]
            [InlineData(0x44, 0x01, 0xff, 0xff, 0xbb)]
            [InlineData(0x44, 0x0f, 0x00, 0xf1, 0xb3)]
            [InlineData(0x44, 0x0f, 0xff, 0xf1, 0xb3)]
            [InlineData(0x44, 0x10, 0x00, 0xf0, 0xa3)]
            [InlineData(0x44, 0x10, 0xff, 0xf0, 0xa3)]
            [InlineData(0x44, 0x7f, 0x00, 0x81, 0x93)]
            [InlineData(0x44, 0x7f, 0xff, 0x81, 0x93)]
            [InlineData(0x44, 0x80, 0x00, 0x80, 0x87)]
            [InlineData(0x44, 0x80, 0xff, 0x80, 0x87)]
            [InlineData(0x44, 0x81, 0x00, 0x7f, 0x3b)]
            [InlineData(0x44, 0x81, 0xff, 0x7f, 0x3b)]
            [InlineData(0x44, 0xff, 0x00, 0x01, 0x13)]
            [InlineData(0x44, 0xff, 0xff, 0x01, 0x13)]
            [InlineData(0x4c, 0x00, 0x00, 0x00, 0x42)]
            [InlineData(0x4c, 0x00, 0xff, 0x00, 0x42)]
            [InlineData(0x4c, 0x01, 0x00, 0xff, 0xbb)]
            [InlineData(0x4c, 0x01, 0xff, 0xff, 0xbb)]
            [InlineData(0x4c, 0x0f, 0x00, 0xf1, 0xb3)]
            [InlineData(0x4c, 0x0f, 0xff, 0xf1, 0xb3)]
            [InlineData(0x4c, 0x10, 0x00, 0xf0, 0xa3)]
            [InlineData(0x4c, 0x10, 0xff, 0xf0, 0xa3)]
            [InlineData(0x4c, 0x7f, 0x00, 0x81, 0x93)]
            [InlineData(0x4c, 0x7f, 0xff, 0x81, 0x93)]
            [InlineData(0x4c, 0x80, 0x00, 0x80, 0x87)]
            [InlineData(0x4c, 0x80, 0xff, 0x80, 0x87)]
            [InlineData(0x4c, 0x81, 0x00, 0x7f, 0x3b)]
            [InlineData(0x4c, 0x81, 0xff, 0x7f, 0x3b)]
            [InlineData(0x4c, 0xff, 0x00, 0x01, 0x13)]
            [InlineData(0x4c, 0xff, 0xff, 0x01, 0x13)]
            [InlineData(0x54, 0x00, 0x00, 0x00, 0x42)]
            [InlineData(0x54, 0x00, 0xff, 0x00, 0x42)]
            [InlineData(0x54, 0x01, 0x00, 0xff, 0xbb)]
            [InlineData(0x54, 0x01, 0xff, 0xff, 0xbb)]
            [InlineData(0x54, 0x0f, 0x00, 0xf1, 0xb3)]
            [InlineData(0x54, 0x0f, 0xff, 0xf1, 0xb3)]
            [InlineData(0x54, 0x10, 0x00, 0xf0, 0xa3)]
            [InlineData(0x54, 0x10, 0xff, 0xf0, 0xa3)]
            [InlineData(0x54, 0x7f, 0x00, 0x81, 0x93)]
            [InlineData(0x54, 0x7f, 0xff, 0x81, 0x93)]
            [InlineData(0x54, 0x80, 0x00, 0x80, 0x87)]
            [InlineData(0x54, 0x80, 0xff, 0x80, 0x87)]
            [InlineData(0x54, 0x81, 0x00, 0x7f, 0x3b)]
            [InlineData(0x54, 0x81, 0xff, 0x7f, 0x3b)]
            [InlineData(0x54, 0xff, 0x00, 0x01, 0x13)]
            [InlineData(0x54, 0xff, 0xff, 0x01, 0x13)]
            [InlineData(0x5c, 0x00, 0x00, 0x00, 0x42)]
            [InlineData(0x5c, 0x00, 0xff, 0x00, 0x42)]
            [InlineData(0x5c, 0x01, 0x00, 0xff, 0xbb)]
            [InlineData(0x5c, 0x01, 0xff, 0xff, 0xbb)]
            [InlineData(0x5c, 0x0f, 0x00, 0xf1, 0xb3)]
            [InlineData(0x5c, 0x0f, 0xff, 0xf1, 0xb3)]
            [InlineData(0x5c, 0x10, 0x00, 0xf0, 0xa3)]
            [InlineData(0x5c, 0x10, 0xff, 0xf0, 0xa3)]
            [InlineData(0x5c, 0x7f, 0x00, 0x81, 0x93)]
            [InlineData(0x5c, 0x7f, 0xff, 0x81, 0x93)]
            [InlineData(0x5c, 0x80, 0x00, 0x80, 0x87)]
            [InlineData(0x5c, 0x80, 0xff, 0x80, 0x87)]
            [InlineData(0x5c, 0x81, 0x00, 0x7f, 0x3b)]
            [InlineData(0x5c, 0x81, 0xff, 0x7f, 0x3b)]
            [InlineData(0x5c, 0xff, 0x00, 0x01, 0x13)]
            [InlineData(0x5c, 0xff, 0xff, 0x01, 0x13)]
            [InlineData(0x64, 0x00, 0x00, 0x00, 0x42)]
            [InlineData(0x64, 0x00, 0xff, 0x00, 0x42)]
            [InlineData(0x64, 0x01, 0x00, 0xff, 0xbb)]
            [InlineData(0x64, 0x01, 0xff, 0xff, 0xbb)]
            [InlineData(0x64, 0x0f, 0x00, 0xf1, 0xb3)]
            [InlineData(0x64, 0x0f, 0xff, 0xf1, 0xb3)]
            [InlineData(0x64, 0x10, 0x00, 0xf0, 0xa3)]
            [InlineData(0x64, 0x10, 0xff, 0xf0, 0xa3)]
            [InlineData(0x64, 0x7f, 0x00, 0x81, 0x93)]
            [InlineData(0x64, 0x7f, 0xff, 0x81, 0x93)]
            [InlineData(0x64, 0x80, 0x00, 0x80, 0x87)]
            [InlineData(0x64, 0x80, 0xff, 0x80, 0x87)]
            [InlineData(0x64, 0x81, 0x00, 0x7f, 0x3b)]
            [InlineData(0x64, 0x81, 0xff, 0x7f, 0x3b)]
            [InlineData(0x64, 0xff, 0x00, 0x01, 0x13)]
            [InlineData(0x64, 0xff, 0xff, 0x01, 0x13)]
            [InlineData(0x6c, 0x00, 0x00, 0x00, 0x42)]
            [InlineData(0x6c, 0x00, 0xff, 0x00, 0x42)]
            [InlineData(0x6c, 0x01, 0x00, 0xff, 0xbb)]
            [InlineData(0x6c, 0x01, 0xff, 0xff, 0xbb)]
            [InlineData(0x6c, 0x0f, 0x00, 0xf1, 0xb3)]
            [InlineData(0x6c, 0x0f, 0xff, 0xf1, 0xb3)]
            [InlineData(0x6c, 0x10, 0x00, 0xf0, 0xa3)]
            [InlineData(0x6c, 0x10, 0xff, 0xf0, 0xa3)]
            [InlineData(0x6c, 0x7f, 0x00, 0x81, 0x93)]
            [InlineData(0x6c, 0x7f, 0xff, 0x81, 0x93)]
            [InlineData(0x6c, 0x80, 0x00, 0x80, 0x87)]
            [InlineData(0x6c, 0x80, 0xff, 0x80, 0x87)]
            [InlineData(0x6c, 0x81, 0x00, 0x7f, 0x3b)]
            [InlineData(0x6c, 0x81, 0xff, 0x7f, 0x3b)]
            [InlineData(0x6c, 0xff, 0x00, 0x01, 0x13)]
            [InlineData(0x6c, 0xff, 0xff, 0x01, 0x13)]
            [InlineData(0x74, 0x00, 0x00, 0x00, 0x42)]
            [InlineData(0x74, 0x00, 0xff, 0x00, 0x42)]
            [InlineData(0x74, 0x01, 0x00, 0xff, 0xbb)]
            [InlineData(0x74, 0x01, 0xff, 0xff, 0xbb)]
            [InlineData(0x74, 0x0f, 0x00, 0xf1, 0xb3)]
            [InlineData(0x74, 0x0f, 0xff, 0xf1, 0xb3)]
            [InlineData(0x74, 0x10, 0x00, 0xf0, 0xa3)]
            [InlineData(0x74, 0x10, 0xff, 0xf0, 0xa3)]
            [InlineData(0x74, 0x7f, 0x00, 0x81, 0x93)]
            [InlineData(0x74, 0x7f, 0xff, 0x81, 0x93)]
            [InlineData(0x74, 0x80, 0x00, 0x80, 0x87)]
            [InlineData(0x74, 0x80, 0xff, 0x80, 0x87)]
            [InlineData(0x74, 0x81, 0x00, 0x7f, 0x3b)]
            [InlineData(0x74, 0x81, 0xff, 0x7f, 0x3b)]
            [InlineData(0x74, 0xff, 0x00, 0x01, 0x13)]
            [InlineData(0x74, 0xff, 0xff, 0x01, 0x13)]
            [InlineData(0x7c, 0x00, 0x00, 0x00, 0x42)]
            [InlineData(0x7c, 0x00, 0xff, 0x00, 0x42)]
            [InlineData(0x7c, 0x01, 0x00, 0xff, 0xbb)]
            [InlineData(0x7c, 0x01, 0xff, 0xff, 0xbb)]
            [InlineData(0x7c, 0x0f, 0x00, 0xf1, 0xb3)]
            [InlineData(0x7c, 0x0f, 0xff, 0xf1, 0xb3)]
            [InlineData(0x7c, 0x10, 0x00, 0xf0, 0xa3)]
            [InlineData(0x7c, 0x10, 0xff, 0xf0, 0xa3)]
            [InlineData(0x7c, 0x7f, 0x00, 0x81, 0x93)]
            [InlineData(0x7c, 0x7f, 0xff, 0x81, 0x93)]
            [InlineData(0x7c, 0x80, 0x00, 0x80, 0x87)]
            [InlineData(0x7c, 0x80, 0xff, 0x80, 0x87)]
            [InlineData(0x7c, 0x81, 0x00, 0x7f, 0x3b)]
            [InlineData(0x7c, 0x81, 0xff, 0x7f, 0x3b)]
            [InlineData(0x7c, 0xff, 0x00, 0x01, 0x13)]
            [InlineData(0x7c, 0xff, 0xff, 0x01, 0x13)]
            public void Neg_CompletesInEightTStates_AndAdvancesPcAndR(
                byte opCode,
                byte a,
                byte flags,
                byte expectedA,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xed, opCode); // NEG + NEG*

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x55;
                cpu.State.L = 0x66;
                cpu.State.A = a;
                cpu.State.F = flags;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
                Assert.Equal(a, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                }

                // 8 Tステート目：演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
                Assert.Equal(expectedA, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
            }

            [Theory]
            [InlineData(0x46, InterruptMode.IM0, InterruptMode.IM0)]
            [InlineData(0x46, InterruptMode.IM1, InterruptMode.IM0)]
            [InlineData(0x46, InterruptMode.IM2, InterruptMode.IM0)]
            [InlineData(0x4e, InterruptMode.IM0, InterruptMode.IM0)]
            [InlineData(0x4e, InterruptMode.IM1, InterruptMode.IM0)]
            [InlineData(0x4e, InterruptMode.IM2, InterruptMode.IM0)]
            [InlineData(0x56, InterruptMode.IM0, InterruptMode.IM1)]
            [InlineData(0x56, InterruptMode.IM1, InterruptMode.IM1)]
            [InlineData(0x56, InterruptMode.IM2, InterruptMode.IM1)]
            [InlineData(0x5e, InterruptMode.IM0, InterruptMode.IM2)]
            [InlineData(0x5e, InterruptMode.IM1, InterruptMode.IM2)]
            [InlineData(0x5e, InterruptMode.IM2, InterruptMode.IM2)]
            [InlineData(0x66, InterruptMode.IM0, InterruptMode.IM0)]
            [InlineData(0x66, InterruptMode.IM1, InterruptMode.IM0)]
            [InlineData(0x66, InterruptMode.IM2, InterruptMode.IM0)]
            [InlineData(0x6e, InterruptMode.IM0, InterruptMode.IM0)]
            [InlineData(0x6e, InterruptMode.IM1, InterruptMode.IM0)]
            [InlineData(0x6e, InterruptMode.IM2, InterruptMode.IM0)]
            [InlineData(0x76, InterruptMode.IM0, InterruptMode.IM1)]
            [InlineData(0x76, InterruptMode.IM1, InterruptMode.IM1)]
            [InlineData(0x76, InterruptMode.IM2, InterruptMode.IM1)]
            [InlineData(0x7e, InterruptMode.IM0, InterruptMode.IM2)]
            [InlineData(0x7e, InterruptMode.IM1, InterruptMode.IM2)]
            [InlineData(0x7e, InterruptMode.IM2, InterruptMode.IM2)]
            public void Im_CompletesInEightTStates_AndAdvancesPcAndR(
                byte opCode,
                InterruptMode im,
                InterruptMode expectedIm
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xed, opCode); // IM m + IM m*

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.IM = im;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(im, cpu.State.IM);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(im, cpu.State.IM);
                }

                // 8 Tステート目：割り込みモードの変更が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(expectedIm, cpu.State.IM);
            }
        }
    }
}
