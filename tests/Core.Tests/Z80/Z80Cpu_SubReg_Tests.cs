using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_SubReg_Tests
        {
            public static TheoryData<byte, Register8> SubRegCases
            {
                get
                {
                    var data = new TheoryData<byte, Register8>();

                    foreach (var register in Enum.GetValues<Register8>())
                    {
                        var opCode = (byte)(0x90 | (byte)register);
                        data.Add(opCode, register);
                    }

                    return data;
                }
            }

            [Theory]
            [MemberData(nameof(SubRegCases))]
            public void SubReg_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 srcReg
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode); // SUB r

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

                // 4 Tステート目：レジスタの減算が完了し、PCが進んで次のOpCodeFetchへ遷移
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
                var expected = srcReg switch
                {
                    Register8.B => 0x66,
                    Register8.C => 0x55,
                    Register8.D => 0x44,
                    Register8.E => 0x33,
                    Register8.H => 0x22,
                    Register8.L => 0x11,
                    Register8.A => 0x00,
                    _ => throw new ArgumentException($"未定義のレジスタ: {srcReg}"),
                };
                Assert.Equal(expected, cpu.State.A);
            }

            public static TheoryData<byte, byte, byte, byte, byte> SubRegFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0xff, 0x42 },
                    { 0x00, 0x01, 0xff, 0x00, 0xbb },
                    { 0x01, 0x02, 0xff, 0x00, 0xbb },
                    { 0x10, 0x00, 0x10, 0xff, 0x02 },
                    { 0x10, 0x01, 0x0f, 0x00, 0x1a },
                    { 0x7f, 0xff, 0x80, 0x00, 0x87 },
                    { 0x80, 0x01, 0x7f, 0x00, 0x3e },
                    { 0x80, 0x80, 0x00, 0xff, 0x42 },
                    { 0x50, 0xf0, 0x60, 0xff, 0x23 },
                    { 0xff, 0xff, 0x00, 0x00, 0x42 },
                };

            [Theory]
            [MemberData(nameof(SubRegFlagsCases))]
            public void SubReg_SetsFlags(byte a, byte value, byte result, byte flags, byte expected)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x90); // SUB B

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = value;
                cpu.State.A = a;
                cpu.State.F = flags;
                cpu.Reset();

                for (var i = 0; i < 4; i++)
                {
                    cpu.Tick();
                }

                Assert.Equal(result, cpu.State.A);
                Assert.Equal(expected, cpu.State.F);
            }
        }
    }
}
