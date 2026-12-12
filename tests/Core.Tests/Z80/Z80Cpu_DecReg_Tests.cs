using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_DecReg_Tests
        {
            public static TheoryData<byte, Register8> DecRegCases
            {
                get
                {
                    var data = new TheoryData<byte, Register8>();

                    foreach (var register in Enum.GetValues<Register8>())
                    {
                        var opCode = (byte)(0x05 | (byte)register << 3);
                        data.Add(opCode, register);
                    }

                    return data;
                }
            }

            [Theory]
            [MemberData(nameof(DecRegCases))]
            public void DecReg_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 register
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode); // DEC r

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

                // 4 Tステート目：レジスタのデクリメントが完了し、PCが進んで次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(register == Register8.B ? 0x10 : 0x11, cpu.State.B);
                Assert.Equal(register == Register8.C ? 0x21 : 0x22, cpu.State.C);
                Assert.Equal(register == Register8.D ? 0x32 : 0x33, cpu.State.D);
                Assert.Equal(register == Register8.E ? 0x43 : 0x44, cpu.State.E);
                Assert.Equal(register == Register8.H ? 0x54 : 0x55, cpu.State.H);
                Assert.Equal(register == Register8.L ? 0x65 : 0x66, cpu.State.L);
                Assert.Equal(register == Register8.A ? 0x76 : 0x77, cpu.State.A);
            }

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
            public void DecReg_SetsFlags(byte value, byte flags, byte expected)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x05); // DEC B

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
