using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_GeneralPurposeArithmetic_Tests
        {
            public static TheoryData<byte, byte, byte, byte, byte> AccumulatorOpCases =>
                new()
                {
                    { 0x2f, 0x00, 0x00, 0xff, 0x3a }, // CPL
                    { 0x2f, 0x00, 0xff, 0xff, 0xff },
                    { 0x2f, 0xff, 0x00, 0x00, 0x12 },
                    { 0x2f, 0xff, 0xff, 0x00, 0xd7 },
                    { 0x3f, 0x00, 0x00, 0x00, 0x01 }, // CCF
                    { 0x3f, 0x00, 0xff, 0x00, 0xd4 },
                    { 0x3f, 0xff, 0x00, 0xff, 0x29 },
                    { 0x3f, 0xff, 0xff, 0xff, 0xfc },
                    { 0x37, 0x00, 0x00, 0x00, 0x01 }, // SCF
                    { 0x37, 0x00, 0xff, 0x00, 0xc5 },
                    { 0x37, 0xff, 0x00, 0xff, 0x29 },
                    { 0x37, 0xff, 0xff, 0xff, 0xed },
                };

            [Theory]
            [MemberData(nameof(AccumulatorOpCases))]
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
                cpu.State.A = value;
                cpu.State.F = flags;
                cpu.Reset();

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

            public static TheoryData<byte[], byte, byte, byte, byte> DaaCases =>
                new()
                {
                    { [0x3e, 0x15, 0xc6, 0x27], 0x3c, 0x28, 0x42, 0x14 },
                    { [0x3e, 0x99, 0xc6, 0x01], 0x9a, 0x88, 0x00, 0x55 },
                    { [0x3e, 0x12, 0xc6, 0x34], 0x46, 0x00, 0x46, 0x00 },
                    { [0x3e, 0x09, 0xc6, 0x08], 0x11, 0x10, 0x17, 0x04 },
                    { [0x3e, 0x90, 0xc6, 0x10], 0xa0, 0xa0, 0x00, 0x45 },
                    { [0x3e, 0x90, 0xc6, 0x80], 0x10, 0x05, 0x70, 0x21 },
                    { [0x3e, 0x90, 0xc6, 0x09], 0x99, 0x88, 0x99, 0x8c },
                    { [0x3e, 0x42, 0xd6, 0x15], 0x2d, 0x3a, 0x27, 0x26 },
                    { [0x3e, 0x10, 0xd6, 0x20], 0xf0, 0xa3, 0x90, 0x87 },
                    { [0x3e, 0x00, 0xd6, 0x01], 0xff, 0xbb, 0x99, 0x8f },
                    { [0x3e, 0x10, 0xd6, 0x09], 0x07, 0x12, 0x01, 0x02 },
                    { [0x3e, 0x10, 0xd6, 0x0f], 0x01, 0x12, 0xfb, 0xba },
                };

            [Theory]
            [MemberData(nameof(DaaCases))]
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
                } while (cpu.State.MachineCycle != MachineCycleKind.OpCodeFetch || cpu.State.PC < preProcess.Length);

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

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                }

                // 4 Tステート目：完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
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

            public static TheoryData<bool, bool, byte> DiEiCases =>
                new()
                {
                    { false, false, 0x00 },
                    { false, true, 0xff },
                    { true, false, 0x00 },
                    { true, true, 0xff },
                };

            [Theory]
            [MemberData(nameof(DiEiCases))]
            public void Di_CompletesInFourTStates_AndAdvancesPcAndR(bool iff1, bool iff2, byte flags)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xf3); // DI

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.F = flags;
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
                Assert.Equal(flags, cpu.State.F);
            }

            [Theory]
            [MemberData(nameof(DiEiCases))]
            public void Ei_CompletesInFourTStates_AndAdvancesPcAndR(bool iff1, bool iff2, byte flags)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xfb); // EI

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.F = flags;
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
                Assert.Equal(flags, cpu.State.F);
            }
        }
    }
}
