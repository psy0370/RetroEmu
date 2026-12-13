using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_IncDecReg_Tests
        {
            public static TheoryData<byte, byte[]> IncDecRegCases =>
                new()
                {
                    { 0x04, [0x12, 0x23, 0x34, 0x45, 0x56, 0x67, 0x78] }, // INC r
                    { 0x05, [0x10, 0x21, 0x32, 0x43, 0x54, 0x65, 0x76] }, // DEC r
                };

            [Theory]
            [MemberData(nameof(IncDecRegCases))]
            public void IncDecReg_UpdatesTargetRegister_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opBase,
                byte[] expected
            )
            {
                foreach (var (i, register) in Enum.GetValues<Register8>().Index())
                {
                    var bus = new TestBus();
                    bus.LoadAt(0x0000, (byte)(opBase | (byte)register << 3));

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

                    // 4 Tステート目：レジスタの増減が完了し、PCが進んで次のOpCodeFetchへ遷移
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(0, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4, cpu.State.RemainingTStates);
                    Assert.Equal(register == Register8.B ? expected[i] : 0x11, cpu.State.B);
                    Assert.Equal(register == Register8.C ? expected[i] : 0x22, cpu.State.C);
                    Assert.Equal(register == Register8.D ? expected[i] : 0x33, cpu.State.D);
                    Assert.Equal(register == Register8.E ? expected[i] : 0x44, cpu.State.E);
                    Assert.Equal(register == Register8.H ? expected[i] : 0x55, cpu.State.H);
                    Assert.Equal(register == Register8.L ? expected[i] : 0x66, cpu.State.L);
                    Assert.Equal(register == Register8.A ? expected[i] : 0x77, cpu.State.A);
                }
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
            public void IncReg_SetsFlags(byte value, byte flags, byte expected) =>
                IncDecReg_SetsFlags(0x04, value, flags, expected);

            public static TheoryData<byte, byte, byte> DecRegFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0xba },
                    { 0x00, 0xff, 0xbb },
                    { 0x01, 0x00, 0x42 },
                    { 0x01, 0xff, 0x43 },
                    { 0x09, 0x00, 0x0a },
                    { 0x0f, 0xff, 0x0b },
                    { 0x10, 0x00, 0x1a },
                    { 0x10, 0xff, 0x1b },
                    { 0x20, 0x00, 0x1a },
                    { 0x29, 0xff, 0x2b },
                    { 0x40, 0x00, 0x3a },
                    { 0x80, 0x00, 0x3e },
                    { 0x80, 0xff, 0x3f },
                    { 0x81, 0x00, 0x82 },
                    { 0xff, 0xff, 0xab },
                };

            [Theory]
            [MemberData(nameof(DecRegFlagsCases))]
            public void DecReg_SetsFlags(byte value, byte flags, byte expected) =>
                IncDecReg_SetsFlags(0x05, value, flags, expected);

            private static void IncDecReg_SetsFlags(
                byte opCode,
                byte value,
                byte flags,
                byte expected
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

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
