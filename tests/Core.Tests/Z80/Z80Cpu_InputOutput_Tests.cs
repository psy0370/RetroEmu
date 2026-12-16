using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_InputOutput_Tests
        {
            public static TheoryData<byte, byte, byte, ushort, ushort> InADirectCases =>
                new()
                {
                    { 0x12, 0x00, 0x34, 0x1234, 0x1235 },
                    { 0x12, 0x00, 0xff, 0x12ff, 0x1300 },
                    { 0xff, 0xff, 0xff, 0xffff, 0x0000 },
                };

            [Theory]
            [MemberData(nameof(InADirectCases))]
            public void InADirect_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte value,
                byte flags,
                byte port,
                ushort expectedPort,
                ushort expectedWz
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xdb, port); // IN A, (n)
                bus.WriteIo(expectedPort, 0x5a);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.A = value;
                cpu.State.F = flags;
                cpu.State.WZ = 0x5a5a;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(value, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                }

                // 4〜6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                }

                // 7〜10 Tステート目：ポート番号の取得が完了し、PCが進んでIOReadへ遷移
                for (var t = 7; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IORead, t - 7, 4, pc: 0x0002, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(value, cpu.State.W);
                    Assert.Equal(port, cpu.State.Z);
                }

                // 11 Tステート目：演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x01);
                Assert.Equal(0x5a, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(expectedWz, cpu.State.WZ);
            }

            public static TheoryData<byte, byte, byte, ushort, ushort> OutDirectACases =>
                new()
                {
                    { 0x12, 0x00, 0x34, 0x1234, 0x1235 },
                    { 0x12, 0x00, 0xff, 0x12ff, 0x1200 },
                    { 0xff, 0xff, 0xff, 0xffff, 0xff00 },
                };

            [Theory]
            [MemberData(nameof(OutDirectACases))]
            public void OutDirectA_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte value,
                byte flags,
                byte port,
                ushort expectedPort,
                ushort expectedWz
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xd3, port); // OUT (n), A
                bus.WriteIo(expectedPort, 0x5a);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.A = value;
                cpu.State.F = flags;
                cpu.State.WZ = 0x5a5a;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(value, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                }

                // 4〜6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                }

                // 7〜10 Tステート目：ポート番号の取得が完了し、PCが進んでIOWriteへ遷移
                for (var t = 7; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IOWrite, t - 7, 4, pc: 0x0002, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(value, cpu.State.W);
                    Assert.Equal(port, cpu.State.Z);
                    Assert.Equal(0x5a, bus.ReadIo(expectedPort));
                }

                // 11 Tステート目：演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x01);
                Assert.Equal(value, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(expectedWz, cpu.State.WZ);
                Assert.Equal(value, bus.ReadIo(expectedPort));
            }
        }
    }
}
