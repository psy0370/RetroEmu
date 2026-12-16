using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_RotateShift_Tests
        {
            public static TheoryData<byte, byte, byte, byte, byte> RotateRegCases =>
                new()
                {
                    { 0x07, 0x00, 0xff, 0x00, 0xc4 }, // RLCA
                    { 0x07, 0x55, 0x00, 0xaa, 0x28 },
                    { 0x07, 0x80, 0x00, 0x01, 0x01 },
                    { 0x07, 0xaa, 0xff, 0x55, 0xc5 },
                    { 0x17, 0x00, 0xff, 0x01, 0xc4 }, // RLA
                    { 0x17, 0x55, 0x00, 0xaa, 0x28 },
                    { 0x17, 0x80, 0x00, 0x00, 0x01 },
                    { 0x17, 0xaa, 0xff, 0x55, 0xc5 },
                    { 0x0f, 0x00, 0xff, 0x00, 0xc4 }, // RRCA
                    { 0x0f, 0x01, 0x00, 0x80, 0x01 },
                    { 0x0f, 0x55, 0xff, 0xaa, 0xed },
                    { 0x0f, 0xaa, 0x00, 0x55, 0x00 },
                    { 0x1f, 0x00, 0xff, 0x80, 0xc4 }, // RRA
                    { 0x1f, 0x01, 0x00, 0x00, 0x01 },
                    { 0x1f, 0x55, 0xff, 0xaa, 0xed },
                    { 0x1f, 0xaa, 0x00, 0x55, 0x00 },
                };

            [Theory]
            [MemberData(nameof(RotateRegCases))]
            public void RotateReg_CompletesInFourTStates_AndAdvancesPcAndR(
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
        }
    }
}
