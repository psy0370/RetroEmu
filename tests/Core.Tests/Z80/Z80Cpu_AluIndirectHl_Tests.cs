using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_AluIndirectHl_Tests
        {
            public static TheoryData<byte, byte, byte, byte, bool> AluIndirectHlCases =>
                new()
                {
                    { 0x86, 0x77, 0x88, 0xff, false }, // ADD A, (HL)
                    { 0x8e, 0x77, 0x88, 0x00, true }, // ADC A, (HL)
                    { 0x96, 0x77, 0x88, 0xef, false }, // SUB (HL)
                    { 0x9e, 0x77, 0x88, 0xee, false }, // SBC A, (HL)
                    { 0xa6, 0x5a, 0x88, 0x08, false }, // AND (HL)
                    { 0xb6, 0x5a, 0x88, 0xda, false }, // OR (HL)
                    { 0xae, 0x5a, 0x88, 0xd2, false }, // XOR (HL)
                    { 0xbe, 0x77, 0x88, 0x77, false }, // CP (HL)
                };

            [Theory]
            [MemberData(nameof(AluIndirectHlCases))]
            public void AluIndirectHl_CompletesInSevenTStates_AndAdvancesPcAndR(
                byte opCode,
                byte a,
                byte value,
                byte expected,
                bool zero
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);
                bus.LoadAt(0x1234, value);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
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
                Assert.Equal(0x12, cpu.State.H);
                Assert.Equal(0x34, cpu.State.L);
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
                    Assert.Equal(0x12, cpu.State.H);
                    Assert.Equal(0x34, cpu.State.L);
                    Assert.Equal(a, cpu.State.A);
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
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x12, cpu.State.H);
                    Assert.Equal(0x34, cpu.State.L);
                    Assert.Equal(a, cpu.State.A);
                }

                // 7 Tステート目：(HL)の値からALU演算が完了し、PCが進んで次のOpCodeFetchへ遷移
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
                Assert.Equal(0x12, cpu.State.H);
                Assert.Equal(0x34, cpu.State.L);
                Assert.Equal(expected, cpu.State.A);
                Assert.Equal(zero, cpu.State.Zero);
            }

            public static TheoryData<byte, byte, byte, byte, byte> AddIndirectHlFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0xff, 0x40 },
                    { 0x0e, 0x01, 0x0f, 0xff, 0x08 },
                    { 0x0f, 0x01, 0x10, 0xff, 0x10 },
                    { 0x50, 0xf0, 0x40, 0xff, 0x01 },
                    { 0x7e, 0x01, 0x7f, 0xff, 0x28 },
                    { 0x7f, 0x01, 0x80, 0xff, 0x94 },
                    { 0x80, 0x80, 0x00, 0xff, 0x45 },
                    { 0xff, 0x01, 0x00, 0xff, 0x51 },
                    { 0xff, 0x80, 0x7f, 0xff, 0x2d },
                    { 0xff, 0xff, 0xfe, 0xff, 0xb9 },
                };

            [Theory]
            [MemberData(nameof(AddIndirectHlFlagsCases))]
            public void AddIndirectHl_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluIndirectHl_SetsFlags(0x86, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> AdcIndirectHlFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0x00, 0x40 },
                    { 0x00, 0x00, 0x01, 0xff, 0x00 },
                    { 0x0e, 0x01, 0x10, 0xff, 0x10 },
                    { 0x0f, 0x00, 0x0f, 0x00, 0x08 },
                    { 0x0f, 0x00, 0x10, 0xff, 0x10 },
                    { 0x7f, 0x00, 0x7f, 0x00, 0x28 },
                    { 0x7f, 0x00, 0x80, 0xff, 0x94 },
                    { 0x80, 0x7f, 0x00, 0xff, 0x51 },
                    { 0x80, 0x80, 0x00, 0x00, 0x45 },
                    { 0x80, 0x80, 0x01, 0xff, 0x05 },
                    { 0xff, 0x00, 0xff, 0x00, 0xa8 },
                    { 0xff, 0x00, 0x00, 0xff, 0x51 },
                    { 0xff, 0xff, 0xfe, 0x00, 0xb9 },
                    { 0xff, 0xff, 0xff, 0xff, 0xb9 },
                };

            [Theory]
            [MemberData(nameof(AdcIndirectHlFlagsCases))]
            public void AdcIndirectHl_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluIndirectHl_SetsFlags(0x8e, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> SubIndirectHlFlagsCases =>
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
            [MemberData(nameof(SubIndirectHlFlagsCases))]
            public void SubIndirectHl_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluIndirectHl_SetsFlags(0x96, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> SbcIndirectHlFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0x00, 0x42 },
                    { 0x00, 0x00, 0xff, 0xff, 0xbb },
                    { 0x00, 0x7f, 0x80, 0xff, 0x93 },
                    { 0x00, 0x80, 0x7f, 0xff, 0x3b },
                    { 0x00, 0xff, 0x00, 0xff, 0x53 },
                    { 0x01, 0x00, 0x00, 0xff, 0x42 },
                    { 0x10, 0x00, 0x10, 0x00, 0x02 },
                    { 0x10, 0x00, 0x0f, 0xff, 0x1a },
                    { 0x80, 0x00, 0x80, 0x00, 0x82 },
                    { 0x80, 0x00, 0x7f, 0xff, 0x3e },
                    { 0x80, 0x7f, 0x00, 0xff, 0x56 },
                    { 0x7f, 0xfe, 0x80, 0xff, 0x87 },
                    { 0x7f, 0xff, 0x7f, 0xff, 0x3b },
                    { 0xff, 0xff, 0x00, 0x00, 0x42 },
                    { 0xff, 0xff, 0xff, 0xff, 0xbb },
                };

            [Theory]
            [MemberData(nameof(SbcIndirectHlFlagsCases))]
            public void SbcIndirectHl_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluIndirectHl_SetsFlags(0x9e, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> AndIndirectHlFlagsCases =>
                new()
                {
                    { 0xff, 0x00, 0x00, 0xff, 0x54 },
                    { 0xff, 0x03, 0x03, 0x00, 0x14 },
                    { 0xff, 0x07, 0x07, 0xff, 0x10 },
                    { 0xff, 0x80, 0x80, 0x00, 0x90 },
                    { 0xff, 0xa8, 0xa8, 0x00, 0xb8 },
                    { 0xff, 0xa9, 0xa9, 0xff, 0xbc },
                };

            [Theory]
            [MemberData(nameof(AndIndirectHlFlagsCases))]
            public void AndIndirectHl_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluIndirectHl_SetsFlags(0xa6, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> OrIndirectHlFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0xff, 0x44 },
                    { 0x01, 0x02, 0x03, 0x00, 0x04 },
                    { 0x03, 0x04, 0x07, 0xff, 0x00 },
                    { 0x0f, 0x35, 0x3f, 0xff, 0x2c },
                    { 0x80, 0x00, 0x80, 0x00, 0x80 },
                    { 0x80, 0x28, 0xa8, 0xff, 0xa8 },
                };

            [Theory]
            [MemberData(nameof(OrIndirectHlFlagsCases))]
            public void OrIndirectHl_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluIndirectHl_SetsFlags(0xb6, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> XorIndirectHlFlagsCases =>
                new()
                {
                    { 0xff, 0xff, 0x00, 0xff, 0x44 },
                    { 0x05, 0x06, 0x03, 0x00, 0x04 },
                    { 0x05, 0x02, 0x07, 0xff, 0x00 },
                    { 0x0f, 0x35, 0x3a, 0xff, 0x2c },
                    { 0x55, 0xfd, 0xa8, 0xff, 0xa8 },
                    { 0xff, 0x7f, 0x80, 0x00, 0x80 },
                };

            [Theory]
            [MemberData(nameof(XorIndirectHlFlagsCases))]
            public void XorIndirectHl_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluIndirectHl_SetsFlags(0xae, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> CpIndirectHlFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0xff, 0x42 },
                    { 0x00, 0x28, 0x00, 0x00, 0xbb },
                    { 0x00, 0x28, 0x00, 0xff, 0xbb },
                    { 0x28, 0x28, 0x28, 0xff, 0x6a },
                    { 0x28, 0x00, 0x28, 0xff, 0x02 },
                    { 0x10, 0x01, 0x10, 0x00, 0x12 },
                    { 0x7f, 0xff, 0x7f, 0x00, 0xaf },
                    { 0x80, 0x01, 0x80, 0x00, 0x16 },
                };

            [Theory]
            [MemberData(nameof(CpIndirectHlFlagsCases))]
            public void CpIndirectHl_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluIndirectHl_SetsFlags(0xbe, a, value, result, flags, expected);

            private static void AluIndirectHl_SetsFlags(
                byte opCode,
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);
                bus.LoadAt(0x1234, value);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.HL = 0x1234;
                cpu.State.A = a;
                cpu.State.F = flags;
                cpu.Reset();

                for (var i = 0; i < 7; i++)
                {
                    cpu.Tick();
                }

                Assert.Equal(result, cpu.State.A);
                Assert.Equal(expected, cpu.State.F);
            }
        }
    }
}
