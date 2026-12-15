using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_AluReg_Tests
        {
            public static TheoryData<byte, byte, byte[]> AluRegCases =>
                new()
                {
                    { 0x80, 0x77, [0x88, 0x99, 0xaa, 0xbb, 0xcc, 0xdd, 0xee] }, // ADD A, r
                    { 0x88, 0x77, [0x89, 0x9a, 0xab, 0xbc, 0xcd, 0xde, 0xef] }, // ADC A, r
                    { 0x90, 0x77, [0x66, 0x55, 0x44, 0x33, 0x22, 0x11, 0x00] }, // SUB r
                    { 0x98, 0x77, [0x65, 0x54, 0x43, 0x32, 0x21, 0x10, 0xff] }, // SBC A, r
                    { 0xa0, 0x5a, [0x10, 0x02, 0x12, 0x40, 0x50, 0x42, 0x5a] }, // AND r
                    { 0xb0, 0x5a, [0x5b, 0x7a, 0x7b, 0x5e, 0x5f, 0x7e, 0x5a] }, // OR r
                    { 0xa8, 0x5a, [0x4b, 0x78, 0x69, 0x1e, 0x0f, 0x3c, 0x00] }, // XOR r
                };

            [Theory]
            [MemberData(nameof(AluRegCases))]
            public void AluReg_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opBase,
                byte a,
                byte[] expected
            )
            {
                foreach (var (i, register) in Enum.GetValues<Register8>().Index())
                {
                    var bus = new TestBus();
                    bus.LoadAt(0x0000, (byte)(opBase | (byte)register));

                    var cpu = new Z80Cpu(bus, bus);
                    cpu.State.B = 0x11;
                    cpu.State.C = 0x22;
                    cpu.State.D = 0x33;
                    cpu.State.E = 0x44;
                    cpu.State.H = 0x55;
                    cpu.State.L = 0x66;
                    cpu.State.A = a;
                    cpu.State.F = 0xff;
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
                    Assert.Equal(a, cpu.State.A);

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
                        Assert.Equal(a, cpu.State.A);
                    }

                    // 4 Tステート目：レジスタからALU演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(0, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4, cpu.State.RemainingTStates);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.True(
                        expected[i] == cpu.State.A,
                        $"{register}: expected {expected[i]:x2}, actual {cpu.State.A:x2}"
                    );
                }
            }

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
        }
    }
}
