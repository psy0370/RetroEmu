using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Common_Tests
        {
            [Fact]
            public void CbPrefix_ResetsTableReference()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, 0x00, 0x3c); // RLC B + INC A

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.A = 0x00;

                TestHelper.AdvanceTicks(cpu, 12);

                Assert.Equal(0x01, cpu.State.A);
            }

            public static TheoryData<byte[], int, Action<Z80Cpu>?> DoesNotModifyFlagsCases =>
                new()
                {
                    { new byte[] { 0x00 }, 4, null }, // NOP
                    { new byte[] { 0xcb, 0xc0 }, 8, null }, // SET 0, B
                    { new byte[] { 0xcb, 0xc1 }, 8, null }, // SET 0, C
                    { new byte[] { 0xcb, 0xc2 }, 8, null }, // SET 0, D
                    { new byte[] { 0xcb, 0xc3 }, 8, null }, // SET 0, E
                    { new byte[] { 0xcb, 0xc4 }, 8, null }, // SET 0, H
                    { new byte[] { 0xcb, 0xc5 }, 8, null }, // SET 0, L
                    { new byte[] { 0xcb, 0xc6 }, 15, c => c.State.HL = 0x0100 }, // SET 0, (HL)
                    { new byte[] { 0xcb, 0xc7 }, 8, null }, // SET 0, A
                    { new byte[] { 0xcb, 0x80 }, 8, null }, // RES 0, B
                    { new byte[] { 0xcb, 0x81 }, 8, null }, // RES 0, C
                    { new byte[] { 0xcb, 0x82 }, 8, null }, // RES 0, D
                    { new byte[] { 0xcb, 0x83 }, 8, null }, // RES 0, E
                    { new byte[] { 0xcb, 0x84 }, 8, null }, // RES 0, H
                    { new byte[] { 0xcb, 0x85 }, 8, null }, // RES 0, L
                    { new byte[] { 0xcb, 0x86 }, 15, c => c.State.HL = 0x0100 }, // RES 0, (HL)
                    { new byte[] { 0xcb, 0x87 }, 8, null }, // RES 0, A
                };

            [Theory]
            [MemberData(nameof(DoesNotModifyFlagsCases))]
            public void Instruction_DoesNotModifyFlags(byte[] code, int tStates, Action<Z80Cpu>? initialize = null)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, code);

                var cpu = new Z80Cpu(bus, bus);
                initialize?.Invoke(cpu);

                for (var i = 0; i <= 255; i++)
                {
                    cpu.Reset();
                    cpu.State.F = (byte)i;

                    TestHelper.AdvanceTicks(cpu, tStates);
                    Assert.Equal(i, cpu.State.F);
                }
            }
        }
    }
}
