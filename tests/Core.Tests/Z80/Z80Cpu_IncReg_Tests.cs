using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_IncReg_Tests
        {
            public static TheoryData<byte, Register8> IncRegCases
            {
                get
                {
                    var data = new TheoryData<byte, Register8>();

                    foreach (var register in Enum.GetValues<Register8>())
                    {
                        var opCode = (byte)(0x04 | (byte)register << 3);
                        data.Add(opCode, register);
                    }

                    return data;
                }
            }

            [Theory]
            [MemberData(nameof(IncRegCases))]
            public void IncReg_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 register
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode); // INC r

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x55;
                cpu.State.L = 0x66;
                cpu.State.A = 0x77;
                cpu.Reset();

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);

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
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                }

                // 4 Tステート目：レジスタのインクリメントが完了し、PCが進んで次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(register == Register8.B ? 0x12 : 0x11, cpu.State.B);
                Assert.Equal(register == Register8.C ? 0x23 : 0x22, cpu.State.C);
                Assert.Equal(register == Register8.D ? 0x34 : 0x33, cpu.State.D);
                Assert.Equal(register == Register8.E ? 0x45 : 0x44, cpu.State.E);
                Assert.Equal(register == Register8.H ? 0x56 : 0x55, cpu.State.H);
                Assert.Equal(register == Register8.L ? 0x67 : 0x66, cpu.State.L);
                Assert.Equal(register == Register8.A ? 0x78 : 0x77, cpu.State.A);
            }

            public static TheoryData<byte, byte, byte> IncRegFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00 },
                    { 0x00, 0xff, 0x01 },
                    { 0x07, 0x00, 0x08 },
                    { 0x0e, 0xff, 0x09 },
                    { 0x0f, 0x00, 0x10 },
                    { 0x0f, 0xff, 0x11 },
                    { 0x1f, 0x00, 0x30 },
                    { 0x27, 0xff, 0x29 },
                    { 0x3f, 0x00, 0x10 },
                    { 0x7e, 0xff, 0x29 },
                    { 0x7f, 0x00, 0x94 },
                    { 0x7f, 0xff, 0x95 },
                    { 0x80, 0x00, 0x80 },
                    { 0xfe, 0xff, 0xa9 },
                    { 0xff, 0x00, 0x50 },
                    { 0xff, 0xff, 0x51 },
                };

            [Theory]
            [MemberData(nameof(IncRegFlagsCases))]
            public void IncReg_SetsFlags(byte value, byte flags, byte expected)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x04); // INC B

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = value;
                cpu.State.F = flags;
                cpu.Reset();

                for (var i = 0; i < 4; i++)
                {
                    cpu.Tick();
                }

                Assert.Equal(expected, cpu.State.F);
            }
        }
    }
}
