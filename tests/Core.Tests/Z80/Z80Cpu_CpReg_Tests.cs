using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_CpReg_Tests
        {
            public static TheoryData<byte, Register8> CpRegCases
            {
                get
                {
                    var data = new TheoryData<byte, Register8>();

                    foreach (var register in Enum.GetValues<Register8>())
                    {
                        var opCode = (byte)(0xb8 | (byte)register);
                        data.Add(opCode, register);
                    }

                    return data;
                }
            }

            [Theory]
            [MemberData(nameof(CpRegCases))]
            public void CpReg_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 srcReg
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode); // CP r

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = (byte)(srcReg == Register8.B ? 0x77 : 0x11);
                cpu.State.C = (byte)(srcReg == Register8.C ? 0x77 : 0x22);
                cpu.State.D = (byte)(srcReg == Register8.D ? 0x77 : 0x33);
                cpu.State.E = (byte)(srcReg == Register8.E ? 0x77 : 0x44);
                cpu.State.H = (byte)(srcReg == Register8.H ? 0x77 : 0x55);
                cpu.State.L = (byte)(srcReg == Register8.L ? 0x77 : 0x66);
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
                Assert.Equal(srcReg == Register8.B ? 0x77 : 0x11, cpu.State.B);
                Assert.Equal(srcReg == Register8.C ? 0x77 : 0x22, cpu.State.C);
                Assert.Equal(srcReg == Register8.D ? 0x77 : 0x33, cpu.State.D);
                Assert.Equal(srcReg == Register8.E ? 0x77 : 0x44, cpu.State.E);
                Assert.Equal(srcReg == Register8.H ? 0x77 : 0x55, cpu.State.H);
                Assert.Equal(srcReg == Register8.L ? 0x77 : 0x66, cpu.State.L);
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
                    Assert.Equal(srcReg == Register8.B ? 0x77 : 0x11, cpu.State.B);
                    Assert.Equal(srcReg == Register8.C ? 0x77 : 0x22, cpu.State.C);
                    Assert.Equal(srcReg == Register8.D ? 0x77 : 0x33, cpu.State.D);
                    Assert.Equal(srcReg == Register8.E ? 0x77 : 0x44, cpu.State.E);
                    Assert.Equal(srcReg == Register8.H ? 0x77 : 0x55, cpu.State.H);
                    Assert.Equal(srcReg == Register8.L ? 0x77 : 0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                }

                // 4 Tステート目：レジスタの比較が完了し、PCが進んで次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(srcReg == Register8.B ? 0x77 : 0x11, cpu.State.B);
                Assert.Equal(srcReg == Register8.C ? 0x77 : 0x22, cpu.State.C);
                Assert.Equal(srcReg == Register8.D ? 0x77 : 0x33, cpu.State.D);
                Assert.Equal(srcReg == Register8.E ? 0x77 : 0x44, cpu.State.E);
                Assert.Equal(srcReg == Register8.H ? 0x77 : 0x55, cpu.State.H);
                Assert.Equal(srcReg == Register8.L ? 0x77 : 0x66, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);
                Assert.True(cpu.State.Zero);
            }

            public static TheoryData<byte, byte, byte, byte> CpRegFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0xff, 0x42 },
                    { 0x00, 0x28, 0x00, 0xbb },
                    { 0x00, 0x28, 0xff, 0xbb },
                    { 0x28, 0x28, 0xff, 0x6a },
                    { 0x28, 0x00, 0xff, 0x02 },
                    { 0x10, 0x01, 0x00, 0x12 },
                    { 0x7f, 0xff, 0x00, 0xaf },
                    { 0x80, 0x01, 0x00, 0x16 },
                };

            [Theory]
            [MemberData(nameof(CpRegFlagsCases))]
            public void CpReg_SetsFlags(byte a, byte value, byte flags, byte expected)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xb8); // CP B

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = value;
                cpu.State.A = a;
                cpu.State.F = flags;
                cpu.Reset();

                for (var i = 0; i < 4; i++)
                {
                    cpu.Tick();
                }

                Assert.Equal(a, cpu.State.A);
                Assert.Equal(expected, cpu.State.F);
            }
        }
    }
}
