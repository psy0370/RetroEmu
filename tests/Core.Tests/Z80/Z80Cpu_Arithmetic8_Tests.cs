using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Arithmetic8_Tests
        {
            [Theory]
            [InlineData(0x80, 0x77, 0x88)] // ADD A, B
            [InlineData(0x81, 0x77, 0x99)] // ADD A, C
            [InlineData(0x82, 0x77, 0xaa)] // ADD A, D
            [InlineData(0x83, 0x77, 0xbb)] // ADD A, E
            [InlineData(0x84, 0x77, 0xcc)] // ADD A, H
            [InlineData(0x85, 0x77, 0xdd)] // ADD A, L
            [InlineData(0x87, 0x77, 0xee)] // ADD A, A
            [InlineData(0x88, 0x77, 0x89)] // ADC A, B
            [InlineData(0x89, 0x77, 0x9a)] // ADC A, C
            [InlineData(0x8a, 0x77, 0xab)] // ADC A, D
            [InlineData(0x8b, 0x77, 0xbc)] // ADC A, E
            [InlineData(0x8c, 0x77, 0xcd)] // ADC A, H
            [InlineData(0x8d, 0x77, 0xde)] // ADC A, L
            [InlineData(0x8f, 0x77, 0xef)] // ADC A, A
            [InlineData(0x90, 0x77, 0x66)] // SUB B
            [InlineData(0x91, 0x77, 0x55)] // SUB C
            [InlineData(0x92, 0x77, 0x44)] // SUB D
            [InlineData(0x93, 0x77, 0x33)] // SUB E
            [InlineData(0x94, 0x77, 0x22)] // SUB H
            [InlineData(0x95, 0x77, 0x11)] // SUB L
            [InlineData(0x97, 0x77, 0x00)] // SUB A
            [InlineData(0x98, 0x77, 0x65)] // SBC A, B
            [InlineData(0x99, 0x77, 0x54)] // SBC A, C
            [InlineData(0x9a, 0x77, 0x43)] // SBC A, D
            [InlineData(0x9b, 0x77, 0x32)] // SBC A, E
            [InlineData(0x9c, 0x77, 0x21)] // SBC A, H
            [InlineData(0x9d, 0x77, 0x10)] // SBC A, L
            [InlineData(0x9f, 0x77, 0xff)] // SBC A, A
            [InlineData(0xa0, 0x5a, 0x10)] // AND B
            [InlineData(0xa1, 0x5a, 0x02)] // AND C
            [InlineData(0xa2, 0x5a, 0x12)] // AND D
            [InlineData(0xa3, 0x5a, 0x40)] // AND E
            [InlineData(0xa4, 0x5a, 0x50)] // AND H
            [InlineData(0xa5, 0x5a, 0x42)] // AND L
            [InlineData(0xa7, 0x5a, 0x5a)] // AND A
            [InlineData(0xb0, 0x5a, 0x5b)] // OR B
            [InlineData(0xb1, 0x5a, 0x7a)] // OR C
            [InlineData(0xb2, 0x5a, 0x7b)] // OR D
            [InlineData(0xb3, 0x5a, 0x5e)] // OR E
            [InlineData(0xb4, 0x5a, 0x5f)] // OR H
            [InlineData(0xb5, 0x5a, 0x7e)] // OR L
            [InlineData(0xb7, 0x5a, 0x5a)] // OR A
            [InlineData(0xa8, 0x5a, 0x4b)] // XOR B
            [InlineData(0xa9, 0x5a, 0x78)] // XOR C
            [InlineData(0xaa, 0x5a, 0x69)] // XOR D
            [InlineData(0xab, 0x5a, 0x1e)] // XOR E
            [InlineData(0xac, 0x5a, 0x0f)] // XOR H
            [InlineData(0xad, 0x5a, 0x3c)] // XOR L
            [InlineData(0xaf, 0x5a, 0x00)] // XOR A
            public void Arithmetic8Reg_CompletesInFourTStates_AndAdvancesPcAndR(byte opCode, byte a, byte expected)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x55;
                cpu.State.L = 0x66;
                cpu.State.A = a;
                cpu.State.F = 0xff;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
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
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(a, cpu.State.A);
                }

                // 4 Tステート目：レジスタからALU演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
                Assert.Equal(expected, cpu.State.A);
            }

            [Theory]
            [InlineData(0xb8, Register8.B)] // CP B
            [InlineData(0xb9, Register8.C)] // CP C
            [InlineData(0xba, Register8.D)] // CP D
            [InlineData(0xbb, Register8.E)] // CP E
            [InlineData(0xbc, Register8.H)] // CP H
            [InlineData(0xbd, Register8.L)] // CP L
            [InlineData(0xbf, Register8.A)] // CP A
            public void CpReg_CompletesInFourTStates_AndAdvancesPcAndR(byte opCode, Register8 srcReg)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = (byte)(srcReg == Register8.B ? 0x77 : 0x11);
                cpu.State.C = (byte)(srcReg == Register8.C ? 0x77 : 0x22);
                cpu.State.D = (byte)(srcReg == Register8.D ? 0x77 : 0x33);
                cpu.State.E = (byte)(srcReg == Register8.E ? 0x77 : 0x44);
                cpu.State.H = (byte)(srcReg == Register8.H ? 0x77 : 0x55);
                cpu.State.L = (byte)(srcReg == Register8.L ? 0x77 : 0x66);
                cpu.State.A = 0x77;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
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
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(srcReg == Register8.B ? 0x77 : 0x11, cpu.State.B);
                    Assert.Equal(srcReg == Register8.C ? 0x77 : 0x22, cpu.State.C);
                    Assert.Equal(srcReg == Register8.D ? 0x77 : 0x33, cpu.State.D);
                    Assert.Equal(srcReg == Register8.E ? 0x77 : 0x44, cpu.State.E);
                    Assert.Equal(srcReg == Register8.H ? 0x77 : 0x55, cpu.State.H);
                    Assert.Equal(srcReg == Register8.L ? 0x77 : 0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                }

                // 4 Tステート目：レジスタの比較が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(srcReg == Register8.B ? 0x77 : 0x11, cpu.State.B);
                Assert.Equal(srcReg == Register8.C ? 0x77 : 0x22, cpu.State.C);
                Assert.Equal(srcReg == Register8.D ? 0x77 : 0x33, cpu.State.D);
                Assert.Equal(srcReg == Register8.E ? 0x77 : 0x44, cpu.State.E);
                Assert.Equal(srcReg == Register8.H ? 0x77 : 0x55, cpu.State.H);
                Assert.Equal(srcReg == Register8.L ? 0x77 : 0x66, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);
                Assert.True(cpu.State.Zero);
            }

            [Theory]
            [InlineData(0xc6, 0x77, 0x88, 0xff, false)] // ADD A, n
            [InlineData(0xce, 0x77, 0x88, 0x00, true)] // ADC A, n
            [InlineData(0xd6, 0x77, 0x88, 0xef, false)] // SUB n
            [InlineData(0xde, 0x77, 0x88, 0xee, false)] // SBC A, n
            [InlineData(0xe6, 0x5a, 0x88, 0x08, false)] // AND n
            [InlineData(0xee, 0x5a, 0x88, 0xd2, false)] // XOR n
            [InlineData(0xf6, 0x5a, 0x88, 0xda, false)] // OR n
            [InlineData(0xfe, 0x77, 0x88, 0x77, false)] // CP n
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
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = a;
                cpu.State.F = 0xff;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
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
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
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
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x12, cpu.State.H);
                    Assert.Equal(0x34, cpu.State.L);
                    Assert.Equal(a, cpu.State.A);
                }

                // 7 Tステート目：即値からALU演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x01);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x12, cpu.State.H);
                Assert.Equal(0x34, cpu.State.L);
                Assert.Equal(expected, cpu.State.A);
                Assert.Equal(zero, cpu.State.Zero);
            }

            [Theory]
            [InlineData(0x86, 0x77, 0x88, 0xff, false)] // ADD A, (HL)
            [InlineData(0x8e, 0x77, 0x88, 0x00, true)] // ADC A, (HL)
            [InlineData(0x96, 0x77, 0x88, 0xef, false)] // SUB (HL)
            [InlineData(0x9e, 0x77, 0x88, 0xee, false)] // SBC A, (HL)
            [InlineData(0xa6, 0x5a, 0x88, 0x08, false)] // AND (HL)
            [InlineData(0xae, 0x5a, 0x88, 0xd2, false)] // XOR (HL)
            [InlineData(0xb6, 0x5a, 0x88, 0xda, false)] // OR (HL)
            [InlineData(0xbe, 0x77, 0x88, 0x77, false)] // CP (HL)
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
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = a;
                cpu.State.F = 0xff;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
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
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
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
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x12, cpu.State.H);
                    Assert.Equal(0x34, cpu.State.L);
                    Assert.Equal(a, cpu.State.A);
                }

                // 7 Tステート目：(HL)の値からALU演算が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x12, cpu.State.H);
                Assert.Equal(0x34, cpu.State.L);
                Assert.Equal(expected, cpu.State.A);
                Assert.Equal(zero, cpu.State.Zero);
            }

            [Theory]
            [InlineData(0x00, 0x00, 0x00, 0xff, 0x40)]
            [InlineData(0x0e, 0x01, 0x0f, 0xff, 0x08)]
            [InlineData(0x0f, 0x01, 0x10, 0xff, 0x10)]
            [InlineData(0x50, 0xf0, 0x40, 0xff, 0x01)]
            [InlineData(0x7e, 0x01, 0x7f, 0xff, 0x28)]
            [InlineData(0x7f, 0x01, 0x80, 0xff, 0x94)]
            [InlineData(0x80, 0x80, 0x00, 0xff, 0x45)]
            [InlineData(0xff, 0x01, 0x00, 0xff, 0x51)]
            [InlineData(0xff, 0x80, 0x7f, 0xff, 0x2d)]
            [InlineData(0xff, 0xff, 0xfe, 0xff, 0xb9)]
            public void AddReg_SetsFlags(byte a, byte value, byte result, byte flags, byte expected) =>
                AluReg_SetsFlags(0x80, a, value, result, flags, expected);

            [Theory]
            [InlineData(0x00, 0x00, 0x00, 0x00, 0x40)]
            [InlineData(0x00, 0x00, 0x01, 0xff, 0x00)]
            [InlineData(0x0e, 0x01, 0x10, 0xff, 0x10)]
            [InlineData(0x0f, 0x00, 0x0f, 0x00, 0x08)]
            [InlineData(0x0f, 0x00, 0x10, 0xff, 0x10)]
            [InlineData(0x7f, 0x00, 0x7f, 0x00, 0x28)]
            [InlineData(0x7f, 0x00, 0x80, 0xff, 0x94)]
            [InlineData(0x80, 0x7f, 0x00, 0xff, 0x51)]
            [InlineData(0x80, 0x80, 0x00, 0x00, 0x45)]
            [InlineData(0x80, 0x80, 0x01, 0xff, 0x05)]
            [InlineData(0xff, 0x00, 0xff, 0x00, 0xa8)]
            [InlineData(0xff, 0x00, 0x00, 0xff, 0x51)]
            [InlineData(0xff, 0xff, 0xfe, 0x00, 0xb9)]
            [InlineData(0xff, 0xff, 0xff, 0xff, 0xb9)]
            public void AdcReg_SetsFlags(byte a, byte value, byte result, byte flags, byte expected) =>
                AluReg_SetsFlags(0x88, a, value, result, flags, expected);

            [Theory]
            [InlineData(0x00, 0x00, 0x00, 0xff, 0x42)]
            [InlineData(0x00, 0x01, 0xff, 0x00, 0xbb)]
            [InlineData(0x01, 0x02, 0xff, 0x00, 0xbb)]
            [InlineData(0x10, 0x00, 0x10, 0xff, 0x02)]
            [InlineData(0x10, 0x01, 0x0f, 0x00, 0x1a)]
            [InlineData(0x7f, 0xff, 0x80, 0x00, 0x87)]
            [InlineData(0x80, 0x01, 0x7f, 0x00, 0x3e)]
            [InlineData(0x80, 0x80, 0x00, 0xff, 0x42)]
            [InlineData(0x50, 0xf0, 0x60, 0xff, 0x23)]
            [InlineData(0xff, 0xff, 0x00, 0x00, 0x42)]
            public void SubReg_SetsFlags(byte a, byte value, byte result, byte flags, byte expected) =>
                AluReg_SetsFlags(0x90, a, value, result, flags, expected);

            [Theory]
            [InlineData(0x00, 0x00, 0x00, 0x00, 0x42)]
            [InlineData(0x00, 0x00, 0xff, 0xff, 0xbb)]
            [InlineData(0x00, 0x7f, 0x80, 0xff, 0x93)]
            [InlineData(0x00, 0x80, 0x7f, 0xff, 0x3b)]
            [InlineData(0x00, 0xff, 0x00, 0xff, 0x53)]
            [InlineData(0x01, 0x00, 0x00, 0xff, 0x42)]
            [InlineData(0x10, 0x00, 0x10, 0x00, 0x02)]
            [InlineData(0x10, 0x00, 0x0f, 0xff, 0x1a)]
            [InlineData(0x80, 0x00, 0x80, 0x00, 0x82)]
            [InlineData(0x80, 0x00, 0x7f, 0xff, 0x3e)]
            [InlineData(0x80, 0x7f, 0x00, 0xff, 0x56)]
            [InlineData(0x7f, 0xfe, 0x80, 0xff, 0x87)]
            [InlineData(0x7f, 0xff, 0x7f, 0xff, 0x3b)]
            [InlineData(0xff, 0xff, 0x00, 0x00, 0x42)]
            [InlineData(0xff, 0xff, 0xff, 0xff, 0xbb)]
            public void SbcReg_SetsFlags(byte a, byte value, byte result, byte flags, byte expected) =>
                AluReg_SetsFlags(0x98, a, value, result, flags, expected);

            [Theory]
            [InlineData(0xff, 0x00, 0x00, 0xff, 0x54)]
            [InlineData(0xff, 0x03, 0x03, 0x00, 0x14)]
            [InlineData(0xff, 0x07, 0x07, 0xff, 0x10)]
            [InlineData(0xff, 0x80, 0x80, 0x00, 0x90)]
            [InlineData(0xff, 0xa8, 0xa8, 0x00, 0xb8)]
            [InlineData(0xff, 0xa9, 0xa9, 0xff, 0xbc)]
            public void AndReg_SetsFlags(byte a, byte value, byte result, byte flags, byte expected) =>
                AluReg_SetsFlags(0xa0, a, value, result, flags, expected);

            [Theory]
            [InlineData(0x00, 0x00, 0x00, 0xff, 0x44)]
            [InlineData(0x01, 0x02, 0x03, 0x00, 0x04)]
            [InlineData(0x03, 0x04, 0x07, 0xff, 0x00)]
            [InlineData(0x0f, 0x35, 0x3f, 0xff, 0x2c)]
            [InlineData(0x80, 0x00, 0x80, 0x00, 0x80)]
            [InlineData(0x80, 0x28, 0xa8, 0xff, 0xa8)]
            public void OrReg_SetsFlags(byte a, byte value, byte result, byte flags, byte expected) =>
                AluReg_SetsFlags(0xb0, a, value, result, flags, expected);

            [Theory]
            [InlineData(0xff, 0xff, 0x00, 0xff, 0x44)]
            [InlineData(0x05, 0x06, 0x03, 0x00, 0x04)]
            [InlineData(0x05, 0x02, 0x07, 0xff, 0x00)]
            [InlineData(0x0f, 0x35, 0x3a, 0xff, 0x2c)]
            [InlineData(0x55, 0xfd, 0xa8, 0xff, 0xa8)]
            [InlineData(0xff, 0x7f, 0x80, 0x00, 0x80)]
            public void XorReg_SetsFlags(byte a, byte value, byte result, byte flags, byte expected) =>
                AluReg_SetsFlags(0xa8, a, value, result, flags, expected);

            [Theory]
            [InlineData(0x00, 0x00, 0x00, 0xff, 0x42)]
            [InlineData(0x00, 0x28, 0x00, 0x00, 0xbb)]
            [InlineData(0x00, 0x28, 0x00, 0xff, 0xbb)]
            [InlineData(0x28, 0x28, 0x28, 0xff, 0x6a)]
            [InlineData(0x28, 0x00, 0x28, 0xff, 0x02)]
            [InlineData(0x10, 0x01, 0x10, 0x00, 0x12)]
            [InlineData(0x7f, 0xff, 0x7f, 0x00, 0xaf)]
            [InlineData(0x80, 0x01, 0x80, 0x00, 0x16)]
            public void CpReg_SetsFlags(byte a, byte value, byte result, byte flags, byte expected) =>
                AluReg_SetsFlags(0xb8, a, value, result, flags, expected);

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
                cpu.Reset();
                cpu.State.B = value;
                cpu.State.A = a;
                cpu.State.F = flags;

                TestHelper.AdvanceTicks(cpu, 4);
                Assert.Equal(result, cpu.State.A);
                Assert.Equal(expected, cpu.State.F);
            }

            [Theory]
            [InlineData(0x04, Register8.B, 0x12)] // INC B
            [InlineData(0x0c, Register8.C, 0x23)] // INC C
            [InlineData(0x14, Register8.D, 0x34)] // INC D
            [InlineData(0x1c, Register8.E, 0x45)] // INC E
            [InlineData(0x24, Register8.H, 0x56)] // INC H
            [InlineData(0x2c, Register8.L, 0x67)] // INC L
            [InlineData(0x3c, Register8.A, 0x78)] // INC A
            [InlineData(0x05, Register8.B, 0x10)] // DEC B
            [InlineData(0x0d, Register8.C, 0x21)] // DEC C
            [InlineData(0x15, Register8.D, 0x32)] // DEC D
            [InlineData(0x1d, Register8.E, 0x43)] // DEC E
            [InlineData(0x25, Register8.H, 0x54)] // DEC H
            [InlineData(0x2d, Register8.L, 0x65)] // DEC L
            [InlineData(0x3d, Register8.A, 0x76)] // DEC A
            public void IncDecReg_UpdatesTargetRegister_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 register,
                byte expected
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x55;
                cpu.State.L = 0x66;
                cpu.State.A = 0x77;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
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
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                }

                // 4 Tステート目：レジスタの増減が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(register == Register8.B ? expected : 0x11, cpu.State.B);
                Assert.Equal(register == Register8.C ? expected : 0x22, cpu.State.C);
                Assert.Equal(register == Register8.D ? expected : 0x33, cpu.State.D);
                Assert.Equal(register == Register8.E ? expected : 0x44, cpu.State.E);
                Assert.Equal(register == Register8.H ? expected : 0x55, cpu.State.H);
                Assert.Equal(register == Register8.L ? expected : 0x66, cpu.State.L);
                Assert.Equal(register == Register8.A ? expected : 0x77, cpu.State.A);
            }

            [Theory]
            [InlineData(0x00, 0x00, 0x00)]
            [InlineData(0x00, 0xff, 0x01)]
            [InlineData(0x07, 0x00, 0x08)]
            [InlineData(0x0e, 0xff, 0x09)]
            [InlineData(0x0f, 0x00, 0x10)]
            [InlineData(0x0f, 0xff, 0x11)]
            [InlineData(0x1f, 0x00, 0x30)]
            [InlineData(0x27, 0xff, 0x29)]
            [InlineData(0x3f, 0x00, 0x10)]
            [InlineData(0x7e, 0xff, 0x29)]
            [InlineData(0x7f, 0x00, 0x94)]
            [InlineData(0x7f, 0xff, 0x95)]
            [InlineData(0x80, 0x00, 0x80)]
            [InlineData(0xfe, 0xff, 0xa9)]
            [InlineData(0xff, 0x00, 0x50)]
            [InlineData(0xff, 0xff, 0x51)]
            public void IncReg_SetsFlags(byte value, byte flags, byte expected) =>
                IncDecReg_SetsFlags(0x04, value, flags, expected);

            [Theory]
            [InlineData(0x00, 0x00, 0xba)]
            [InlineData(0x00, 0xff, 0xbb)]
            [InlineData(0x01, 0x00, 0x42)]
            [InlineData(0x01, 0xff, 0x43)]
            [InlineData(0x09, 0x00, 0x0a)]
            [InlineData(0x0f, 0xff, 0x0b)]
            [InlineData(0x10, 0x00, 0x1a)]
            [InlineData(0x10, 0xff, 0x1b)]
            [InlineData(0x20, 0x00, 0x1a)]
            [InlineData(0x29, 0xff, 0x2b)]
            [InlineData(0x40, 0x00, 0x3a)]
            [InlineData(0x80, 0x00, 0x3e)]
            [InlineData(0x80, 0xff, 0x3f)]
            [InlineData(0x81, 0x00, 0x82)]
            [InlineData(0xff, 0xff, 0xab)]
            public void DecReg_SetsFlags(byte value, byte flags, byte expected) =>
                IncDecReg_SetsFlags(0x05, value, flags, expected);

            private static void IncDecReg_SetsFlags(byte opCode, byte value, byte flags, byte expected)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = value;
                cpu.State.F = flags;

                TestHelper.AdvanceTicks(cpu, 4);
                Assert.Equal(expected, cpu.State.F);
            }

            [Theory]
            [InlineData(0x34, 0xbb, 0xa9, 0xbc)] // INC (HL)
            [InlineData(0x35, 0xbb, 0xab, 0xba)] // DEC (HL)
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
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = 0x77;
                cpu.State.F = 0xff;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0xff, cpu.State.F);
                Assert.Equal(value, bus.ReadByte(0x1234));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0xff, cpu.State.F);
                    Assert.Equal(value, bus.ReadByte(0x1234));
                }

                // 4～7 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 4, pc: 0x0001, r: 0x01);
                    Assert.Equal(0xff, cpu.State.F);
                    Assert.Equal(value, bus.ReadByte(0x1234));
                }

                // 8～10 Tステート目：フラグレジスタの更新が完了し、MemoryWriteへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 8, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(value, bus.ReadByte(0x1234));
                }

                // 11 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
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

            [Theory]
            [InlineData(0x00, 0x00, 0x00)]
            [InlineData(0x00, 0xff, 0x01)]
            [InlineData(0x07, 0x00, 0x08)]
            [InlineData(0x0e, 0xff, 0x09)]
            [InlineData(0x0f, 0x00, 0x10)]
            [InlineData(0x0f, 0xff, 0x11)]
            [InlineData(0x1f, 0x00, 0x30)]
            [InlineData(0x27, 0xff, 0x29)]
            [InlineData(0x3f, 0x00, 0x10)]
            [InlineData(0x7e, 0xff, 0x29)]
            [InlineData(0x7f, 0x00, 0x94)]
            [InlineData(0x7f, 0xff, 0x95)]
            [InlineData(0x80, 0x00, 0x80)]
            [InlineData(0xfe, 0xff, 0xa9)]
            [InlineData(0xff, 0x00, 0x50)]
            [InlineData(0xff, 0xff, 0x51)]
            public void IncIndirectHl_SetsFlags(byte value, byte flags, byte expected) =>
                IncDecIndirectHl_SetsFlags(0x34, value, flags, expected);

            [Theory]
            [InlineData(0x00, 0x00, 0xba)]
            [InlineData(0x00, 0xff, 0xbb)]
            [InlineData(0x01, 0x00, 0x42)]
            [InlineData(0x01, 0xff, 0x43)]
            [InlineData(0x09, 0x00, 0x0a)]
            [InlineData(0x0f, 0xff, 0x0b)]
            [InlineData(0x10, 0x00, 0x1a)]
            [InlineData(0x10, 0xff, 0x1b)]
            [InlineData(0x20, 0x00, 0x1a)]
            [InlineData(0x29, 0xff, 0x2b)]
            [InlineData(0x40, 0x00, 0x3a)]
            [InlineData(0x80, 0x00, 0x3e)]
            [InlineData(0x80, 0xff, 0x3f)]
            [InlineData(0x81, 0x00, 0x82)]
            [InlineData(0xff, 0xff, 0xab)]
            public void DecIndirectHl_SetsFlags(byte value, byte flags, byte expected) =>
                IncDecIndirectHl_SetsFlags(0x35, value, flags, expected);

            private static void IncDecIndirectHl_SetsFlags(byte opCode, byte value, byte flags, byte expected)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);
                bus.LoadAt(0x1234, value);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.F = flags;

                TestHelper.AdvanceTicks(cpu, 11);
                Assert.Equal(expected, cpu.State.F);
            }

            [Theory]
            [InlineData(Register16.IX, 0x34, 0xbb, 0xa9, 0xbc)] // INC (IX+d)
            [InlineData(Register16.IX, 0x35, 0xbb, 0xab, 0xba)] // DEC (IX+d)
            [InlineData(Register16.IY, 0x34, 0xbb, 0xa9, 0xbc)] // INC (IY+d)
            [InlineData(Register16.IY, 0x35, 0xbb, 0xab, 0xba)] // DEC (IY+d)
            public void IncDecIndirectIndex_CompletesInTwentyThreeTStates_AndAdvancesPcAndR(
                Register16 index,
                byte opCode,
                byte initialValue,
                byte expectedFlags,
                byte expectedValue
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var ix = (ushort?)(index == Register16.IX ? 0x1233 : null);
                var iy = (ushort?)(index == Register16.IY ? 0x1233 : null);

                var data = new byte[] { 0xaa, initialValue, 0xcc };
                var cpu = TestHelper.CreateCpu([prefix, opCode, 0x05], 0x1237, data, c =>
                {
                    c.State.SetRegister(index, 0x1233);
                });

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                TestHelper.AssertMemory(cpu, 0x1237, data);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 11～15 Tステート目：変位dを取得し、PCが進んで次のInternalへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 11, 5, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 16～19 Tステート目：アドレス計算が完了し、MemoryReadへ遷移
                for (var t = 16; t <= 19; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 16, 4, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0x1238);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 20～22 Tステート目：フラグレジスタの更新が完了し、MemoryWriteへ遷移
                for (var t = 20; t <= 22; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 20, 3, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, f: expectedFlags, ix: ix, iy: iy, wz: 0x1238);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 23 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0103, r: 0x02);
                TestHelper.AssertRegister(cpu, f: expectedFlags, ix: ix, iy: iy, wz: 0x1238);
                Assert.Equal(0xaa, cpu.Memory.ReadByte(0x1237));
                Assert.Equal(expectedValue, cpu.Memory.ReadByte(0x1238));
                Assert.Equal(0xcc, cpu.Memory.ReadByte(0x1239));
            }

            public static TheoryData<Register16, byte, byte, byte> IncDecIndirectIndexCases()
            {
                var data = new TheoryData<Register16, byte, byte, byte>();

                foreach (var index in new[] { Register16.IX, Register16.IY })
                {
                    foreach (var opCode in new byte[] { 0x34, 0x35 })
                    {
                        for (var value = 0; value < 256; value++)
                        {
                            foreach (var flags in new byte[] { 0x00, 0xff })
                            {
                                data.Add(index, opCode, (byte)value, flags);
                            }
                        }
                    }
                }

                return data;
            }

            [Theory]
            [MemberData(nameof(IncDecIndirectIndexCases))]
            public void IncDecIndirectIndex_MatchesIncDecIndirectHl(
                Register16 index,
                byte opCode,
                byte initialValue,
                byte initialFlags
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);

                var hl = TestHelper.CreateCpu([opCode], 0x1238, [initialValue], c =>
                {
                    c.State.HL = 0x1238;
                    c.State.F = initialFlags;
                });
                var hlTicks = TestHelper.RunInstruction(hl, endPc: 0x0101);

                var ix = TestHelper.CreateCpu([prefix, opCode, 0x05], 0x1238, [initialValue], c =>
                {
                    c.State.SetRegister(index, 0x1233);
                    c.State.F = initialFlags;
                });
                var ixTicks = TestHelper.RunInstruction(ix, endPc: 0x0103);

                Assert.Equal(hlTicks + 12, ixTicks);
                Assert.Equal(hl.State.F, ix.State.F);
                Assert.Equal(0x1238, ix.State.WZ);
                Assert.Equal(hl.Memory.ReadByte(0x1238), ix.Memory.ReadByte(0x1238));
            }
        }
    }
}
