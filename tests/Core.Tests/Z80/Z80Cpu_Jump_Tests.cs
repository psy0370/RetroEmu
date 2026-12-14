using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Jump_Tests
        {
            public static TheoryData<byte, ushort, byte, ushort> JumpCases =>
                new()
                {
                    { 0xc3, 0x1234, 0x00, 0x1234 }, // JP nn
                    { 0xc3, 0x1234, 0xff, 0x1234 },
                    { 0xc2, 0x1234, 0x00, 0x1234 }, // JP NZ, nn
                    { 0xc2, 0x1234, 0x40, 0x0003 },
                    { 0xca, 0x1234, 0x00, 0x0003 }, // JP Z, nn
                    { 0xca, 0x1234, 0x40, 0x1234 },
                    { 0xd2, 0x1234, 0x00, 0x1234 }, // JP NC, nn
                    { 0xd2, 0x1234, 0x01, 0x0003 },
                    { 0xda, 0x1234, 0x00, 0x0003 }, // JP C, nn
                    { 0xda, 0x1234, 0x01, 0x1234 },
                    { 0xe2, 0x1234, 0x00, 0x1234 }, // JP PO, nn
                    { 0xe2, 0x1234, 0x04, 0x0003 },
                    { 0xea, 0x1234, 0x00, 0x0003 }, // JP PE, nn
                    { 0xea, 0x1234, 0x04, 0x1234 },
                    { 0xf2, 0x1234, 0x00, 0x1234 }, // JP P, nn
                    { 0xf2, 0x1234, 0x80, 0x0003 },
                    { 0xfa, 0x1234, 0x00, 0x0003 }, // JP N, nn
                    { 0xfa, 0x1234, 0x80, 0x1234 },
                };

            [Theory]
            [MemberData(nameof(JumpCases))]
            public void Jump_CompletesInTenTStates_AndAdvancesPcAndR(
                byte opCode,
                ushort jumpAddress,
                byte flags,
                ushort expectedAddress
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode, (byte)jumpAddress, (byte)(jumpAddress >> 8));

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.F = flags;
                cpu.Reset();

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);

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
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                    Assert.Equal(t - 4, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 4), cpu.State.RemainingTStates);
                }

                // 7～9 Tステート目：下位レジスタの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0002, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                    Assert.Equal(t - 7, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 7), cpu.State.RemainingTStates);
                }

                // 10 Tステート目：上位レジスタの取得とPCの代入が完了し、次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(expectedAddress, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
            }
        }
    }
}
