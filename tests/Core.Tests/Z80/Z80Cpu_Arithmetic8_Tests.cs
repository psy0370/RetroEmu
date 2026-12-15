using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Arithmetic8_Tests
        {
            public static TheoryData<byte, byte, byte> Arithmetic8RegCases =>
                new()
                {
                    { 0x80, 0x77, 0x88 }, // ADD A, B
                    { 0x81, 0x77, 0x99 }, // ADD A, C
                    { 0x82, 0x77, 0xaa }, // ADD A, D
                    { 0x83, 0x77, 0xbb }, // ADD A, E
                    { 0x84, 0x77, 0xcc }, // ADD A, H
                    { 0x85, 0x77, 0xdd }, // ADD A, L
                    { 0x87, 0x77, 0xee }, // ADD A, A
                    { 0x88, 0x77, 0x89 }, // ADC A, B
                    { 0x89, 0x77, 0x9a }, // ADC A, C
                    { 0x8a, 0x77, 0xab }, // ADC A, D
                    { 0x8b, 0x77, 0xbc }, // ADC A, E
                    { 0x8c, 0x77, 0xcd }, // ADC A, H
                    { 0x8d, 0x77, 0xde }, // ADC A, L
                    { 0x8f, 0x77, 0xef }, // ADC A, A
                    { 0x90, 0x77, 0x66 }, // SUB B
                    { 0x91, 0x77, 0x55 }, // SUB C
                    { 0x92, 0x77, 0x44 }, // SUB D
                    { 0x93, 0x77, 0x33 }, // SUB E
                    { 0x94, 0x77, 0x22 }, // SUB H
                    { 0x95, 0x77, 0x11 }, // SUB L
                    { 0x97, 0x77, 0x00 }, // SUB A
                    { 0x98, 0x77, 0x65 }, // SBC A, B
                    { 0x99, 0x77, 0x54 }, // SBC A, C
                    { 0x9a, 0x77, 0x43 }, // SBC A, D
                    { 0x9b, 0x77, 0x32 }, // SBC A, E
                    { 0x9c, 0x77, 0x21 }, // SBC A, H
                    { 0x9d, 0x77, 0x10 }, // SBC A, L
                    { 0x9f, 0x77, 0xff }, // SBC A, A
                    { 0xa0, 0x5a, 0x10 }, // AND B
                    { 0xa1, 0x5a, 0x02 }, // AND C
                    { 0xa2, 0x5a, 0x12 }, // AND D
                    { 0xa3, 0x5a, 0x40 }, // AND E
                    { 0xa4, 0x5a, 0x50 }, // AND H
                    { 0xa5, 0x5a, 0x42 }, // AND L
                    { 0xa7, 0x5a, 0x5a }, // AND A
                    { 0xb0, 0x5a, 0x5b }, // OR B
                    { 0xb1, 0x5a, 0x7a }, // OR C
                    { 0xb2, 0x5a, 0x7b }, // OR D
                    { 0xb3, 0x5a, 0x5e }, // OR E
                    { 0xb4, 0x5a, 0x5f }, // OR H
                    { 0xb5, 0x5a, 0x7e }, // OR L
                    { 0xb7, 0x5a, 0x5a }, // OR A
                    { 0xa8, 0x5a, 0x4b }, // XOR B
                    { 0xa9, 0x5a, 0x78 }, // XOR C
                    { 0xaa, 0x5a, 0x69 }, // XOR D
                    { 0xab, 0x5a, 0x1e }, // XOR E
                    { 0xac, 0x5a, 0x0f }, // XOR H
                    { 0xad, 0x5a, 0x3c }, // XOR L
                    { 0xaf, 0x5a, 0x00 }, // XOR A
                };

            [Theory]
            [MemberData(nameof(Arithmetic8RegCases))]
            public void Arithmetic8Reg_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                byte a,
                byte expected
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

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
                Assert.Equal(expected, cpu.State.A);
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

            public static TheoryData<byte, byte, byte, byte, bool> Arithmetic8RegImm8Cases =>
                new()
                {
                    { 0xc6, 0x77, 0x88, 0xff, false }, // ADD A, n
                    { 0xce, 0x77, 0x88, 0x00, true }, // ADC A, n
                    { 0xd6, 0x77, 0x88, 0xef, false }, // SUB n
                    { 0xde, 0x77, 0x88, 0xee, false }, // SBC A, n
                    { 0xe6, 0x5a, 0x88, 0x08, false }, // AND n
                    { 0xf6, 0x5a, 0x88, 0xda, false }, // OR n
                    { 0xee, 0x5a, 0x88, 0xd2, false }, // XOR n
                    { 0xfe, 0x77, 0x88, 0x77, false }, // CP n
                };

            [Theory]
            [MemberData(nameof(Arithmetic8RegImm8Cases))]
            public void Arithmetic8RegImm8_CompletesInSevenTStates_AndAdvancesPcAndR(
                byte opCode,
                byte a,
                byte value,
                byte expected,
                bool zero
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode, value);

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

                // 7 Tステート目：即値からALU演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0002, cpu.State.PC);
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

            public static TheoryData<byte, byte, byte, byte, bool> Arithmetic8IndirectHlCases =>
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
            [MemberData(nameof(Arithmetic8IndirectHlCases))]
            public void Arithmetic8IndirectHl_CompletesInSevenTStates_AndAdvancesPcAndR(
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

                // 7 Tステート目：(HL)の値からALU演算が完了し、次のOpCodeFetchへ遷移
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

            public static TheoryData<byte, byte, byte, byte, byte> AddRegFlagsCases =>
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
            [MemberData(nameof(AddRegFlagsCases))]
            public void AddReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0x80, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> AdcRegFlagsCases =>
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
            [MemberData(nameof(AdcRegFlagsCases))]
            public void AdcReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0x88, a, value, result, flags, expected);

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
            public void SubReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0x90, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> SbcRegFlagsCases =>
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
            [MemberData(nameof(SbcRegFlagsCases))]
            public void SbcReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0x98, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> AndRegFlagsCases =>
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
            [MemberData(nameof(AndRegFlagsCases))]
            public void AndReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0xa0, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> OrRegFlagsCases =>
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
            [MemberData(nameof(OrRegFlagsCases))]
            public void OrReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0xb0, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> XorRegFlagsCases =>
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
            [MemberData(nameof(XorRegFlagsCases))]
            public void XorReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0xa8, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> CpRegFlagsCases =>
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
            [MemberData(nameof(CpRegFlagsCases))]
            public void CpReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0xb8, a, value, result, flags, expected);

            private static void AluReg_SetsFlags(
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

            public static TheoryData<byte, Register8, byte> IncDecRegCases =>
                new()
                {
                    { 0x04, Register8.B, 0x12 }, // INC B
                    { 0x0c, Register8.C, 0x23 }, // INC C
                    { 0x14, Register8.D, 0x34 }, // INC D
                    { 0x1c, Register8.E, 0x45 }, // INC E
                    { 0x24, Register8.H, 0x56 }, // INC H
                    { 0x2c, Register8.L, 0x67 }, // INC L
                    { 0x3c, Register8.A, 0x78 }, // INC A
                    { 0x05, Register8.B, 0x10 }, // DEC B
                    { 0x0d, Register8.C, 0x21 }, // DEC C
                    { 0x15, Register8.D, 0x32 }, // DEC D
                    { 0x1d, Register8.E, 0x43 }, // DEC E
                    { 0x25, Register8.H, 0x54 }, // DEC H
                    { 0x2d, Register8.L, 0x65 }, // DEC L
                    { 0x3d, Register8.A, 0x76 }, // DEC A
                };

            [Theory]
            [MemberData(nameof(IncDecRegCases))]
            public void IncDecReg_UpdatesTargetRegister_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 register,
                byte expected
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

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
                Assert.Equal(register == Register8.B ? expected : 0x11, cpu.State.B);
                Assert.Equal(register == Register8.C ? expected : 0x22, cpu.State.C);
                Assert.Equal(register == Register8.D ? expected : 0x33, cpu.State.D);
                Assert.Equal(register == Register8.E ? expected : 0x44, cpu.State.E);
                Assert.Equal(register == Register8.H ? expected : 0x55, cpu.State.H);
                Assert.Equal(register == Register8.L ? expected : 0x66, cpu.State.L);
                Assert.Equal(register == Register8.A ? expected : 0x77, cpu.State.A);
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

            public static TheoryData<byte, byte, byte, byte> IncDecIndirectHlCases =>
                new()
                {
                    { 0x34, 0xbb, 0xa9, 0xbc }, // INC (HL)
                    { 0x35, 0xbb, 0xab, 0xba }, // DEC (HL)
                };

            [Theory]
            [MemberData(nameof(IncDecIndirectHlCases))]
            public void IncDecIndirectHl_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte opCode,
                byte value,
                byte flags,
                byte expected
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);
                bus.LoadAt(0x1233, 0xaa, value, 0xcc);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = 0x77;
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
                Assert.Equal(0xff, cpu.State.F);
                Assert.Equal(value, bus.ReadByte(0x1234));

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
                    Assert.Equal(0xff, cpu.State.F);
                    Assert.Equal(value, bus.ReadByte(0x1234));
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
                    Assert.Equal(0xff, cpu.State.F);
                    Assert.Equal(value, bus.ReadByte(0x1234));
                }

                // 7 Tステート目：Internalへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.Internal, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(1, cpu.State.RequiredTStates);
                Assert.Equal(1, cpu.State.RemainingTStates);
                Assert.Equal(0xff, cpu.State.F);
                Assert.Equal(value, bus.ReadByte(0x1234));

                // 8～10 Tステート目：フラグレジスタの更新が完了し、MemoryWriteへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryWrite, cpu.State.MachineCycle);
                    Assert.Equal(t - 8, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 8), cpu.State.RemainingTStates);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(value, bus.ReadByte(0x1234));
                }

                // 11 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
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
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xaa, bus.ReadByte(0x1233));
                Assert.Equal(expected, bus.ReadByte(0x1234));
                Assert.Equal(0xcc, bus.ReadByte(0x1235));
            }

            public static TheoryData<byte, byte, byte> IncIndirectHlFlagsCases =>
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
            [MemberData(nameof(IncIndirectHlFlagsCases))]
            public void IncIndirectHl_SetsFlags(byte value, byte flags, byte expected) =>
                IncDecIndirectHl_SetsFlags(0x34, value, flags, expected);

            public static TheoryData<byte, byte, byte> DecIndirectHlFlagsCases =>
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
            [MemberData(nameof(DecIndirectHlFlagsCases))]
            public void DecIndirectHl_SetsFlags(byte value, byte flags, byte expected) =>
                IncDecIndirectHl_SetsFlags(0x35, value, flags, expected);

            private static void IncDecIndirectHl_SetsFlags(
                byte opCode,
                byte value,
                byte flags,
                byte expected
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);
                bus.LoadAt(0x1234, value);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.HL = 0x1234;
                cpu.State.F = flags;
                cpu.Reset();

                for (var i = 0; i < 11; i++)
                {
                    cpu.Tick();
                }

                Assert.Equal(expected, cpu.State.F);
            }
        }
    }
}
