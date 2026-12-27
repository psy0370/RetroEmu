using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Common_Tests
        {
            [Theory]
            [InlineData(new byte[] { 0xcb, 0x00 })] // CB Prefix (RLC B)
            [InlineData(new byte[] { 0xed, 0x44 })] // ED Prefix (NEG)
            public void Prefix_ResetsTableReference(byte[] code)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, [.. code, 0x3c]); // code + INC A

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.A = 0x00;

                TestHelper.AdvanceTicks(cpu, 12);

                Assert.Equal(0x01, cpu.State.A);
            }

            [Fact]
            public void M1WaitStates_ExtendRequiredTStates()
            {
                var cpu = TestHelper.CreateCpu([0x00], pre: c =>
                {
                    c.FetchM1WaitStates = () => 1;
                });

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 5, pc: 0x0100, r: 0x00);

                // 2〜4 Tステート目：Rが進む
                for (var t = 2; t <= 4; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 5, pc: 0x0100, r: 0x01);
                }

                // 5 Tステート目：完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 5, pc: 0x0101, r: 0x01);
            }

            [Theory]
            [InlineData(0x03, 7)]
            [InlineData(0xc5, 12)]
            public void M1WaitStates_ExtendRequiredTStatesExcept4(byte opCode, int requiredTState)
            {
                var cpu = TestHelper.CreateCpu([opCode], pre: c =>
                {
                    c.FetchM1WaitStates = () => 1;
                });

                TestHelper.AdvanceTicks(cpu, requiredTState - 1);

                // 通常+1経過で次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 5, pc: 0x0101, r: 0x01);
            }

            [Fact]
            public void M1WaitStates_ExtendPrefixRequiredTStates()
            {
                var cpu = TestHelper.CreateCpu([0xdd, 0x09], pre: c =>
                {
                    c.FetchM1WaitStates = () => 1;
                });

                TestHelper.AdvanceTicks(cpu, 16);

                // 17 Tステート目：通常15+2経過で次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 5, pc: 0x0102, r: 0x02);
            }

            [Fact]
            public void M1WaitStates_ChangeWaitStates()
            {
                var cpu = TestHelper.CreateCpu([0x00], pre: c =>
                {
                    c.FetchM1WaitStates = () => 1;
                });

                TestHelper.AdvanceTicks(cpu, 2);
                cpu.FetchM1WaitStates = null;
                TestHelper.AdvanceTicks(cpu, 2);

                // 5 Tステート目：次のOpCodeFetchの必要Tステートが4になる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0101, r: 0x01);
            }

            public static TheoryData<byte> EdPrefixUnimplementedOpcode =>
                [
                    0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0a, 0x0b, 0x0c, 0x0d, 0x0e, 0x0f,
                    0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1a, 0x1b, 0x1c, 0x1d, 0x1e, 0x1f,
                    0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x29, 0x2a, 0x2b, 0x2c, 0x2d, 0x2e, 0x2f,
                    0x30, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39, 0x3a, 0x3b, 0x3c, 0x3d, 0x3e, 0x3f,
                    0x77, 0x7f,
                    0x80, 0x81, 0x82, 0x83, 0x84, 0x85, 0x86, 0x87, 0x88, 0x89, 0x8a, 0x8b, 0x8c, 0x8d, 0x8e, 0x8f,
                    0x90, 0x91, 0x92, 0x93, 0x94, 0x95, 0x96, 0x97, 0x98, 0x99, 0x9a, 0x9b, 0x9c, 0x9d, 0x9e, 0x9f,
                    0xa4, 0xa5, 0xa6, 0xa7, 0xac, 0xad, 0xae, 0xaf,
                    0xb4, 0xb5, 0xb6, 0xb7, 0xbc, 0xbd, 0xbe, 0xbf,
                    0xc0, 0xc1, 0xc2, 0xc3, 0xc4, 0xc5, 0xc6, 0xc7, 0xc8, 0xc9, 0xca, 0xcb, 0xcc, 0xcd, 0xce, 0xcf,
                    0xd0, 0xd1, 0xd2, 0xd3, 0xd4, 0xd5, 0xd6, 0xd7, 0xd8, 0xd9, 0xda, 0xdb, 0xdc, 0xdd, 0xde, 0xdf,
                    0xe0, 0xe1, 0xe2, 0xe3, 0xe4, 0xe5, 0xe6, 0xe7, 0xe8, 0xe9, 0xea, 0xeb, 0xec, 0xed, 0xee, 0xef,
                    0xf0, 0xf1, 0xf2, 0xf3, 0xf4, 0xf5, 0xf6, 0xf7, 0xf8, 0xf9, 0xfa, 0xfb, 0xfc, 0xfd, 0xfe, 0xff,
                ];

            [Theory]
            [MemberData(nameof(EdPrefixUnimplementedOpcode))]
            public void EdPrefixUnimplementedOpcode_NoOperation(byte code)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xed, code, 0x3c); // code + INC A

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1234;
                cpu.State.DE = 0x5678;
                cpu.State.HL = 0x9abc;
                cpu.State.AF = 0xdef0;
                cpu.State.AltBC = 0xfedc;
                cpu.State.AltDE = 0xfedc;
                cpu.State.AltHL = 0xfedc;
                cpu.State.AltAF = 0xfedc;
                cpu.State.IX = 0x1122;
                cpu.State.IY = 0x3344;
                cpu.State.SP = 0x5566;
                cpu.State.WZ = 0x7788;

                TestHelper.AdvanceTicks(cpu, 8);

                Assert.Equal(0x1234, cpu.State.BC);
                Assert.Equal(0x5678, cpu.State.DE);
                Assert.Equal(0x9abc, cpu.State.HL);
                Assert.Equal(0xdef0, cpu.State.AF);
                Assert.Equal(0xfedc, cpu.State.AltBC);
                Assert.Equal(0xfedc, cpu.State.AltDE);
                Assert.Equal(0xfedc, cpu.State.AltHL);
                Assert.Equal(0xfedc, cpu.State.AltAF);
                Assert.Equal(0x1122, cpu.State.IX);
                Assert.Equal(0x3344, cpu.State.IY);
                Assert.Equal(0x5566, cpu.State.SP);
                Assert.Equal(0x7788, cpu.State.WZ);
                Assert.Equal(0x0002, cpu.State.PC);
                Assert.Equal(0x02, cpu.State.R);

                TestHelper.AdvanceTicks(cpu, 4);

                Assert.Equal(0xdf, cpu.State.A);
            }

            [Theory]
            [InlineData(new byte[] { 0xdd, 0xed, 0x44 }, 12, 0xabbb, 0x0003, 0x03)]
            [InlineData(new byte[] { 0xfd, 0xed, 0x44 }, 12, 0xabbb, 0x0003, 0x03)]
            [InlineData(new byte[] { 0xdd, 0xdd, 0xed, 0x44 }, 16, 0xabbb, 0x0004, 0x04)]
            [InlineData(new byte[] { 0xdd, 0xfd, 0xed, 0x44 }, 16, 0xabbb, 0x0004, 0x04)]
            [InlineData(new byte[] { 0xfd, 0xdd, 0xfd, 0xed, 0x44 }, 20, 0xabbb, 0x0005, 0x05)]
            [InlineData(new byte[] { 0xdd, 0xed, 0x00 }, 12, 0x555a, 0x0003, 0x03)]
            public void ConsecutivePrefixes_ExecuteLastEdInstruction(
                byte[] code,
                int expectedTState,
                ushort expectedAF,
                ushort expectedPc,
                byte expectedR
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, code);
                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.AF = 0x555a;
                cpu.State.IX = 0x1122;
                cpu.State.IY = 0x3344;

                TestHelper.AdvanceTicks(cpu, expectedTState - 1);

                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: expectedPc, r: expectedR);
                Assert.Equal(expectedAF, cpu.State.AF);
                Assert.Equal(0x1122, cpu.State.IX);
                Assert.Equal(0x3344, cpu.State.IY);
            }

            [Theory]
            [InlineData(new byte[] { 0xdd, 0x00 }, 8, 0x555a, 0x0002, 0x02)] // NOP
            [InlineData(new byte[] { 0xfd, 0x00 }, 8, 0x555a, 0x0002, 0x02)] // NOP
            [InlineData(new byte[] { 0xdd, 0xdd, 0x00 }, 12, 0x555a, 0x0003, 0x03)] // NOP
            [InlineData(new byte[] { 0xdd, 0x3c }, 8, 0x5600, 0x0002, 0x02)] // INC A
            [InlineData(new byte[] { 0xfd, 0xdd, 0xfd, 0x78 }, 16, 0xfd5a, 0x0004, 0x04)] // LD A, B
            public void IndexTables_MappedMainTableOpcode(
                byte[] code,
                int expectedTState,
                ushort expectedAF,
                ushort expectedPc,
                byte expectedR
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, code);
                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = 0xfd;
                cpu.State.AF = 0x555a;
                cpu.State.IX = 0x1122;
                cpu.State.IY = 0x3344;

                TestHelper.AdvanceTicks(cpu, expectedTState - 1);

                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: expectedPc, r: expectedR);
                Assert.Equal(expectedAF, cpu.State.AF);
                Assert.Equal(0x1122, cpu.State.IX);
                Assert.Equal(0x3344, cpu.State.IY);
            }

            public static TheoryData<byte[], int, Action<Z80Cpu>?> DoesNotModifyFlagsCases =>
                new()
                {
                    // Main Table
                    { new byte[] { 0x00 }, 4, null }, // NOP
                    { new byte[] { 0x01, 0x34, 0x12 }, 10, null }, // LD BC, nn
                    { new byte[] { 0x02 }, 7, static c => c.State.BC = 0x0100 }, // LD (BC), A
                    { new byte[] { 0x03 }, 6, null }, // INC BC
                    { new byte[] { 0x06, 0xff }, 7, null }, // LD B, n
                    { new byte[] { 0x0a }, 7, static c => c.State.BC = 0x0100 }, // LD A, (BC)
                    { new byte[] { 0x0b }, 6, null }, // DEC BC
                    { new byte[] { 0x0e, 0xff }, 7, null }, // LD C, n
                    { new byte[] { 0x10, 0xfd }, 13, null }, // DJNZ e
                    { new byte[] { 0x11, 0x34, 0x12 }, 10, null }, // LD DE, nn
                    { new byte[] { 0x12 }, 7, static c => c.State.DE = 0x0100 }, // LD (DE), A
                    { new byte[] { 0x13 }, 6, null }, // INC DE
                    { new byte[] { 0x16, 0xff }, 7, null }, // LD D, n
                    { new byte[] { 0x18, 0x7f }, 12, null }, // JR e
                    { new byte[] { 0x1a }, 7, static c => c.State.DE = 0x0100 }, // LD A, (DE)
                    { new byte[] { 0x1b }, 6, null }, // DEC DE
                    { new byte[] { 0x1e, 0xff }, 7, null }, // LD E, n
                    { new byte[] { 0x20, 0x7f }, 12, null }, // JR NZ, e
                    { new byte[] { 0x21, 0x34, 0x12 }, 10, null }, // LD HL, nn
                    { new byte[] { 0x22, 0x00, 0x01 }, 16, null }, // LD (nn), HL
                    { new byte[] { 0x23 }, 6, null }, // INC HL
                    { new byte[] { 0x26, 0xff }, 7, null }, // LD H, n
                    { new byte[] { 0x28, 0x7f }, 12, null }, // JR Z, e
                    { new byte[] { 0x2a, 0x00, 0x01 }, 16, null }, // LD HL, (nn)
                    { new byte[] { 0x2b }, 6, null }, // DEC HL
                    { new byte[] { 0x2e, 0xff }, 7, null }, // LD L, n
                    { new byte[] { 0x30, 0x7f }, 12, null }, // JR NC, e
                    { new byte[] { 0x31, 0x34, 0x12 }, 10, null }, // LD SP, nn
                    { new byte[] { 0x32, 0x00, 0x01 }, 13, null }, // LD (nn), A
                    { new byte[] { 0x33 }, 6, null }, // INC SP
                    { new byte[] { 0x36, 0xff }, 10, static c => c.State.HL = 0x0100 }, // LD (HL), n
                    { new byte[] { 0x38, 0x7f }, 12, null }, // JR C, e
                    { new byte[] { 0x3a, 0x00, 0x01 }, 13, null }, // LD A, (nn)
                    { new byte[] { 0x3b }, 6, null }, // DEC SP
                    { new byte[] { 0x3e, 0xff }, 7, null }, // LD A, n
                    { new byte[] { 0x40 }, 4, null }, // LD B, B
                    { new byte[] { 0x41 }, 4, null }, // LD B, C
                    { new byte[] { 0x42 }, 4, null }, // LD B, D
                    { new byte[] { 0x43 }, 4, null }, // LD B, E
                    { new byte[] { 0x44 }, 4, null }, // LD B, H
                    { new byte[] { 0x45 }, 4, null }, // LD B, L
                    { new byte[] { 0x46 }, 7, static c => c.State.HL = 0x0100 }, // LD B, (HL)
                    { new byte[] { 0x47 }, 4, null }, // LD B, A
                    { new byte[] { 0x48 }, 4, null }, // LD C, B
                    { new byte[] { 0x49 }, 4, null }, // LD C, C
                    { new byte[] { 0x4a }, 4, null }, // LD C, D
                    { new byte[] { 0x4b }, 4, null }, // LD C, E
                    { new byte[] { 0x4c }, 4, null }, // LD C, H
                    { new byte[] { 0x4d }, 4, null }, // LD C, L
                    { new byte[] { 0x4e }, 7, static c => c.State.HL = 0x0100 }, // LD C, (HL)
                    { new byte[] { 0x4f }, 4, null }, // LD C, A
                    { new byte[] { 0x50 }, 4, null }, // LD D, B
                    { new byte[] { 0x51 }, 4, null }, // LD D, C
                    { new byte[] { 0x52 }, 4, null }, // LD D, D
                    { new byte[] { 0x53 }, 4, null }, // LD D, E
                    { new byte[] { 0x54 }, 4, null }, // LD D, H
                    { new byte[] { 0x55 }, 4, null }, // LD D, L
                    { new byte[] { 0x56 }, 7, static c => c.State.HL = 0x0100 }, // LD D, (HL)
                    { new byte[] { 0x57 }, 4, null }, // LD D, A
                    { new byte[] { 0x58 }, 4, null }, // LD E, B
                    { new byte[] { 0x59 }, 4, null }, // LD E, C
                    { new byte[] { 0x5a }, 4, null }, // LD E, D
                    { new byte[] { 0x5b }, 4, null }, // LD E, E
                    { new byte[] { 0x5c }, 4, null }, // LD E, H
                    { new byte[] { 0x5d }, 4, null }, // LD E, L
                    { new byte[] { 0x5e }, 7, static c => c.State.HL = 0x0100 }, // LD E, (HL)
                    { new byte[] { 0x5f }, 4, null }, // LD E, A
                    { new byte[] { 0x60 }, 4, null }, // LD H, B
                    { new byte[] { 0x61 }, 4, null }, // LD H, C
                    { new byte[] { 0x62 }, 4, null }, // LD H, D
                    { new byte[] { 0x63 }, 4, null }, // LD H, E
                    { new byte[] { 0x64 }, 4, null }, // LD H, H
                    { new byte[] { 0x65 }, 4, null }, // LD H, L
                    { new byte[] { 0x66 }, 7, static c => c.State.HL = 0x0100 }, // LD H, (HL)
                    { new byte[] { 0x67 }, 4, null }, // LD H, A
                    { new byte[] { 0x68 }, 4, null }, // LD L, B
                    { new byte[] { 0x69 }, 4, null }, // LD L, C
                    { new byte[] { 0x6a }, 4, null }, // LD L, D
                    { new byte[] { 0x6b }, 4, null }, // LD L, E
                    { new byte[] { 0x6c }, 4, null }, // LD L, H
                    { new byte[] { 0x6d }, 4, null }, // LD L, L
                    { new byte[] { 0x6e }, 7, static c => c.State.HL = 0x0100 }, // LD L, (HL)
                    { new byte[] { 0x6f }, 4, null }, // LD L, A
                    { new byte[] { 0x70 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), B
                    { new byte[] { 0x71 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), C
                    { new byte[] { 0x72 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), D
                    { new byte[] { 0x73 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), E
                    { new byte[] { 0x74 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), H
                    { new byte[] { 0x75 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), L
                    { new byte[] { 0x76 }, 4, null }, // HALT
                    { new byte[] { 0x77 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), A
                    { new byte[] { 0x78 }, 4, null }, // LD A, B
                    { new byte[] { 0x79 }, 4, null }, // LD A, C
                    { new byte[] { 0x7a }, 4, null }, // LD A, D
                    { new byte[] { 0x7b }, 4, null }, // LD A, E
                    { new byte[] { 0x7c }, 4, null }, // LD A, H
                    { new byte[] { 0x7d }, 4, null }, // LD A, L
                    { new byte[] { 0x7e }, 7, static c => c.State.HL = 0x0100 }, // LD A, (HL)
                    { new byte[] { 0x7f }, 4, null }, // LD A, A
                    { new byte[] { 0xc0 }, 11, static c => c.State.SP = 0xfffe }, // RET NZ
                    { new byte[] { 0xc1 }, 10, static c => c.State.SP = 0xfffe }, // POP BC
                    { new byte[] { 0xc2, 0x00, 0x01 }, 10, null }, // JP NZ, nn
                    { new byte[] { 0xc3, 0x00, 0x01 }, 10, null }, // JP nn
                    { new byte[] { 0xc4, 0x00, 0x01 }, 17, static c => c.State.SP = 0xffff }, // CALL NZ, nn
                    { new byte[] { 0xc5 }, 11, static c => c.State.SP = 0xffff }, // PUSH BC
                    { new byte[] { 0xc7 }, 11, static c => c.State.SP = 0xffff }, // RST 00H
                    { new byte[] { 0xc8 }, 11, static c => c.State.SP = 0xfffe }, // RET Z
                    { new byte[] { 0xc9 }, 11, static c => c.State.SP = 0xfffe }, // RET
                    { new byte[] { 0xca, 0x00, 0x01 }, 10, null }, // JP Z, nn
                    { new byte[] { 0xcc, 0x00, 0x01 }, 17, static c => c.State.SP = 0xffff }, // CALL Z, nn
                    { new byte[] { 0xcd, 0x00, 0x01 }, 17, static c => c.State.SP = 0xffff }, // CALL nn
                    { new byte[] { 0xcf }, 11, static c => c.State.SP = 0xffff }, // RST 08H
                    { new byte[] { 0xd0 }, 11, static c => c.State.SP = 0xfffe }, // RET NC
                    { new byte[] { 0xd1 }, 10, static c => c.State.SP = 0xfffe }, // POP DE
                    { new byte[] { 0xd2, 0x00, 0x01 }, 10, null }, // JP NC, nn
                    { new byte[] { 0xd3, 0x00 }, 11, null }, // OUT (n), A
                    { new byte[] { 0xd4, 0x00, 0x01 }, 17, static c => c.State.SP = 0xffff }, // CALL NC, nn
                    { new byte[] { 0xd5 }, 11, static c => c.State.SP = 0xffff }, // PUSH DE
                    { new byte[] { 0xd7 }, 11, static c => c.State.SP = 0xffff }, // RST 10H
                    { new byte[] { 0xd8 }, 11, static c => c.State.SP = 0xfffe }, // RET C
                    { new byte[] { 0xd9 }, 4, null }, // EXX
                    { new byte[] { 0xda, 0x00, 0x01 }, 10, null }, // JP C, nn
                    { new byte[] { 0xdb, 0x00 }, 11, null }, // IN A, (n)
                    { new byte[] { 0xdc, 0x00, 0x01 }, 17, static c => c.State.SP = 0xffff }, // CALL C, nn
                    { new byte[] { 0xdf }, 11, static c => c.State.SP = 0xffff }, // RST 18H
                    { new byte[] { 0xe0 }, 11, static c => c.State.SP = 0xfffe }, // RET PO
                    { new byte[] { 0xe1 }, 10, static c => c.State.SP = 0xfffe }, // POP HL
                    { new byte[] { 0xe2, 0x00, 0x01 }, 10, null }, // JP PO, nn
                    { new byte[] { 0xe3 }, 19, static c => c.State.SP = 0xfffe }, // EX (SP), HL
                    { new byte[] { 0xe4, 0x00, 0x01 }, 17, static c => c.State.SP = 0xffff }, // CALL PO, nn
                    { new byte[] { 0xe5 }, 11, static c => c.State.SP = 0xffff }, // PUSH HL
                    { new byte[] { 0xe7 }, 11, static c => c.State.SP = 0xffff }, // RST 20H
                    { new byte[] { 0xe8 }, 11, static c => c.State.SP = 0xfffe }, // RET PE
                    { new byte[] { 0xe9 }, 4, static c => c.State.HL = 0x0100 }, // JP (HL)
                    { new byte[] { 0xea, 0x00, 0x01 }, 10, null }, // JP PE, nn
                    { new byte[] { 0xeb }, 4, null }, // EX DE, HL
                    { new byte[] { 0xec, 0x00, 0x01 }, 17, static c => c.State.SP = 0xffff }, // CALL PE, nn
                    { new byte[] { 0xef }, 11, static c => c.State.SP = 0xffff }, // RST 28H
                    { new byte[] { 0xf0 }, 11, static c => c.State.SP = 0xfffe }, // RET P
                    { new byte[] { 0xf2, 0x00, 0x01 }, 10, null }, // JP P, nn
                    { new byte[] { 0xf3 }, 4, null }, // DI
                    { new byte[] { 0xf4, 0x00, 0x01 }, 17, static c => c.State.SP = 0xffff }, // CALL P, nn
                    { new byte[] { 0xf5 }, 11, static c => c.State.SP = 0xffff }, // PUSH AF
                    { new byte[] { 0xf7 }, 11, static c => c.State.SP = 0xffff }, // RST 30H
                    { new byte[] { 0xf8 }, 11, static c => c.State.SP = 0xfffe }, // RET N
                    { new byte[] { 0xf9 }, 6, null }, // LD SP, HL
                    { new byte[] { 0xfa, 0x00, 0x01 }, 10, null }, // JP N, nn
                    { new byte[] { 0xfb }, 4, null }, // EI
                    { new byte[] { 0xfc, 0x00, 0x01 }, 17, static c => c.State.SP = 0xffff }, // CALL N, nn
                    { new byte[] { 0xff }, 11, static c => c.State.SP = 0xffff }, // RST 38H
                    // CB Table
                    { new byte[] { 0xcb, 0x80 }, 8, null }, // RES 0, B
                    { new byte[] { 0xcb, 0x81 }, 8, null }, // RES 0, C
                    { new byte[] { 0xcb, 0x82 }, 8, null }, // RES 0, D
                    { new byte[] { 0xcb, 0x83 }, 8, null }, // RES 0, E
                    { new byte[] { 0xcb, 0x84 }, 8, null }, // RES 0, H
                    { new byte[] { 0xcb, 0x85 }, 8, null }, // RES 0, L
                    { new byte[] { 0xcb, 0x86 }, 15, static c => c.State.HL = 0x0100 }, // RES 0, (HL)
                    { new byte[] { 0xcb, 0x87 }, 8, null }, // RES 0, A
                    { new byte[] { 0xcb, 0x88 }, 8, null }, // RES 1, B
                    { new byte[] { 0xcb, 0x89 }, 8, null }, // RES 1, C
                    { new byte[] { 0xcb, 0x8a }, 8, null }, // RES 1, D
                    { new byte[] { 0xcb, 0x8b }, 8, null }, // RES 1, E
                    { new byte[] { 0xcb, 0x8c }, 8, null }, // RES 1, H
                    { new byte[] { 0xcb, 0x8d }, 8, null }, // RES 1, L
                    { new byte[] { 0xcb, 0x8e }, 15, static c => c.State.HL = 0x0100 }, // RES 1, (HL)
                    { new byte[] { 0xcb, 0x8f }, 8, null }, // RES 1, A
                    { new byte[] { 0xcb, 0x90 }, 8, null }, // RES 2, B
                    { new byte[] { 0xcb, 0x91 }, 8, null }, // RES 2, C
                    { new byte[] { 0xcb, 0x92 }, 8, null }, // RES 2, D
                    { new byte[] { 0xcb, 0x93 }, 8, null }, // RES 2, E
                    { new byte[] { 0xcb, 0x94 }, 8, null }, // RES 2, H
                    { new byte[] { 0xcb, 0x95 }, 8, null }, // RES 2, L
                    { new byte[] { 0xcb, 0x96 }, 15, static c => c.State.HL = 0x0100 }, // RES 2, (HL)
                    { new byte[] { 0xcb, 0x97 }, 8, null }, // RES 2, A
                    { new byte[] { 0xcb, 0x98 }, 8, null }, // RES 3, B
                    { new byte[] { 0xcb, 0x99 }, 8, null }, // RES 3, C
                    { new byte[] { 0xcb, 0x9a }, 8, null }, // RES 3, D
                    { new byte[] { 0xcb, 0x9b }, 8, null }, // RES 3, E
                    { new byte[] { 0xcb, 0x9c }, 8, null }, // RES 3, H
                    { new byte[] { 0xcb, 0x9d }, 8, null }, // RES 3, L
                    { new byte[] { 0xcb, 0x9e }, 15, static c => c.State.HL = 0x0100 }, // RES 3, (HL)
                    { new byte[] { 0xcb, 0x9f }, 8, null }, // RES 3, A
                    { new byte[] { 0xcb, 0xa0 }, 8, null }, // RES 4, B
                    { new byte[] { 0xcb, 0xa1 }, 8, null }, // RES 4, C
                    { new byte[] { 0xcb, 0xa2 }, 8, null }, // RES 4, D
                    { new byte[] { 0xcb, 0xa3 }, 8, null }, // RES 4, E
                    { new byte[] { 0xcb, 0xa4 }, 8, null }, // RES 4, H
                    { new byte[] { 0xcb, 0xa5 }, 8, null }, // RES 4, L
                    { new byte[] { 0xcb, 0xa6 }, 15, static c => c.State.HL = 0x0100 }, // RES 4, (HL)
                    { new byte[] { 0xcb, 0xa7 }, 8, null }, // RES 4, A
                    { new byte[] { 0xcb, 0xa8 }, 8, null }, // RES 5, B
                    { new byte[] { 0xcb, 0xa9 }, 8, null }, // RES 5, C
                    { new byte[] { 0xcb, 0xaa }, 8, null }, // RES 5, D
                    { new byte[] { 0xcb, 0xab }, 8, null }, // RES 5, E
                    { new byte[] { 0xcb, 0xac }, 8, null }, // RES 5, H
                    { new byte[] { 0xcb, 0xad }, 8, null }, // RES 5, L
                    { new byte[] { 0xcb, 0xae }, 15, static c => c.State.HL = 0x0100 }, // RES 5, (HL)
                    { new byte[] { 0xcb, 0xaf }, 8, null }, // RES 5, A
                    { new byte[] { 0xcb, 0xb0 }, 8, null }, // RES 6, B
                    { new byte[] { 0xcb, 0xb1 }, 8, null }, // RES 6, C
                    { new byte[] { 0xcb, 0xb2 }, 8, null }, // RES 6, D
                    { new byte[] { 0xcb, 0xb3 }, 8, null }, // RES 6, E
                    { new byte[] { 0xcb, 0xb4 }, 8, null }, // RES 6, H
                    { new byte[] { 0xcb, 0xb5 }, 8, null }, // RES 6, L
                    { new byte[] { 0xcb, 0xb6 }, 15, static c => c.State.HL = 0x0100 }, // RES 6, (HL)
                    { new byte[] { 0xcb, 0xb7 }, 8, null }, // RES 6, A
                    { new byte[] { 0xcb, 0xb8 }, 8, null }, // RES 7, B
                    { new byte[] { 0xcb, 0xb9 }, 8, null }, // RES 7, C
                    { new byte[] { 0xcb, 0xba }, 8, null }, // RES 7, D
                    { new byte[] { 0xcb, 0xbb }, 8, null }, // RES 7, E
                    { new byte[] { 0xcb, 0xbc }, 8, null }, // RES 7, H
                    { new byte[] { 0xcb, 0xbd }, 8, null }, // RES 7, L
                    { new byte[] { 0xcb, 0xbe }, 15, static c => c.State.HL = 0x0100 }, // RES 7, (HL)
                    { new byte[] { 0xcb, 0xbf }, 8, null }, // RES 7, A
                    { new byte[] { 0xcb, 0xc0 }, 8, null }, // SET 0, B
                    { new byte[] { 0xcb, 0xc1 }, 8, null }, // SET 0, C
                    { new byte[] { 0xcb, 0xc2 }, 8, null }, // SET 0, D
                    { new byte[] { 0xcb, 0xc3 }, 8, null }, // SET 0, E
                    { new byte[] { 0xcb, 0xc4 }, 8, null }, // SET 0, H
                    { new byte[] { 0xcb, 0xc5 }, 8, null }, // SET 0, L
                    { new byte[] { 0xcb, 0xc6 }, 15, static c => c.State.HL = 0x0100 }, // SET 0, (HL)
                    { new byte[] { 0xcb, 0xc7 }, 8, null }, // SET 0, A
                    { new byte[] { 0xcb, 0xc8 }, 8, null }, // SET 1, B
                    { new byte[] { 0xcb, 0xc9 }, 8, null }, // SET 1, C
                    { new byte[] { 0xcb, 0xca }, 8, null }, // SET 1, D
                    { new byte[] { 0xcb, 0xcb }, 8, null }, // SET 1, E
                    { new byte[] { 0xcb, 0xcc }, 8, null }, // SET 1, H
                    { new byte[] { 0xcb, 0xcd }, 8, null }, // SET 1, L
                    { new byte[] { 0xcb, 0xce }, 15, static c => c.State.HL = 0x0100 }, // SET 1, (HL)
                    { new byte[] { 0xcb, 0xcf }, 8, null }, // SET 1, A
                    { new byte[] { 0xcb, 0xd0 }, 8, null }, // SET 2, B
                    { new byte[] { 0xcb, 0xd1 }, 8, null }, // SET 2, C
                    { new byte[] { 0xcb, 0xd2 }, 8, null }, // SET 2, D
                    { new byte[] { 0xcb, 0xd3 }, 8, null }, // SET 2, E
                    { new byte[] { 0xcb, 0xd4 }, 8, null }, // SET 2, H
                    { new byte[] { 0xcb, 0xd5 }, 8, null }, // SET 2, L
                    { new byte[] { 0xcb, 0xd6 }, 15, static c => c.State.HL = 0x0100 }, // SET 2, (HL)
                    { new byte[] { 0xcb, 0xd7 }, 8, null }, // SET 2, A
                    { new byte[] { 0xcb, 0xd8 }, 8, null }, // SET 3, B
                    { new byte[] { 0xcb, 0xd9 }, 8, null }, // SET 3, C
                    { new byte[] { 0xcb, 0xda }, 8, null }, // SET 3, D
                    { new byte[] { 0xcb, 0xdb }, 8, null }, // SET 3, E
                    { new byte[] { 0xcb, 0xdc }, 8, null }, // SET 3, H
                    { new byte[] { 0xcb, 0xdd }, 8, null }, // SET 3, L
                    { new byte[] { 0xcb, 0xde }, 15, static c => c.State.HL = 0x0100 }, // SET 3, (HL)
                    { new byte[] { 0xcb, 0xdf }, 8, null }, // SET 3, A
                    { new byte[] { 0xcb, 0xe0 }, 8, null }, // SET 4, B
                    { new byte[] { 0xcb, 0xe1 }, 8, null }, // SET 4, C
                    { new byte[] { 0xcb, 0xe2 }, 8, null }, // SET 4, D
                    { new byte[] { 0xcb, 0xe3 }, 8, null }, // SET 4, E
                    { new byte[] { 0xcb, 0xe4 }, 8, null }, // SET 4, H
                    { new byte[] { 0xcb, 0xe5 }, 8, null }, // SET 4, L
                    { new byte[] { 0xcb, 0xe6 }, 15, static c => c.State.HL = 0x0100 }, // SET 4, (HL)
                    { new byte[] { 0xcb, 0xe7 }, 8, null }, // SET 4, A
                    { new byte[] { 0xcb, 0xe8 }, 8, null }, // SET 5, B
                    { new byte[] { 0xcb, 0xe9 }, 8, null }, // SET 5, C
                    { new byte[] { 0xcb, 0xea }, 8, null }, // SET 5, D
                    { new byte[] { 0xcb, 0xeb }, 8, null }, // SET 5, E
                    { new byte[] { 0xcb, 0xec }, 8, null }, // SET 5, H
                    { new byte[] { 0xcb, 0xed }, 8, null }, // SET 5, L
                    { new byte[] { 0xcb, 0xee }, 15, static c => c.State.HL = 0x0100 }, // SET 5, (HL)
                    { new byte[] { 0xcb, 0xef }, 8, null }, // SET 5, A
                    { new byte[] { 0xcb, 0xf0 }, 8, null }, // SET 6, B
                    { new byte[] { 0xcb, 0xf1 }, 8, null }, // SET 6, C
                    { new byte[] { 0xcb, 0xf2 }, 8, null }, // SET 6, D
                    { new byte[] { 0xcb, 0xf3 }, 8, null }, // SET 6, E
                    { new byte[] { 0xcb, 0xf4 }, 8, null }, // SET 6, H
                    { new byte[] { 0xcb, 0xf5 }, 8, null }, // SET 6, L
                    { new byte[] { 0xcb, 0xf6 }, 15, static c => c.State.HL = 0x0100 }, // SET 6, (HL)
                    { new byte[] { 0xcb, 0xf7 }, 8, null }, // SET 6, A
                    { new byte[] { 0xcb, 0xf8 }, 8, null }, // SET 7, B
                    { new byte[] { 0xcb, 0xf9 }, 8, null }, // SET 7, C
                    { new byte[] { 0xcb, 0xfa }, 8, null }, // SET 7, D
                    { new byte[] { 0xcb, 0xfb }, 8, null }, // SET 7, E
                    { new byte[] { 0xcb, 0xfc }, 8, null }, // SET 7, H
                    { new byte[] { 0xcb, 0xfd }, 8, null }, // SET 7, L
                    { new byte[] { 0xcb, 0xfe }, 15, static c => c.State.HL = 0x0100 }, // SET 7, (HL)
                    { new byte[] { 0xcb, 0xff }, 8, null }, // SET 7, A
                    // ED Table
                    { new byte[] { 0xed, 0x41 }, 12, null }, // OUT (C), B
                    { new byte[] { 0xed, 0x43, 0x00, 0x01 }, 20, null }, // LD (nn), BC
                    { new byte[] { 0xed, 0x45 }, 14, static c => c.State.SP = 0xfffe }, // RETN
                    { new byte[] { 0xed, 0x46 }, 8, null }, // IM 0
                    { new byte[] { 0xed, 0x47 }, 9, null }, // LD I, A
                    { new byte[] { 0xed, 0x49 }, 12, null }, // OUT (C), C
                    { new byte[] { 0xed, 0x4b, 0x00, 0x01 }, 20, null }, // LD BC, (nn)
                    { new byte[] { 0xed, 0x4d }, 14, static c => c.State.SP = 0xfffe }, // RETI
                    { new byte[] { 0xed, 0x4e }, 8, null }, // IM 0*
                    { new byte[] { 0xed, 0x4f }, 9, null }, // LD R, A
                    { new byte[] { 0xed, 0x51 }, 12, null }, // OUT (C), D
                    { new byte[] { 0xed, 0x53, 0x00, 0x01 }, 20, null }, // LD (nn), DE
                    { new byte[] { 0xed, 0x55 }, 14, static c => c.State.SP = 0xfffe }, // RETN*
                    { new byte[] { 0xed, 0x56 }, 8, null }, // IM 1
                    { new byte[] { 0xed, 0x59 }, 12, null }, // OUT (C), E
                    { new byte[] { 0xed, 0x5b, 0x00, 0x01 }, 20, null }, // LD DE, (nn)
                    { new byte[] { 0xed, 0x5d }, 14, static c => c.State.SP = 0xfffe }, // RETN*
                    { new byte[] { 0xed, 0x5e }, 8, null }, // IM 2
                    { new byte[] { 0xed, 0x61 }, 12, null }, // OUT (C), H
                    { new byte[] { 0xed, 0x63, 0x00, 0x01 }, 20, null }, // LD (nn), HL
                    { new byte[] { 0xed, 0x65 }, 14, static c => c.State.SP = 0xfffe }, // RETN*
                    { new byte[] { 0xed, 0x66 }, 8, null }, // IM 0*
                    { new byte[] { 0xed, 0x69 }, 12, null }, // OUT (C), L
                    { new byte[] { 0xed, 0x6b, 0x00, 0x01 }, 20, null }, // LD HL, (nn)
                    { new byte[] { 0xed, 0x6d }, 14, static c => c.State.SP = 0xfffe }, // RETN*
                    { new byte[] { 0xed, 0x6e }, 8, null }, // IM 0*
                    { new byte[] { 0xed, 0x71 }, 12, null }, // OUT (C), 0*
                    { new byte[] { 0xed, 0x73, 0x00, 0x01 }, 20, null }, // LD (nn), SP
                    { new byte[] { 0xed, 0x75 }, 14, static c => c.State.SP = 0xfffe }, // RETN*
                    { new byte[] { 0xed, 0x76 }, 8, null }, // IM 1
                    { new byte[] { 0xed, 0x79 }, 12, null }, // OUT (C), A
                    { new byte[] { 0xed, 0x7b, 0x00, 0x01 }, 20, null }, // LD SP, (nn)
                    { new byte[] { 0xed, 0x7d }, 14, static c => c.State.SP = 0xfffe }, // RETN*
                    { new byte[] { 0xed, 0x7e }, 8, null }, // IM 2
                    // DD Table
                    { new byte[] { 0xdd, 0x21, 0x34, 0x12 }, 14, null }, // LD IX, nn
                    { new byte[] { 0xdd, 0x22, 0x00, 0x01 }, 20, null }, // LD (nn), IX
                    { new byte[] { 0xdd, 0x23 }, 10, null }, // INC IX
                    { new byte[] { 0xdd, 0x26, 0x00 }, 11, null }, // LD IXH, n*
                    { new byte[] { 0xdd, 0x2a, 0x00, 0x01 }, 20, null }, // LD IX, (nn)
                    { new byte[] { 0xdd, 0x2b }, 10, null }, // DEC IX
                    { new byte[] { 0xdd, 0x2e, 0x00 }, 11, null }, // LD IXL, n*
                    { new byte[] { 0xdd, 0x36, 0x00, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD (IX+d), n
                    { new byte[] { 0xdd, 0x44 }, 8, null }, // LD B, IXh*
                    { new byte[] { 0xdd, 0x45 }, 8, null }, // LD B, IXl*
                    { new byte[] { 0xdd, 0x46, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD B, (IX+d)
                    { new byte[] { 0xdd, 0x4c }, 8, null }, // LD C, IXh*
                    { new byte[] { 0xdd, 0x4d }, 8, null }, // LD C, IXl*
                    { new byte[] { 0xdd, 0x4e, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD C, (IX+d)
                    { new byte[] { 0xdd, 0x54 }, 8, null }, // LD D, IXh*
                    { new byte[] { 0xdd, 0x55 }, 8, null }, // LD D, IXl*
                    { new byte[] { 0xdd, 0x56, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD D, (IX+d)
                    { new byte[] { 0xdd, 0x5c }, 8, null }, // LD E, IXh*
                    { new byte[] { 0xdd, 0x5d }, 8, null }, // LD E, IXl*
                    { new byte[] { 0xdd, 0x5e, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD E, (IX+d)
                    { new byte[] { 0xdd, 0x60 }, 8, null }, // LD IXh, B*
                    { new byte[] { 0xdd, 0x61 }, 8, null }, // LD IXh, C*
                    { new byte[] { 0xdd, 0x62 }, 8, null }, // LD IXh, D*
                    { new byte[] { 0xdd, 0x63 }, 8, null }, // LD IXh, E*
                    { new byte[] { 0xdd, 0x64 }, 8, null }, // LD IXh, IXh*
                    { new byte[] { 0xdd, 0x65 }, 8, null }, // LD IXh, IXl*
                    { new byte[] { 0xdd, 0x66, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD H, (IX+d)
                    { new byte[] { 0xdd, 0x67 }, 8, null }, // LD IXh, A*
                    { new byte[] { 0xdd, 0x68 }, 8, null }, // LD IXl, B*
                    { new byte[] { 0xdd, 0x69 }, 8, null }, // LD IXl, C*
                    { new byte[] { 0xdd, 0x6a }, 8, null }, // LD IXl, D*
                    { new byte[] { 0xdd, 0x6b }, 8, null }, // LD IXl, E*
                    { new byte[] { 0xdd, 0x6c }, 8, null }, // LD IXl, IXh*
                    { new byte[] { 0xdd, 0x6d }, 8, null }, // LD IXl, IXl*
                    { new byte[] { 0xdd, 0x6e, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD L, (IX+d)
                    { new byte[] { 0xdd, 0x6f }, 8, null }, // LD IXl, A*
                    { new byte[] { 0xdd, 0x70, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD (IX+d), B
                    { new byte[] { 0xdd, 0x71, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD (IX+d), C
                    { new byte[] { 0xdd, 0x72, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD (IX+d), D
                    { new byte[] { 0xdd, 0x73, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD (IX+d), E
                    { new byte[] { 0xdd, 0x74, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD (IX+d), H
                    { new byte[] { 0xdd, 0x75, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD (IX+d), L
                    { new byte[] { 0xdd, 0x77, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD (IX+d), A
                    { new byte[] { 0xdd, 0x7c }, 8, null }, // LD A, IXh*
                    { new byte[] { 0xdd, 0x7d }, 8, null }, // LD A, IXl*
                    { new byte[] { 0xdd, 0x7e, 0x00 }, 19, static c => c.State.IX = 0x0100 }, // LD A, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x80 }, 23, static c => c.State.IX = 0x0100 }, // RES 0, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x81 }, 23, static c => c.State.IX = 0x0100 }, // RES 0, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x82 }, 23, static c => c.State.IX = 0x0100 }, // RES 0, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x83 }, 23, static c => c.State.IX = 0x0100 }, // RES 0, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x84 }, 23, static c => c.State.IX = 0x0100 }, // RES 0, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x85 }, 23, static c => c.State.IX = 0x0100 }, // RES 0, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x86 }, 23, static c => c.State.IX = 0x0100 }, // RES 0, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x87 }, 23, static c => c.State.IX = 0x0100 }, // RES 0, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x88 }, 23, static c => c.State.IX = 0x0100 }, // RES 1, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x89 }, 23, static c => c.State.IX = 0x0100 }, // RES 1, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x8a }, 23, static c => c.State.IX = 0x0100 }, // RES 1, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x8b }, 23, static c => c.State.IX = 0x0100 }, // RES 1, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x8c }, 23, static c => c.State.IX = 0x0100 }, // RES 1, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x8d }, 23, static c => c.State.IX = 0x0100 }, // RES 1, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x8e }, 23, static c => c.State.IX = 0x0100 }, // RES 1, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x8f }, 23, static c => c.State.IX = 0x0100 }, // RES 1, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x90 }, 23, static c => c.State.IX = 0x0100 }, // RES 2, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x91 }, 23, static c => c.State.IX = 0x0100 }, // RES 2, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x92 }, 23, static c => c.State.IX = 0x0100 }, // RES 2, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x93 }, 23, static c => c.State.IX = 0x0100 }, // RES 2, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x94 }, 23, static c => c.State.IX = 0x0100 }, // RES 2, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x95 }, 23, static c => c.State.IX = 0x0100 }, // RES 2, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x96 }, 23, static c => c.State.IX = 0x0100 }, // RES 2, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x97 }, 23, static c => c.State.IX = 0x0100 }, // RES 2, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x98 }, 23, static c => c.State.IX = 0x0100 }, // RES 3, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x99 }, 23, static c => c.State.IX = 0x0100 }, // RES 3, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x9a }, 23, static c => c.State.IX = 0x0100 }, // RES 3, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x9b }, 23, static c => c.State.IX = 0x0100 }, // RES 3, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x9c }, 23, static c => c.State.IX = 0x0100 }, // RES 3, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x9d }, 23, static c => c.State.IX = 0x0100 }, // RES 3, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x9e }, 23, static c => c.State.IX = 0x0100 }, // RES 3, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0x9f }, 23, static c => c.State.IX = 0x0100 }, // RES 3, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xa0 }, 23, static c => c.State.IX = 0x0100 }, // RES 4, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xa1 }, 23, static c => c.State.IX = 0x0100 }, // RES 4, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xa2 }, 23, static c => c.State.IX = 0x0100 }, // RES 4, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xa3 }, 23, static c => c.State.IX = 0x0100 }, // RES 4, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xa4 }, 23, static c => c.State.IX = 0x0100 }, // RES 4, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xa5 }, 23, static c => c.State.IX = 0x0100 }, // RES 4, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xa6 }, 23, static c => c.State.IX = 0x0100 }, // RES 4, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xa7 }, 23, static c => c.State.IX = 0x0100 }, // RES 4, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xa8 }, 23, static c => c.State.IX = 0x0100 }, // RES 5, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xa9 }, 23, static c => c.State.IX = 0x0100 }, // RES 5, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xaa }, 23, static c => c.State.IX = 0x0100 }, // RES 5, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xab }, 23, static c => c.State.IX = 0x0100 }, // RES 5, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xac }, 23, static c => c.State.IX = 0x0100 }, // RES 5, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xad }, 23, static c => c.State.IX = 0x0100 }, // RES 5, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xae }, 23, static c => c.State.IX = 0x0100 }, // RES 5, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xaf }, 23, static c => c.State.IX = 0x0100 }, // RES 5, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xb0 }, 23, static c => c.State.IX = 0x0100 }, // RES 6, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xb1 }, 23, static c => c.State.IX = 0x0100 }, // RES 6, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xb2 }, 23, static c => c.State.IX = 0x0100 }, // RES 6, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xb3 }, 23, static c => c.State.IX = 0x0100 }, // RES 6, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xb4 }, 23, static c => c.State.IX = 0x0100 }, // RES 6, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xb5 }, 23, static c => c.State.IX = 0x0100 }, // RES 6, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xb6 }, 23, static c => c.State.IX = 0x0100 }, // RES 6, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xb7 }, 23, static c => c.State.IX = 0x0100 }, // RES 6, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xb8 }, 23, static c => c.State.IX = 0x0100 }, // RES 7, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xb9 }, 23, static c => c.State.IX = 0x0100 }, // RES 7, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xba }, 23, static c => c.State.IX = 0x0100 }, // RES 7, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xbb }, 23, static c => c.State.IX = 0x0100 }, // RES 7, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xbc }, 23, static c => c.State.IX = 0x0100 }, // RES 7, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xbd }, 23, static c => c.State.IX = 0x0100 }, // RES 7, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xbe }, 23, static c => c.State.IX = 0x0100 }, // RES 7, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xbf }, 23, static c => c.State.IX = 0x0100 }, // RES 7, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xc0 }, 23, static c => c.State.IX = 0x0100 }, // SET 0, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xc1 }, 23, static c => c.State.IX = 0x0100 }, // SET 0, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xc2 }, 23, static c => c.State.IX = 0x0100 }, // SET 0, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xc3 }, 23, static c => c.State.IX = 0x0100 }, // SET 0, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xc4 }, 23, static c => c.State.IX = 0x0100 }, // SET 0, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xc5 }, 23, static c => c.State.IX = 0x0100 }, // SET 0, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xc6 }, 23, static c => c.State.IX = 0x0100 }, // SET 0, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xc7 }, 23, static c => c.State.IX = 0x0100 }, // SET 0, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xc8 }, 23, static c => c.State.IX = 0x0100 }, // SET 1, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xc9 }, 23, static c => c.State.IX = 0x0100 }, // SET 1, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xca }, 23, static c => c.State.IX = 0x0100 }, // SET 1, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xcb }, 23, static c => c.State.IX = 0x0100 }, // SET 1, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xcc }, 23, static c => c.State.IX = 0x0100 }, // SET 1, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xcd }, 23, static c => c.State.IX = 0x0100 }, // SET 1, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xce }, 23, static c => c.State.IX = 0x0100 }, // SET 1, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xcf }, 23, static c => c.State.IX = 0x0100 }, // SET 1, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xd0 }, 23, static c => c.State.IX = 0x0100 }, // SET 2, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xd1 }, 23, static c => c.State.IX = 0x0100 }, // SET 2, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xd2 }, 23, static c => c.State.IX = 0x0100 }, // SET 2, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xd3 }, 23, static c => c.State.IX = 0x0100 }, // SET 2, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xd4 }, 23, static c => c.State.IX = 0x0100 }, // SET 2, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xd5 }, 23, static c => c.State.IX = 0x0100 }, // SET 2, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xd6 }, 23, static c => c.State.IX = 0x0100 }, // SET 2, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xd7 }, 23, static c => c.State.IX = 0x0100 }, // SET 2, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xd8 }, 23, static c => c.State.IX = 0x0100 }, // SET 3, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xd9 }, 23, static c => c.State.IX = 0x0100 }, // SET 3, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xda }, 23, static c => c.State.IX = 0x0100 }, // SET 3, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xdb }, 23, static c => c.State.IX = 0x0100 }, // SET 3, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xdc }, 23, static c => c.State.IX = 0x0100 }, // SET 3, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xdd }, 23, static c => c.State.IX = 0x0100 }, // SET 3, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xde }, 23, static c => c.State.IX = 0x0100 }, // SET 3, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xdf }, 23, static c => c.State.IX = 0x0100 }, // SET 3, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xe0 }, 23, static c => c.State.IX = 0x0100 }, // SET 4, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xe1 }, 23, static c => c.State.IX = 0x0100 }, // SET 4, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xe2 }, 23, static c => c.State.IX = 0x0100 }, // SET 4, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xe3 }, 23, static c => c.State.IX = 0x0100 }, // SET 4, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xe4 }, 23, static c => c.State.IX = 0x0100 }, // SET 4, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xe5 }, 23, static c => c.State.IX = 0x0100 }, // SET 4, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xe6 }, 23, static c => c.State.IX = 0x0100 }, // SET 4, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xe7 }, 23, static c => c.State.IX = 0x0100 }, // SET 4, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xe8 }, 23, static c => c.State.IX = 0x0100 }, // SET 5, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xe9 }, 23, static c => c.State.IX = 0x0100 }, // SET 5, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xea }, 23, static c => c.State.IX = 0x0100 }, // SET 5, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xeb }, 23, static c => c.State.IX = 0x0100 }, // SET 5, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xec }, 23, static c => c.State.IX = 0x0100 }, // SET 5, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xed }, 23, static c => c.State.IX = 0x0100 }, // SET 5, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xee }, 23, static c => c.State.IX = 0x0100 }, // SET 5, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xef }, 23, static c => c.State.IX = 0x0100 }, // SET 5, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xf0 }, 23, static c => c.State.IX = 0x0100 }, // SET 6, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xf1 }, 23, static c => c.State.IX = 0x0100 }, // SET 6, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xf2 }, 23, static c => c.State.IX = 0x0100 }, // SET 6, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xf3 }, 23, static c => c.State.IX = 0x0100 }, // SET 6, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xf4 }, 23, static c => c.State.IX = 0x0100 }, // SET 6, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xf5 }, 23, static c => c.State.IX = 0x0100 }, // SET 6, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xf6 }, 23, static c => c.State.IX = 0x0100 }, // SET 6, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xf7 }, 23, static c => c.State.IX = 0x0100 }, // SET 6, (IX+d), A*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xf8 }, 23, static c => c.State.IX = 0x0100 }, // SET 7, (IX+d), B*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xf9 }, 23, static c => c.State.IX = 0x0100 }, // SET 7, (IX+d), C*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xfa }, 23, static c => c.State.IX = 0x0100 }, // SET 7, (IX+d), D*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xfb }, 23, static c => c.State.IX = 0x0100 }, // SET 7, (IX+d), E*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xfc }, 23, static c => c.State.IX = 0x0100 }, // SET 7, (IX+d), H*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xfd }, 23, static c => c.State.IX = 0x0100 }, // SET 7, (IX+d), L*
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xfe }, 23, static c => c.State.IX = 0x0100 }, // SET 7, (IX+d)
                    { new byte[] { 0xdd, 0xcb, 0x00, 0xff }, 23, static c => c.State.IX = 0x0100 }, // SET 7, (IX+d), A*
                    { new byte[] { 0xdd, 0xe1 }, 14, static c => c.State.SP = 0xfffe }, // POP IX
                    { new byte[] { 0xdd, 0xe3 }, 23, static c => c.State.SP = 0xfffe }, // EX (SP), IX
                    { new byte[] { 0xdd, 0xe5 }, 15, static c => c.State.SP = 0xffff }, // PUSH IX
                    { new byte[] { 0xdd, 0xe9 }, 8, static c => c.State.IX = 0x0100 }, // JP (IX)
                    { new byte[] { 0xdd, 0xf9 }, 10, null }, // LD SP, IX
                    // FD Table
                    { new byte[] { 0xfd, 0x21, 0x34, 0x12 }, 14, null }, // LD IY, nn
                    { new byte[] { 0xfd, 0x22, 0x00, 0x01 }, 20, null }, // LD (nn), IY
                    { new byte[] { 0xfd, 0x23 }, 10, null }, // INC IY
                    { new byte[] { 0xfd, 0x26, 0x00 }, 11, null }, // LD IYH, n*
                    { new byte[] { 0xfd, 0x2a, 0x00, 0x01 }, 20, null }, // LD IY, (nn)
                    { new byte[] { 0xfd, 0x2b }, 10, null }, // DEC IY
                    { new byte[] { 0xfd, 0x2e, 0x00 }, 11, null }, // LD IYL, n*
                    { new byte[] { 0xfd, 0x36, 0x00, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD (IY+d), n
                    { new byte[] { 0xfd, 0x44 }, 8, null }, // LD B, IYh*
                    { new byte[] { 0xfd, 0x45 }, 8, null }, // LD B, IYl*
                    { new byte[] { 0xfd, 0x46, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD B, (IY+d)
                    { new byte[] { 0xfd, 0x4c }, 8, null }, // LD C, IYh*
                    { new byte[] { 0xfd, 0x4d }, 8, null }, // LD C, IYl*
                    { new byte[] { 0xfd, 0x4e, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD C, (IY+d)
                    { new byte[] { 0xfd, 0x54 }, 8, null }, // LD D, IYh*
                    { new byte[] { 0xfd, 0x55 }, 8, null }, // LD D, IYl*
                    { new byte[] { 0xfd, 0x56, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD D, (IY+d)
                    { new byte[] { 0xfd, 0x5c }, 8, null }, // LD E, IYh*
                    { new byte[] { 0xfd, 0x5d }, 8, null }, // LD E, IYl*
                    { new byte[] { 0xfd, 0x5e, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD E, (IY+d)
                    { new byte[] { 0xfd, 0x60 }, 8, null }, // LD IYh, B*
                    { new byte[] { 0xfd, 0x61 }, 8, null }, // LD IYh, C*
                    { new byte[] { 0xfd, 0x62 }, 8, null }, // LD IYh, D*
                    { new byte[] { 0xfd, 0x63 }, 8, null }, // LD IYh, E*
                    { new byte[] { 0xfd, 0x64 }, 8, null }, // LD IYh, IXh*
                    { new byte[] { 0xfd, 0x65 }, 8, null }, // LD IYh, IXl*
                    { new byte[] { 0xfd, 0x66, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD H, (IY+d)
                    { new byte[] { 0xfd, 0x67 }, 8, null }, // LD IYh, A*
                    { new byte[] { 0xfd, 0x68 }, 8, null }, // LD IYl, B*
                    { new byte[] { 0xfd, 0x69 }, 8, null }, // LD IYl, C*
                    { new byte[] { 0xfd, 0x6a }, 8, null }, // LD IYl, D*
                    { new byte[] { 0xfd, 0x6b }, 8, null }, // LD IYl, E*
                    { new byte[] { 0xfd, 0x6c }, 8, null }, // LD IYl, IXh*
                    { new byte[] { 0xfd, 0x6d }, 8, null }, // LD IYl, IXl*
                    { new byte[] { 0xfd, 0x6e, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD L, (IY+d)
                    { new byte[] { 0xfd, 0x6f }, 8, null }, // LD IYl, A*
                    { new byte[] { 0xfd, 0x7c }, 8, null }, // LD A, IYh*
                    { new byte[] { 0xfd, 0x7d }, 8, null }, // LD A, IYl*
                    { new byte[] { 0xfd, 0x7e, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD A, (IY+d)
                    { new byte[] { 0xfd, 0x70, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD (IY+d), B
                    { new byte[] { 0xfd, 0x71, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD (IY+d), C
                    { new byte[] { 0xfd, 0x72, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD (IY+d), D
                    { new byte[] { 0xfd, 0x73, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD (IY+d), E
                    { new byte[] { 0xfd, 0x74, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD (IY+d), H
                    { new byte[] { 0xfd, 0x75, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD (IY+d), L
                    { new byte[] { 0xfd, 0x77, 0x00 }, 19, static c => c.State.IY = 0x0100 }, // LD (IY+d), A
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x80 }, 23, static c => c.State.IY = 0x0100 }, // RES 0, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x81 }, 23, static c => c.State.IY = 0x0100 }, // RES 0, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x82 }, 23, static c => c.State.IY = 0x0100 }, // RES 0, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x83 }, 23, static c => c.State.IY = 0x0100 }, // RES 0, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x84 }, 23, static c => c.State.IY = 0x0100 }, // RES 0, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x85 }, 23, static c => c.State.IY = 0x0100 }, // RES 0, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x86 }, 23, static c => c.State.IY = 0x0100 }, // RES 0, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x87 }, 23, static c => c.State.IY = 0x0100 }, // RES 0, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x88 }, 23, static c => c.State.IY = 0x0100 }, // RES 1, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x89 }, 23, static c => c.State.IY = 0x0100 }, // RES 1, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x8a }, 23, static c => c.State.IY = 0x0100 }, // RES 1, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x8b }, 23, static c => c.State.IY = 0x0100 }, // RES 1, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x8c }, 23, static c => c.State.IY = 0x0100 }, // RES 1, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x8d }, 23, static c => c.State.IY = 0x0100 }, // RES 1, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x8e }, 23, static c => c.State.IY = 0x0100 }, // RES 1, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x8f }, 23, static c => c.State.IY = 0x0100 }, // RES 1, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x90 }, 23, static c => c.State.IY = 0x0100 }, // RES 2, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x91 }, 23, static c => c.State.IY = 0x0100 }, // RES 2, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x92 }, 23, static c => c.State.IY = 0x0100 }, // RES 2, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x93 }, 23, static c => c.State.IY = 0x0100 }, // RES 2, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x94 }, 23, static c => c.State.IY = 0x0100 }, // RES 2, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x95 }, 23, static c => c.State.IY = 0x0100 }, // RES 2, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x96 }, 23, static c => c.State.IY = 0x0100 }, // RES 2, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x97 }, 23, static c => c.State.IY = 0x0100 }, // RES 2, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x98 }, 23, static c => c.State.IY = 0x0100 }, // RES 3, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x99 }, 23, static c => c.State.IY = 0x0100 }, // RES 3, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x9a }, 23, static c => c.State.IY = 0x0100 }, // RES 3, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x9b }, 23, static c => c.State.IY = 0x0100 }, // RES 3, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x9c }, 23, static c => c.State.IY = 0x0100 }, // RES 3, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x9d }, 23, static c => c.State.IY = 0x0100 }, // RES 3, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x9e }, 23, static c => c.State.IY = 0x0100 }, // RES 3, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0x9f }, 23, static c => c.State.IY = 0x0100 }, // RES 3, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xa0 }, 23, static c => c.State.IY = 0x0100 }, // RES 4, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xa1 }, 23, static c => c.State.IY = 0x0100 }, // RES 4, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xa2 }, 23, static c => c.State.IY = 0x0100 }, // RES 4, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xa3 }, 23, static c => c.State.IY = 0x0100 }, // RES 4, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xa4 }, 23, static c => c.State.IY = 0x0100 }, // RES 4, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xa5 }, 23, static c => c.State.IY = 0x0100 }, // RES 4, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xa6 }, 23, static c => c.State.IY = 0x0100 }, // RES 4, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xa7 }, 23, static c => c.State.IY = 0x0100 }, // RES 4, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xa8 }, 23, static c => c.State.IY = 0x0100 }, // RES 5, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xa9 }, 23, static c => c.State.IY = 0x0100 }, // RES 5, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xaa }, 23, static c => c.State.IY = 0x0100 }, // RES 5, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xab }, 23, static c => c.State.IY = 0x0100 }, // RES 5, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xac }, 23, static c => c.State.IY = 0x0100 }, // RES 5, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xad }, 23, static c => c.State.IY = 0x0100 }, // RES 5, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xae }, 23, static c => c.State.IY = 0x0100 }, // RES 5, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xaf }, 23, static c => c.State.IY = 0x0100 }, // RES 5, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xb0 }, 23, static c => c.State.IY = 0x0100 }, // RES 6, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xb1 }, 23, static c => c.State.IY = 0x0100 }, // RES 6, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xb2 }, 23, static c => c.State.IY = 0x0100 }, // RES 6, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xb3 }, 23, static c => c.State.IY = 0x0100 }, // RES 6, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xb4 }, 23, static c => c.State.IY = 0x0100 }, // RES 6, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xb5 }, 23, static c => c.State.IY = 0x0100 }, // RES 6, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xb6 }, 23, static c => c.State.IY = 0x0100 }, // RES 6, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xb7 }, 23, static c => c.State.IY = 0x0100 }, // RES 6, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xb8 }, 23, static c => c.State.IY = 0x0100 }, // RES 7, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xb9 }, 23, static c => c.State.IY = 0x0100 }, // RES 7, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xba }, 23, static c => c.State.IY = 0x0100 }, // RES 7, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xbb }, 23, static c => c.State.IY = 0x0100 }, // RES 7, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xbc }, 23, static c => c.State.IY = 0x0100 }, // RES 7, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xbd }, 23, static c => c.State.IY = 0x0100 }, // RES 7, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xbe }, 23, static c => c.State.IY = 0x0100 }, // RES 7, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xbf }, 23, static c => c.State.IY = 0x0100 }, // RES 7, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xc0 }, 23, static c => c.State.IY = 0x0100 }, // SET 0, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xc1 }, 23, static c => c.State.IY = 0x0100 }, // SET 0, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xc2 }, 23, static c => c.State.IY = 0x0100 }, // SET 0, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xc3 }, 23, static c => c.State.IY = 0x0100 }, // SET 0, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xc4 }, 23, static c => c.State.IY = 0x0100 }, // SET 0, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xc5 }, 23, static c => c.State.IY = 0x0100 }, // SET 0, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xc6 }, 23, static c => c.State.IY = 0x0100 }, // SET 0, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xc7 }, 23, static c => c.State.IY = 0x0100 }, // SET 0, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xc8 }, 23, static c => c.State.IY = 0x0100 }, // SET 1, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xc9 }, 23, static c => c.State.IY = 0x0100 }, // SET 1, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xca }, 23, static c => c.State.IY = 0x0100 }, // SET 1, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xcb }, 23, static c => c.State.IY = 0x0100 }, // SET 1, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xcc }, 23, static c => c.State.IY = 0x0100 }, // SET 1, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xcd }, 23, static c => c.State.IY = 0x0100 }, // SET 1, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xce }, 23, static c => c.State.IY = 0x0100 }, // SET 1, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xcf }, 23, static c => c.State.IY = 0x0100 }, // SET 1, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xd0 }, 23, static c => c.State.IY = 0x0100 }, // SET 2, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xd1 }, 23, static c => c.State.IY = 0x0100 }, // SET 2, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xd2 }, 23, static c => c.State.IY = 0x0100 }, // SET 2, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xd3 }, 23, static c => c.State.IY = 0x0100 }, // SET 2, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xd4 }, 23, static c => c.State.IY = 0x0100 }, // SET 2, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xd5 }, 23, static c => c.State.IY = 0x0100 }, // SET 2, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xd6 }, 23, static c => c.State.IY = 0x0100 }, // SET 2, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xd7 }, 23, static c => c.State.IY = 0x0100 }, // SET 2, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xd8 }, 23, static c => c.State.IY = 0x0100 }, // SET 3, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xd9 }, 23, static c => c.State.IY = 0x0100 }, // SET 3, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xda }, 23, static c => c.State.IY = 0x0100 }, // SET 3, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xdb }, 23, static c => c.State.IY = 0x0100 }, // SET 3, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xdc }, 23, static c => c.State.IY = 0x0100 }, // SET 3, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xdd }, 23, static c => c.State.IY = 0x0100 }, // SET 3, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xde }, 23, static c => c.State.IY = 0x0100 }, // SET 3, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xdf }, 23, static c => c.State.IY = 0x0100 }, // SET 3, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xe0 }, 23, static c => c.State.IY = 0x0100 }, // SET 4, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xe1 }, 23, static c => c.State.IY = 0x0100 }, // SET 4, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xe2 }, 23, static c => c.State.IY = 0x0100 }, // SET 4, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xe3 }, 23, static c => c.State.IY = 0x0100 }, // SET 4, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xe4 }, 23, static c => c.State.IY = 0x0100 }, // SET 4, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xe5 }, 23, static c => c.State.IY = 0x0100 }, // SET 4, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xe6 }, 23, static c => c.State.IY = 0x0100 }, // SET 4, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xe7 }, 23, static c => c.State.IY = 0x0100 }, // SET 4, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xe8 }, 23, static c => c.State.IY = 0x0100 }, // SET 5, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xe9 }, 23, static c => c.State.IY = 0x0100 }, // SET 5, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xea }, 23, static c => c.State.IY = 0x0100 }, // SET 5, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xeb }, 23, static c => c.State.IY = 0x0100 }, // SET 5, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xec }, 23, static c => c.State.IY = 0x0100 }, // SET 5, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xed }, 23, static c => c.State.IY = 0x0100 }, // SET 5, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xee }, 23, static c => c.State.IY = 0x0100 }, // SET 5, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xef }, 23, static c => c.State.IY = 0x0100 }, // SET 5, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xf0 }, 23, static c => c.State.IY = 0x0100 }, // SET 6, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xf1 }, 23, static c => c.State.IY = 0x0100 }, // SET 6, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xf2 }, 23, static c => c.State.IY = 0x0100 }, // SET 6, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xf3 }, 23, static c => c.State.IY = 0x0100 }, // SET 6, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xf4 }, 23, static c => c.State.IY = 0x0100 }, // SET 6, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xf5 }, 23, static c => c.State.IY = 0x0100 }, // SET 6, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xf6 }, 23, static c => c.State.IY = 0x0100 }, // SET 6, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xf7 }, 23, static c => c.State.IY = 0x0100 }, // SET 6, (IY+d), A*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xf8 }, 23, static c => c.State.IY = 0x0100 }, // SET 7, (IY+d), B*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xf9 }, 23, static c => c.State.IY = 0x0100 }, // SET 7, (IY+d), C*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xfa }, 23, static c => c.State.IY = 0x0100 }, // SET 7, (IY+d), D*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xfb }, 23, static c => c.State.IY = 0x0100 }, // SET 7, (IY+d), E*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xfc }, 23, static c => c.State.IY = 0x0100 }, // SET 7, (IY+d), H*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xfd }, 23, static c => c.State.IY = 0x0100 }, // SET 7, (IY+d), L*
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xfe }, 23, static c => c.State.IY = 0x0100 }, // SET 7, (IY+d)
                    { new byte[] { 0xfd, 0xcb, 0x00, 0xff }, 23, static c => c.State.IY = 0x0100 }, // SET 7, (IY+d), A*
                    { new byte[] { 0xfd, 0xe1 }, 14, static c => c.State.SP = 0xfffe }, // POP IY
                    { new byte[] { 0xfd, 0xe3 }, 23, static c => c.State.SP = 0xfffe }, // EX (SP), IY
                    { new byte[] { 0xfd, 0xe5 }, 15, static c => c.State.SP = 0xffff }, // PUSH IY
                    { new byte[] { 0xfd, 0xe9 }, 8, static c => c.State.IY = 0x0100 }, // JP (IY)
                    { new byte[] { 0xfd, 0xf9 }, 10, null }, // LD SP, IY
                };

            [Theory]
            [MemberData(nameof(DoesNotModifyFlagsCases))]
            public void Instruction_DoesNotModifyFlags(byte[] code, int tStates, Action<Z80Cpu>? initialize = null)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, code);

                var cpu = new Z80Cpu(bus, bus);

                for (var i = 0; i <= 255; i++)
                {
                    cpu.Reset();
                    initialize?.Invoke(cpu);
                    cpu.State.F = (byte)i;

                    TestHelper.AdvanceTicks(cpu, tStates);
                    Assert.Equal(i, cpu.State.F);
                }

                for (ushort i = 0; i < code.Length; i++)
                {
                    Assert.Equal(code[i], bus.ReadByte(i));
                }
            }

            public static TheoryData<byte[], int, Action<Z80Cpu>?> DoesNotModifyWzCases =>
                new()
                {
                    // Main Table
                    { new byte[] { 0x00 }, 4, null }, // NOP
                    { new byte[] { 0x01, 0x34, 0x12 }, 10, null }, // LD BC, nn
                    { new byte[] { 0x03 }, 6, null }, // INC BC
                    { new byte[] { 0x04 }, 4, null }, // INC B
                    { new byte[] { 0x05 }, 4, null }, // DEC B
                    { new byte[] { 0x06, 0xff }, 7, null }, // LD B, n
                    { new byte[] { 0x07 }, 4, null }, // RLCA
                    { new byte[] { 0x08 }, 4, null }, // EX AF, AF'
                    { new byte[] { 0x0b }, 6, null }, // DEC BC
                    { new byte[] { 0x0c }, 4, null }, // INC C
                    { new byte[] { 0x0d }, 4, null }, // DEC C
                    { new byte[] { 0x0e, 0xff }, 7, null }, // LD C, n
                    { new byte[] { 0x0f }, 4, null }, // RRCA
                    { new byte[] { 0x11, 0x34, 0x12 }, 10, null }, // LD DE, nn
                    { new byte[] { 0x13 }, 6, null }, // INC DE
                    { new byte[] { 0x14 }, 4, null }, // INC D
                    { new byte[] { 0x15 }, 4, null }, // DEC D
                    { new byte[] { 0x16, 0xff }, 7, null }, // LD D, n
                    { new byte[] { 0x17 }, 4, null }, // RLA
                    { new byte[] { 0x1b }, 6, null }, // DEC DE
                    { new byte[] { 0x1c }, 4, null }, // INC E
                    { new byte[] { 0x1d }, 4, null }, // DEC E
                    { new byte[] { 0x1e, 0xff }, 7, null }, // LD E, n
                    { new byte[] { 0x1f }, 4, null }, // RRA
                    { new byte[] { 0x21, 0x34, 0x12 }, 10, null }, // LD HL, nn
                    { new byte[] { 0x23 }, 6, null }, // INC HL
                    { new byte[] { 0x24 }, 4, null }, // INC H
                    { new byte[] { 0x25 }, 4, null }, // DEC H
                    { new byte[] { 0x26, 0xff }, 7, null }, // LD H, n
                    { new byte[] { 0x27 }, 4, null }, // DAA
                    { new byte[] { 0x2b }, 6, null }, // DEC HL
                    { new byte[] { 0x2c }, 4, null }, // INC L
                    { new byte[] { 0x2d }, 4, null }, // DEC L
                    { new byte[] { 0x2e, 0xff }, 7, null }, // LD L, n
                    { new byte[] { 0x2f }, 4, null }, // CPL
                    { new byte[] { 0x31, 0x34, 0x12 }, 10, null }, // LD SP, nn
                    { new byte[] { 0x33 }, 6, null }, // INC SP
                    { new byte[] { 0x34 }, 11, static c => c.State.HL = 0x0100 }, // INC (HL)
                    { new byte[] { 0x35 }, 11, static c => c.State.HL = 0x0100 }, // DEC (HL)
                    { new byte[] { 0x36, 0xff }, 10, static c => c.State.HL = 0x0100 }, // LD (HL), n
                    { new byte[] { 0x37 }, 4, null }, // SCF
                    { new byte[] { 0x3b }, 6, null }, // DEC SP
                    { new byte[] { 0x3c }, 4, null }, // INC A
                    { new byte[] { 0x3d }, 4, null }, // DEC A
                    { new byte[] { 0x3e, 0xff }, 7, null }, // LD A, n
                    { new byte[] { 0x3f }, 4, null }, // CCF
                    { new byte[] { 0x40 }, 4, null }, // LD B, B
                    { new byte[] { 0x41 }, 4, null }, // LD B, C
                    { new byte[] { 0x42 }, 4, null }, // LD B, D
                    { new byte[] { 0x43 }, 4, null }, // LD B, E
                    { new byte[] { 0x44 }, 4, null }, // LD B, H
                    { new byte[] { 0x45 }, 4, null }, // LD B, L
                    { new byte[] { 0x46 }, 7, static c => c.State.HL = 0x0100 }, // LD B, (HL)
                    { new byte[] { 0x47 }, 4, null }, // LD B, A
                    { new byte[] { 0x48 }, 4, null }, // LD C, B
                    { new byte[] { 0x49 }, 4, null }, // LD C, C
                    { new byte[] { 0x4a }, 4, null }, // LD C, D
                    { new byte[] { 0x4b }, 4, null }, // LD C, E
                    { new byte[] { 0x4c }, 4, null }, // LD C, H
                    { new byte[] { 0x4d }, 4, null }, // LD C, L
                    { new byte[] { 0x4e }, 7, static c => c.State.HL = 0x0100 }, // LD C, (HL)
                    { new byte[] { 0x4f }, 4, null }, // LD C, A
                    { new byte[] { 0x50 }, 4, null }, // LD D, B
                    { new byte[] { 0x51 }, 4, null }, // LD D, C
                    { new byte[] { 0x52 }, 4, null }, // LD D, D
                    { new byte[] { 0x53 }, 4, null }, // LD D, E
                    { new byte[] { 0x54 }, 4, null }, // LD D, H
                    { new byte[] { 0x55 }, 4, null }, // LD D, L
                    { new byte[] { 0x56 }, 7, static c => c.State.HL = 0x0100 }, // LD D, (HL)
                    { new byte[] { 0x57 }, 4, null }, // LD D, A
                    { new byte[] { 0x58 }, 4, null }, // LD E, B
                    { new byte[] { 0x59 }, 4, null }, // LD E, C
                    { new byte[] { 0x5a }, 4, null }, // LD E, D
                    { new byte[] { 0x5b }, 4, null }, // LD E, E
                    { new byte[] { 0x5c }, 4, null }, // LD E, H
                    { new byte[] { 0x5d }, 4, null }, // LD E, L
                    { new byte[] { 0x5e }, 7, static c => c.State.HL = 0x0100 }, // LD E, (HL)
                    { new byte[] { 0x5f }, 4, null }, // LD E, A
                    { new byte[] { 0x60 }, 4, null }, // LD H, B
                    { new byte[] { 0x61 }, 4, null }, // LD H, C
                    { new byte[] { 0x62 }, 4, null }, // LD H, D
                    { new byte[] { 0x63 }, 4, null }, // LD H, E
                    { new byte[] { 0x64 }, 4, null }, // LD H, H
                    { new byte[] { 0x65 }, 4, null }, // LD H, L
                    { new byte[] { 0x66 }, 7, static c => c.State.HL = 0x0100 }, // LD H, (HL)
                    { new byte[] { 0x67 }, 4, null }, // LD H, A
                    { new byte[] { 0x68 }, 4, null }, // LD L, B
                    { new byte[] { 0x69 }, 4, null }, // LD L, C
                    { new byte[] { 0x6a }, 4, null }, // LD L, D
                    { new byte[] { 0x6b }, 4, null }, // LD L, E
                    { new byte[] { 0x6c }, 4, null }, // LD L, H
                    { new byte[] { 0x6d }, 4, null }, // LD L, L
                    { new byte[] { 0x6e }, 7, static c => c.State.HL = 0x0100 }, // LD L, (HL)
                    { new byte[] { 0x6f }, 4, null }, // LD L, A
                    { new byte[] { 0x70 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), B
                    { new byte[] { 0x71 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), C
                    { new byte[] { 0x72 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), D
                    { new byte[] { 0x73 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), E
                    { new byte[] { 0x74 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), H
                    { new byte[] { 0x75 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), L
                    { new byte[] { 0x77 }, 7, static c => c.State.HL = 0x0100 }, // LD (HL), A
                    { new byte[] { 0x78 }, 4, null }, // LD A, B
                    { new byte[] { 0x79 }, 4, null }, // LD A, C
                    { new byte[] { 0x7a }, 4, null }, // LD A, D
                    { new byte[] { 0x7b }, 4, null }, // LD A, E
                    { new byte[] { 0x7c }, 4, null }, // LD A, H
                    { new byte[] { 0x7d }, 4, null }, // LD A, L
                    { new byte[] { 0x7e }, 7, static c => c.State.HL = 0x0100 }, // LD A, (HL)
                    { new byte[] { 0x7f }, 4, null }, // LD A, A
                    { new byte[] { 0x80 }, 4, null }, // ADD A, B
                    { new byte[] { 0x81 }, 4, null }, // ADD A, C
                    { new byte[] { 0x82 }, 4, null }, // ADD A, D
                    { new byte[] { 0x83 }, 4, null }, // ADD A, E
                    { new byte[] { 0x84 }, 4, null }, // ADD A, H
                    { new byte[] { 0x85 }, 4, null }, // ADD A, L
                    { new byte[] { 0x86 }, 7, static c => c.State.HL = 0x0100 }, // ADD A, (HL)
                    { new byte[] { 0x87 }, 4, null }, // ADD A, A
                    { new byte[] { 0x88 }, 4, null }, // ADC A, B
                    { new byte[] { 0x89 }, 4, null }, // ADC A, C
                    { new byte[] { 0x8a }, 4, null }, // ADC A, D
                    { new byte[] { 0x8b }, 4, null }, // ADC A, E
                    { new byte[] { 0x8c }, 4, null }, // ADC A, H
                    { new byte[] { 0x8d }, 4, null }, // ADC A, L
                    { new byte[] { 0x8e }, 7, static c => c.State.HL = 0x0100 }, // ADC A, (HL)
                    { new byte[] { 0x8f }, 4, null }, // ADC A, A
                    { new byte[] { 0x90 }, 4, null }, // SUB B
                    { new byte[] { 0x91 }, 4, null }, // SUB C
                    { new byte[] { 0x92 }, 4, null }, // SUB D
                    { new byte[] { 0x93 }, 4, null }, // SUB E
                    { new byte[] { 0x94 }, 4, null }, // SUB H
                    { new byte[] { 0x95 }, 4, null }, // SUB L
                    { new byte[] { 0x96 }, 7, static c => c.State.HL = 0x0100 }, // SUB (HL)
                    { new byte[] { 0x97 }, 4, null }, // SUB A
                    { new byte[] { 0x98 }, 4, null }, // SBC A, B
                    { new byte[] { 0x99 }, 4, null }, // SBC A, C
                    { new byte[] { 0x9a }, 4, null }, // SBC A, D
                    { new byte[] { 0x9b }, 4, null }, // SBC A, E
                    { new byte[] { 0x9c }, 4, null }, // SBC A, H
                    { new byte[] { 0x9d }, 4, null }, // SBC A, L
                    { new byte[] { 0x9e }, 7, static c => c.State.HL = 0x0100 }, // SBC A, (HL)
                    { new byte[] { 0x9f }, 4, null }, // SBC A, A
                    { new byte[] { 0xa0 }, 4, null }, // AND B
                    { new byte[] { 0xa1 }, 4, null }, // AND C
                    { new byte[] { 0xa2 }, 4, null }, // AND D
                    { new byte[] { 0xa3 }, 4, null }, // AND E
                    { new byte[] { 0xa4 }, 4, null }, // AND H
                    { new byte[] { 0xa5 }, 4, null }, // AND L
                    { new byte[] { 0xa6 }, 7, static c => c.State.HL = 0x0100 }, // AND (HL)
                    { new byte[] { 0xa7 }, 4, null }, // AND A
                    { new byte[] { 0xa8 }, 4, null }, // XOR B
                    { new byte[] { 0xa9 }, 4, null }, // XOR C
                    { new byte[] { 0xaa }, 4, null }, // XOR D
                    { new byte[] { 0xab }, 4, null }, // XOR E
                    { new byte[] { 0xac }, 4, null }, // XOR H
                    { new byte[] { 0xad }, 4, null }, // XOR L
                    { new byte[] { 0xae }, 7, static c => c.State.HL = 0x0100 }, // XOR (HL)
                    { new byte[] { 0xaf }, 4, null }, // XOR A
                    { new byte[] { 0xb0 }, 4, null }, // OR B
                    { new byte[] { 0xb1 }, 4, null }, // OR C
                    { new byte[] { 0xb2 }, 4, null }, // OR D
                    { new byte[] { 0xb3 }, 4, null }, // OR E
                    { new byte[] { 0xb4 }, 4, null }, // OR H
                    { new byte[] { 0xb5 }, 4, null }, // OR L
                    { new byte[] { 0xb6 }, 7, static c => c.State.HL = 0x0100 }, // OR (HL)
                    { new byte[] { 0xb7 }, 4, null }, // OR A
                    { new byte[] { 0xb8 }, 4, null }, // CP B
                    { new byte[] { 0xb9 }, 4, null }, // CP C
                    { new byte[] { 0xba }, 4, null }, // CP D
                    { new byte[] { 0xbb }, 4, null }, // CP E
                    { new byte[] { 0xbc }, 4, null }, // CP H
                    { new byte[] { 0xbd }, 4, null }, // CP L
                    { new byte[] { 0xbe }, 7, static c => c.State.HL = 0x0100 }, // CP (HL)
                    { new byte[] { 0xbf }, 4, null }, // CP A
                    { new byte[] { 0xc1 }, 10, static c => c.State.SP = 0xfffe }, // POP BC
                    { new byte[] { 0xc5 }, 11, static c => c.State.SP = 0xffff }, // PUSH BC
                    { new byte[] { 0xc6, 0x00 }, 7, null }, // ADD A, n
                    { new byte[] { 0xce, 0x00 }, 7, null }, // ADC A, n
                    { new byte[] { 0xd1 }, 10, static c => c.State.SP = 0xfffe }, // POP DE
                    { new byte[] { 0xd5 }, 11, static c => c.State.SP = 0xffff }, // PUSH DE
                    { new byte[] { 0xd6, 0x00 }, 7, null }, // SUB n
                    { new byte[] { 0xd9 }, 4, null }, // EXX
                    { new byte[] { 0xde, 0x00 }, 7, null }, // SBC A, n
                    { new byte[] { 0xe1 }, 10, static c => c.State.SP = 0xfffe }, // POP HL
                    { new byte[] { 0xe5 }, 11, static c => c.State.SP = 0xffff }, // PUSH HL
                    { new byte[] { 0xe6, 0x00 }, 7, null }, // AND n
                    { new byte[] { 0xe9 }, 4, static c => c.State.HL = 0x0100 }, // JP (HL)
                    { new byte[] { 0xeb }, 4, null }, // EX DE, HL
                    { new byte[] { 0xee, 0x00 }, 7, null }, // XOR n
                    { new byte[] { 0xf1 }, 10, static c => c.State.SP = 0xfffe }, // POP AF
                    { new byte[] { 0xf3 }, 4, null }, // DI
                    { new byte[] { 0xf5 }, 11, static c => c.State.SP = 0xffff }, // PUSH AF
                    { new byte[] { 0xf6, 0x00 }, 7, null }, // OR n
                    { new byte[] { 0xf9 }, 6, null }, // LD SP, HL
                    { new byte[] { 0xfb }, 4, null }, // EI
                    { new byte[] { 0xfe, 0x00 }, 7, null }, // CP n
                    // CB Table
                    { new byte[] { 0xcb, 0x00 }, 8, null }, // RLC B
                    { new byte[] { 0xcb, 0x01 }, 8, null }, // RLC C
                    { new byte[] { 0xcb, 0x02 }, 8, null }, // RLC D
                    { new byte[] { 0xcb, 0x03 }, 8, null }, // RLC E
                    { new byte[] { 0xcb, 0x04 }, 8, null }, // RLC H
                    { new byte[] { 0xcb, 0x05 }, 8, null }, // RLC L
                    { new byte[] { 0xcb, 0x06 }, 15, static c => c.State.HL = 0x0100 }, // RLC (HL)
                    { new byte[] { 0xcb, 0x07 }, 8, null }, // RLC A
                    { new byte[] { 0xcb, 0x08 }, 8, null }, // RRC B
                    { new byte[] { 0xcb, 0x09 }, 8, null }, // RRC C
                    { new byte[] { 0xcb, 0x0a }, 8, null }, // RRC D
                    { new byte[] { 0xcb, 0x0b }, 8, null }, // RRC E
                    { new byte[] { 0xcb, 0x0c }, 8, null }, // RRC H
                    { new byte[] { 0xcb, 0x0d }, 8, null }, // RRC L
                    { new byte[] { 0xcb, 0x0e }, 15, static c => c.State.HL = 0x0100 }, // RRC (HL)
                    { new byte[] { 0xcb, 0x0f }, 8, null }, // RRC A
                    { new byte[] { 0xcb, 0x10 }, 8, null }, // RL B
                    { new byte[] { 0xcb, 0x11 }, 8, null }, // RL C
                    { new byte[] { 0xcb, 0x12 }, 8, null }, // RL D
                    { new byte[] { 0xcb, 0x13 }, 8, null }, // RL E
                    { new byte[] { 0xcb, 0x14 }, 8, null }, // RL H
                    { new byte[] { 0xcb, 0x15 }, 8, null }, // RL L
                    { new byte[] { 0xcb, 0x16 }, 15, static c => c.State.HL = 0x0100 }, // RL (HL)
                    { new byte[] { 0xcb, 0x17 }, 8, null }, // RL A
                    { new byte[] { 0xcb, 0x18 }, 8, null }, // RR B
                    { new byte[] { 0xcb, 0x19 }, 8, null }, // RR C
                    { new byte[] { 0xcb, 0x1a }, 8, null }, // RR D
                    { new byte[] { 0xcb, 0x1b }, 8, null }, // RR E
                    { new byte[] { 0xcb, 0x1c }, 8, null }, // RR H
                    { new byte[] { 0xcb, 0x1d }, 8, null }, // RR L
                    { new byte[] { 0xcb, 0x1e }, 15, static c => c.State.HL = 0x0100 }, // RR (HL)
                    { new byte[] { 0xcb, 0x1f }, 8, null }, // RR A
                    { new byte[] { 0xcb, 0x20 }, 8, null }, // SLA B
                    { new byte[] { 0xcb, 0x21 }, 8, null }, // SLA C
                    { new byte[] { 0xcb, 0x22 }, 8, null }, // SLA D
                    { new byte[] { 0xcb, 0x23 }, 8, null }, // SLA E
                    { new byte[] { 0xcb, 0x24 }, 8, null }, // SLA H
                    { new byte[] { 0xcb, 0x25 }, 8, null }, // SLA L
                    { new byte[] { 0xcb, 0x26 }, 15, static c => c.State.HL = 0x0100 }, // SLA (HL)
                    { new byte[] { 0xcb, 0x27 }, 8, null }, // SLA A
                    { new byte[] { 0xcb, 0x28 }, 8, null }, // SRA B
                    { new byte[] { 0xcb, 0x29 }, 8, null }, // SRA C
                    { new byte[] { 0xcb, 0x2a }, 8, null }, // SRA D
                    { new byte[] { 0xcb, 0x2b }, 8, null }, // SRA E
                    { new byte[] { 0xcb, 0x2c }, 8, null }, // SRA H
                    { new byte[] { 0xcb, 0x2d }, 8, null }, // SRA L
                    { new byte[] { 0xcb, 0x2e }, 15, static c => c.State.HL = 0x0100 }, // SRA (HL)
                    { new byte[] { 0xcb, 0x2f }, 8, null }, // SRA A
                    { new byte[] { 0xcb, 0x30 }, 8, null }, // SLL B
                    { new byte[] { 0xcb, 0x31 }, 8, null }, // SLL C
                    { new byte[] { 0xcb, 0x32 }, 8, null }, // SLL D
                    { new byte[] { 0xcb, 0x33 }, 8, null }, // SLL E
                    { new byte[] { 0xcb, 0x34 }, 8, null }, // SLL H
                    { new byte[] { 0xcb, 0x35 }, 8, null }, // SLL L
                    { new byte[] { 0xcb, 0x36 }, 15, static c => c.State.HL = 0x0100 }, // SLL (HL)
                    { new byte[] { 0xcb, 0x37 }, 8, null }, // SLL A
                    { new byte[] { 0xcb, 0x38 }, 8, null }, // SRL B
                    { new byte[] { 0xcb, 0x39 }, 8, null }, // SRL C
                    { new byte[] { 0xcb, 0x3a }, 8, null }, // SRL D
                    { new byte[] { 0xcb, 0x3b }, 8, null }, // SRL E
                    { new byte[] { 0xcb, 0x3c }, 8, null }, // SRL H
                    { new byte[] { 0xcb, 0x3d }, 8, null }, // SRL L
                    { new byte[] { 0xcb, 0x3e }, 15, static c => c.State.HL = 0x0100 }, // SRL (HL)
                    { new byte[] { 0xcb, 0x3f }, 8, null }, // SRL A
                    { new byte[] { 0xcb, 0x40 }, 8, null }, // BIT 0, B
                    { new byte[] { 0xcb, 0x41 }, 8, null }, // BIT 0, C
                    { new byte[] { 0xcb, 0x42 }, 8, null }, // BIT 0, D
                    { new byte[] { 0xcb, 0x43 }, 8, null }, // BIT 0, E
                    { new byte[] { 0xcb, 0x44 }, 8, null }, // BIT 0, H
                    { new byte[] { 0xcb, 0x45 }, 8, null }, // BIT 0, L
                    { new byte[] { 0xcb, 0x46 }, 12, static c => c.State.HL = 0x0100 }, // BIT 0, (HL)
                    { new byte[] { 0xcb, 0x47 }, 8, null }, // BIT 0, A
                    { new byte[] { 0xcb, 0x48 }, 8, null }, // BIT 1, B
                    { new byte[] { 0xcb, 0x49 }, 8, null }, // BIT 1, C
                    { new byte[] { 0xcb, 0x4a }, 8, null }, // BIT 1, D
                    { new byte[] { 0xcb, 0x4b }, 8, null }, // BIT 1, E
                    { new byte[] { 0xcb, 0x4c }, 8, null }, // BIT 1, H
                    { new byte[] { 0xcb, 0x4d }, 8, null }, // BIT 1, L
                    { new byte[] { 0xcb, 0x4e }, 12, static c => c.State.HL = 0x0100 }, // BIT 1, (HL)
                    { new byte[] { 0xcb, 0x4f }, 8, null }, // BIT 1, A
                    { new byte[] { 0xcb, 0x50 }, 8, null }, // BIT 2, B
                    { new byte[] { 0xcb, 0x51 }, 8, null }, // BIT 2, C
                    { new byte[] { 0xcb, 0x52 }, 8, null }, // BIT 2, D
                    { new byte[] { 0xcb, 0x53 }, 8, null }, // BIT 2, E
                    { new byte[] { 0xcb, 0x54 }, 8, null }, // BIT 2, H
                    { new byte[] { 0xcb, 0x55 }, 8, null }, // BIT 2, L
                    { new byte[] { 0xcb, 0x56 }, 12, static c => c.State.HL = 0x0100 }, // BIT 2, (HL)
                    { new byte[] { 0xcb, 0x57 }, 8, null }, // BIT 2, A
                    { new byte[] { 0xcb, 0x58 }, 8, null }, // BIT 3, B
                    { new byte[] { 0xcb, 0x59 }, 8, null }, // BIT 3, C
                    { new byte[] { 0xcb, 0x5a }, 8, null }, // BIT 3, D
                    { new byte[] { 0xcb, 0x5b }, 8, null }, // BIT 3, E
                    { new byte[] { 0xcb, 0x5c }, 8, null }, // BIT 3, H
                    { new byte[] { 0xcb, 0x5d }, 8, null }, // BIT 3, L
                    { new byte[] { 0xcb, 0x5e }, 12, static c => c.State.HL = 0x0100 }, // BIT 3, (HL)
                    { new byte[] { 0xcb, 0x5f }, 8, null }, // BIT 3, A
                    { new byte[] { 0xcb, 0x60 }, 8, null }, // BIT 4, B
                    { new byte[] { 0xcb, 0x61 }, 8, null }, // BIT 4, C
                    { new byte[] { 0xcb, 0x62 }, 8, null }, // BIT 4, D
                    { new byte[] { 0xcb, 0x63 }, 8, null }, // BIT 4, E
                    { new byte[] { 0xcb, 0x64 }, 8, null }, // BIT 4, H
                    { new byte[] { 0xcb, 0x65 }, 8, null }, // BIT 4, L
                    { new byte[] { 0xcb, 0x66 }, 12, static c => c.State.HL = 0x0100 }, // BIT 4, (HL)
                    { new byte[] { 0xcb, 0x67 }, 8, null }, // BIT 4, A
                    { new byte[] { 0xcb, 0x68 }, 8, null }, // BIT 5, B
                    { new byte[] { 0xcb, 0x69 }, 8, null }, // BIT 5, C
                    { new byte[] { 0xcb, 0x6a }, 8, null }, // BIT 5, D
                    { new byte[] { 0xcb, 0x6b }, 8, null }, // BIT 5, E
                    { new byte[] { 0xcb, 0x6c }, 8, null }, // BIT 5, H
                    { new byte[] { 0xcb, 0x6d }, 8, null }, // BIT 5, L
                    { new byte[] { 0xcb, 0x6e }, 12, static c => c.State.HL = 0x0100 }, // BIT 5, (HL)
                    { new byte[] { 0xcb, 0x6f }, 8, null }, // BIT 5, A
                    { new byte[] { 0xcb, 0x70 }, 8, null }, // BIT 6, B
                    { new byte[] { 0xcb, 0x71 }, 8, null }, // BIT 6, C
                    { new byte[] { 0xcb, 0x72 }, 8, null }, // BIT 6, D
                    { new byte[] { 0xcb, 0x73 }, 8, null }, // BIT 6, E
                    { new byte[] { 0xcb, 0x74 }, 8, null }, // BIT 6, H
                    { new byte[] { 0xcb, 0x75 }, 8, null }, // BIT 6, L
                    { new byte[] { 0xcb, 0x76 }, 12, static c => c.State.HL = 0x0100 }, // BIT 6, (HL)
                    { new byte[] { 0xcb, 0x77 }, 8, null }, // BIT 6, A
                    { new byte[] { 0xcb, 0x78 }, 8, null }, // BIT 7, B
                    { new byte[] { 0xcb, 0x79 }, 8, null }, // BIT 7, C
                    { new byte[] { 0xcb, 0x7a }, 8, null }, // BIT 7, D
                    { new byte[] { 0xcb, 0x7b }, 8, null }, // BIT 7, E
                    { new byte[] { 0xcb, 0x7c }, 8, null }, // BIT 7, H
                    { new byte[] { 0xcb, 0x7d }, 8, null }, // BIT 7, L
                    { new byte[] { 0xcb, 0x7e }, 12, static c => c.State.HL = 0x0100 }, // BIT 7, (HL)
                    { new byte[] { 0xcb, 0x7f }, 8, null }, // BIT 7, A
                    { new byte[] { 0xcb, 0x80 }, 8, null }, // RES 0, B
                    { new byte[] { 0xcb, 0x81 }, 8, null }, // RES 0, C
                    { new byte[] { 0xcb, 0x82 }, 8, null }, // RES 0, D
                    { new byte[] { 0xcb, 0x83 }, 8, null }, // RES 0, E
                    { new byte[] { 0xcb, 0x84 }, 8, null }, // RES 0, H
                    { new byte[] { 0xcb, 0x85 }, 8, null }, // RES 0, L
                    { new byte[] { 0xcb, 0x86 }, 15, static c => c.State.HL = 0x0100 }, // RES 0, (HL)
                    { new byte[] { 0xcb, 0x87 }, 8, null }, // RES 0, A
                    { new byte[] { 0xcb, 0x88 }, 8, null }, // RES 1, B
                    { new byte[] { 0xcb, 0x89 }, 8, null }, // RES 1, C
                    { new byte[] { 0xcb, 0x8a }, 8, null }, // RES 1, D
                    { new byte[] { 0xcb, 0x8b }, 8, null }, // RES 1, E
                    { new byte[] { 0xcb, 0x8c }, 8, null }, // RES 1, H
                    { new byte[] { 0xcb, 0x8d }, 8, null }, // RES 1, L
                    { new byte[] { 0xcb, 0x8e }, 15, static c => c.State.HL = 0x0100 }, // RES 1, (HL)
                    { new byte[] { 0xcb, 0x8f }, 8, null }, // RES 1, A
                    { new byte[] { 0xcb, 0x90 }, 8, null }, // RES 2, B
                    { new byte[] { 0xcb, 0x91 }, 8, null }, // RES 2, C
                    { new byte[] { 0xcb, 0x92 }, 8, null }, // RES 2, D
                    { new byte[] { 0xcb, 0x93 }, 8, null }, // RES 2, E
                    { new byte[] { 0xcb, 0x94 }, 8, null }, // RES 2, H
                    { new byte[] { 0xcb, 0x95 }, 8, null }, // RES 2, L
                    { new byte[] { 0xcb, 0x96 }, 15, static c => c.State.HL = 0x0100 }, // RES 2, (HL)
                    { new byte[] { 0xcb, 0x97 }, 8, null }, // RES 2, A
                    { new byte[] { 0xcb, 0x98 }, 8, null }, // RES 3, B
                    { new byte[] { 0xcb, 0x99 }, 8, null }, // RES 3, C
                    { new byte[] { 0xcb, 0x9a }, 8, null }, // RES 3, D
                    { new byte[] { 0xcb, 0x9b }, 8, null }, // RES 3, E
                    { new byte[] { 0xcb, 0x9c }, 8, null }, // RES 3, H
                    { new byte[] { 0xcb, 0x9d }, 8, null }, // RES 3, L
                    { new byte[] { 0xcb, 0x9e }, 15, static c => c.State.HL = 0x0100 }, // RES 3, (HL)
                    { new byte[] { 0xcb, 0x9f }, 8, null }, // RES 3, A
                    { new byte[] { 0xcb, 0xa0 }, 8, null }, // RES 4, B
                    { new byte[] { 0xcb, 0xa1 }, 8, null }, // RES 4, C
                    { new byte[] { 0xcb, 0xa2 }, 8, null }, // RES 4, D
                    { new byte[] { 0xcb, 0xa3 }, 8, null }, // RES 4, E
                    { new byte[] { 0xcb, 0xa4 }, 8, null }, // RES 4, H
                    { new byte[] { 0xcb, 0xa5 }, 8, null }, // RES 4, L
                    { new byte[] { 0xcb, 0xa6 }, 15, static c => c.State.HL = 0x0100 }, // RES 4, (HL)
                    { new byte[] { 0xcb, 0xa7 }, 8, null }, // RES 4, A
                    { new byte[] { 0xcb, 0xa8 }, 8, null }, // RES 5, B
                    { new byte[] { 0xcb, 0xa9 }, 8, null }, // RES 5, C
                    { new byte[] { 0xcb, 0xaa }, 8, null }, // RES 5, D
                    { new byte[] { 0xcb, 0xab }, 8, null }, // RES 5, E
                    { new byte[] { 0xcb, 0xac }, 8, null }, // RES 5, H
                    { new byte[] { 0xcb, 0xad }, 8, null }, // RES 5, L
                    { new byte[] { 0xcb, 0xae }, 15, static c => c.State.HL = 0x0100 }, // RES 5, (HL)
                    { new byte[] { 0xcb, 0xaf }, 8, null }, // RES 5, A
                    { new byte[] { 0xcb, 0xb0 }, 8, null }, // RES 6, B
                    { new byte[] { 0xcb, 0xb1 }, 8, null }, // RES 6, C
                    { new byte[] { 0xcb, 0xb2 }, 8, null }, // RES 6, D
                    { new byte[] { 0xcb, 0xb3 }, 8, null }, // RES 6, E
                    { new byte[] { 0xcb, 0xb4 }, 8, null }, // RES 6, H
                    { new byte[] { 0xcb, 0xb5 }, 8, null }, // RES 6, L
                    { new byte[] { 0xcb, 0xb6 }, 15, static c => c.State.HL = 0x0100 }, // RES 6, (HL)
                    { new byte[] { 0xcb, 0xb7 }, 8, null }, // RES 6, A
                    { new byte[] { 0xcb, 0xb8 }, 8, null }, // RES 7, B
                    { new byte[] { 0xcb, 0xb9 }, 8, null }, // RES 7, C
                    { new byte[] { 0xcb, 0xba }, 8, null }, // RES 7, D
                    { new byte[] { 0xcb, 0xbb }, 8, null }, // RES 7, E
                    { new byte[] { 0xcb, 0xbc }, 8, null }, // RES 7, H
                    { new byte[] { 0xcb, 0xbd }, 8, null }, // RES 7, L
                    { new byte[] { 0xcb, 0xbe }, 15, static c => c.State.HL = 0x0100 }, // RES 7, (HL)
                    { new byte[] { 0xcb, 0xbf }, 8, null }, // RES 7, A
                    { new byte[] { 0xcb, 0xc0 }, 8, null }, // SET 0, B
                    { new byte[] { 0xcb, 0xc1 }, 8, null }, // SET 0, C
                    { new byte[] { 0xcb, 0xc2 }, 8, null }, // SET 0, D
                    { new byte[] { 0xcb, 0xc3 }, 8, null }, // SET 0, E
                    { new byte[] { 0xcb, 0xc4 }, 8, null }, // SET 0, H
                    { new byte[] { 0xcb, 0xc5 }, 8, null }, // SET 0, L
                    { new byte[] { 0xcb, 0xc6 }, 15, static c => c.State.HL = 0x0100 }, // SET 0, (HL)
                    { new byte[] { 0xcb, 0xc7 }, 8, null }, // SET 0, A
                    { new byte[] { 0xcb, 0xc8 }, 8, null }, // SET 1, B
                    { new byte[] { 0xcb, 0xc9 }, 8, null }, // SET 1, C
                    { new byte[] { 0xcb, 0xca }, 8, null }, // SET 1, D
                    { new byte[] { 0xcb, 0xcb }, 8, null }, // SET 1, E
                    { new byte[] { 0xcb, 0xcc }, 8, null }, // SET 1, H
                    { new byte[] { 0xcb, 0xcd }, 8, null }, // SET 1, L
                    { new byte[] { 0xcb, 0xce }, 15, static c => c.State.HL = 0x0100 }, // SET 1, (HL)
                    { new byte[] { 0xcb, 0xcf }, 8, null }, // SET 1, A
                    { new byte[] { 0xcb, 0xd0 }, 8, null }, // SET 2, B
                    { new byte[] { 0xcb, 0xd1 }, 8, null }, // SET 2, C
                    { new byte[] { 0xcb, 0xd2 }, 8, null }, // SET 2, D
                    { new byte[] { 0xcb, 0xd3 }, 8, null }, // SET 2, E
                    { new byte[] { 0xcb, 0xd4 }, 8, null }, // SET 2, H
                    { new byte[] { 0xcb, 0xd5 }, 8, null }, // SET 2, L
                    { new byte[] { 0xcb, 0xd6 }, 15, static c => c.State.HL = 0x0100 }, // SET 2, (HL)
                    { new byte[] { 0xcb, 0xd7 }, 8, null }, // SET 2, A
                    { new byte[] { 0xcb, 0xd8 }, 8, null }, // SET 3, B
                    { new byte[] { 0xcb, 0xd9 }, 8, null }, // SET 3, C
                    { new byte[] { 0xcb, 0xda }, 8, null }, // SET 3, D
                    { new byte[] { 0xcb, 0xdb }, 8, null }, // SET 3, E
                    { new byte[] { 0xcb, 0xdc }, 8, null }, // SET 3, H
                    { new byte[] { 0xcb, 0xdd }, 8, null }, // SET 3, L
                    { new byte[] { 0xcb, 0xde }, 15, static c => c.State.HL = 0x0100 }, // SET 3, (HL)
                    { new byte[] { 0xcb, 0xdf }, 8, null }, // SET 3, A
                    { new byte[] { 0xcb, 0xe0 }, 8, null }, // SET 4, B
                    { new byte[] { 0xcb, 0xe1 }, 8, null }, // SET 4, C
                    { new byte[] { 0xcb, 0xe2 }, 8, null }, // SET 4, D
                    { new byte[] { 0xcb, 0xe3 }, 8, null }, // SET 4, E
                    { new byte[] { 0xcb, 0xe4 }, 8, null }, // SET 4, H
                    { new byte[] { 0xcb, 0xe5 }, 8, null }, // SET 4, L
                    { new byte[] { 0xcb, 0xe6 }, 15, static c => c.State.HL = 0x0100 }, // SET 4, (HL)
                    { new byte[] { 0xcb, 0xe7 }, 8, null }, // SET 4, A
                    { new byte[] { 0xcb, 0xe8 }, 8, null }, // SET 5, B
                    { new byte[] { 0xcb, 0xe9 }, 8, null }, // SET 5, C
                    { new byte[] { 0xcb, 0xea }, 8, null }, // SET 5, D
                    { new byte[] { 0xcb, 0xeb }, 8, null }, // SET 5, E
                    { new byte[] { 0xcb, 0xec }, 8, null }, // SET 5, H
                    { new byte[] { 0xcb, 0xed }, 8, null }, // SET 5, L
                    { new byte[] { 0xcb, 0xee }, 15, static c => c.State.HL = 0x0100 }, // SET 5, (HL)
                    { new byte[] { 0xcb, 0xef }, 8, null }, // SET 5, A
                    { new byte[] { 0xcb, 0xf0 }, 8, null }, // SET 6, B
                    { new byte[] { 0xcb, 0xf1 }, 8, null }, // SET 6, C
                    { new byte[] { 0xcb, 0xf2 }, 8, null }, // SET 6, D
                    { new byte[] { 0xcb, 0xf3 }, 8, null }, // SET 6, E
                    { new byte[] { 0xcb, 0xf4 }, 8, null }, // SET 6, H
                    { new byte[] { 0xcb, 0xf5 }, 8, null }, // SET 6, L
                    { new byte[] { 0xcb, 0xf6 }, 15, static c => c.State.HL = 0x0100 }, // SET 6, (HL)
                    { new byte[] { 0xcb, 0xf7 }, 8, null }, // SET 6, A
                    { new byte[] { 0xcb, 0xf8 }, 8, null }, // SET 7, B
                    { new byte[] { 0xcb, 0xf9 }, 8, null }, // SET 7, C
                    { new byte[] { 0xcb, 0xfa }, 8, null }, // SET 7, D
                    { new byte[] { 0xcb, 0xfb }, 8, null }, // SET 7, E
                    { new byte[] { 0xcb, 0xfc }, 8, null }, // SET 7, H
                    { new byte[] { 0xcb, 0xfd }, 8, null }, // SET 7, L
                    { new byte[] { 0xcb, 0xfe }, 15, static c => c.State.HL = 0x0100 }, // SET 7, (HL)
                    { new byte[] { 0xcb, 0xff }, 8, null }, // SET 7, A
                    // ED Table
                    { new byte[] { 0xed, 0x44 }, 8, null }, // NEG
                    { new byte[] { 0xed, 0x46 }, 8, null }, // IM 0
                    { new byte[] { 0xed, 0x47 }, 9, null }, // LD I, A
                    { new byte[] { 0xed, 0x4c }, 8, null }, // NEG*
                    { new byte[] { 0xed, 0x4e }, 8, null }, // IM 0*
                    { new byte[] { 0xed, 0x4f }, 9, null }, // LD R, A
                    { new byte[] { 0xed, 0x54 }, 8, null }, // NEG*
                    { new byte[] { 0xed, 0x56 }, 8, null }, // IM 1
                    { new byte[] { 0xed, 0x57 }, 9, null }, // LD A, I
                    { new byte[] { 0xed, 0x5c }, 8, null }, // NEG*
                    { new byte[] { 0xed, 0x5e }, 8, null }, // IM 2
                    { new byte[] { 0xed, 0x5f }, 9, null }, // LD A, R
                    { new byte[] { 0xed, 0x64 }, 8, null }, // NEG*
                    { new byte[] { 0xed, 0x66 }, 8, null }, // IM 0*
                    { new byte[] { 0xed, 0x6c }, 8, null }, // NEG*
                    { new byte[] { 0xed, 0x6e }, 8, null }, // IM 0*
                    { new byte[] { 0xed, 0x74 }, 8, null }, // NEG*
                    { new byte[] { 0xed, 0x76 }, 8, null }, // IM 1*
                    { new byte[] { 0xed, 0x7c }, 8, null }, // NEG*
                    { new byte[] { 0xed, 0x7e }, 8, null }, // IM 2*
                    {
                         new byte[] { 0xed, 0xa0 }, 16, static c =>
                        {
                            c.State.BC = 0x0002;
                            c.State.DE = 0x2000;
                            c.State.HL = 0x1000;
                        }
                    }, // LDI
                    {
                        new byte[] { 0xed, 0xa8 }, 16, static c =>
                        {
                            c.State.BC = 0x0002;
                            c.State.DE = 0x2000;
                            c.State.HL = 0x1000;
                        }
                    }, // LDD
                    // DD Table
                    { new byte[] { 0xdd, 0x21, 0x34, 0x12 }, 14, null }, // LD IX, nn
                    { new byte[] { 0xdd, 0x23 }, 10, null }, // INC IX
                    { new byte[] { 0xdd, 0x24 }, 8, null }, // INC IXh*
                    { new byte[] { 0xdd, 0x25 }, 8, null }, // DEC IXh*
                    { new byte[] { 0xdd, 0x26, 0x00 }, 11, null }, // LD IXH, n*
                    { new byte[] { 0xdd, 0x2b }, 10, null }, // DEC IX
                    { new byte[] { 0xdd, 0x2c }, 8, null }, // INC IXl*
                    { new byte[] { 0xdd, 0x2d }, 8, null }, // DEC IXl*
                    { new byte[] { 0xdd, 0x2e, 0x00 }, 11, null }, // LD IXL, n*
                    { new byte[] { 0xdd, 0x44 }, 8, null }, // LD B, IXh*
                    { new byte[] { 0xdd, 0x45 }, 8, null }, // LD B, IXl*
                    { new byte[] { 0xdd, 0x4c }, 8, null }, // LD C, IXh*
                    { new byte[] { 0xdd, 0x4d }, 8, null }, // LD C, IXl*
                    { new byte[] { 0xdd, 0x54 }, 8, null }, // LD D, IXh*
                    { new byte[] { 0xdd, 0x55 }, 8, null }, // LD D, IXl*
                    { new byte[] { 0xdd, 0x5c }, 8, null }, // LD E, IXh*
                    { new byte[] { 0xdd, 0x5d }, 8, null }, // LD E, IXl*
                    { new byte[] { 0xdd, 0x60 }, 8, null }, // LD IXh, B*
                    { new byte[] { 0xdd, 0x61 }, 8, null }, // LD IXh, C*
                    { new byte[] { 0xdd, 0x62 }, 8, null }, // LD IXh, D*
                    { new byte[] { 0xdd, 0x63 }, 8, null }, // LD IXh, E*
                    { new byte[] { 0xdd, 0x64 }, 8, null }, // LD IXh, IXh*
                    { new byte[] { 0xdd, 0x65 }, 8, null }, // LD IXh, IXl*
                    { new byte[] { 0xdd, 0x67 }, 8, null }, // LD IXh, A*
                    { new byte[] { 0xdd, 0x68 }, 8, null }, // LD IXl, B*
                    { new byte[] { 0xdd, 0x69 }, 8, null }, // LD IXl, C*
                    { new byte[] { 0xdd, 0x6a }, 8, null }, // LD IXl, D*
                    { new byte[] { 0xdd, 0x6b }, 8, null }, // LD IXl, E*
                    { new byte[] { 0xdd, 0x6c }, 8, null }, // LD IXl, IXh*
                    { new byte[] { 0xdd, 0x6d }, 8, null }, // LD IXl, IXl*
                    { new byte[] { 0xdd, 0x6f }, 8, null }, // LD IXl, A*
                    { new byte[] { 0xdd, 0x7c }, 8, null }, // LD A, IXh*
                    { new byte[] { 0xdd, 0x7d }, 8, null }, // LD A, IXl*
                    { new byte[] { 0xdd, 0x84 }, 8, null }, // ADD A, IXh*
                    { new byte[] { 0xdd, 0x85 }, 8, null }, // ADD A, IXl*
                    { new byte[] { 0xdd, 0x8c }, 8, null }, // ADC A, IXh*
                    { new byte[] { 0xdd, 0x8d }, 8, null }, // ADC A, IXl*
                    { new byte[] { 0xdd, 0x94 }, 8, null }, // SUB IXh*
                    { new byte[] { 0xdd, 0x95 }, 8, null }, // SUB IXl*
                    { new byte[] { 0xdd, 0x9c }, 8, null }, // SBC A, IXh*
                    { new byte[] { 0xdd, 0x9d }, 8, null }, // SBC A, IXl*
                    { new byte[] { 0xdd, 0xa4 }, 8, null }, // AND IXh*
                    { new byte[] { 0xdd, 0xa5 }, 8, null }, // AND IXl*
                    { new byte[] { 0xdd, 0xac }, 8, null }, // XOR IXh*
                    { new byte[] { 0xdd, 0xad }, 8, null }, // XOR IXl*
                    { new byte[] { 0xdd, 0xb4 }, 8, null }, // OR IXh*
                    { new byte[] { 0xdd, 0xb5 }, 8, null }, // OR IXl*
                    { new byte[] { 0xdd, 0xbc }, 8, null }, // CP IXh*
                    { new byte[] { 0xdd, 0xbd }, 8, null }, // CP IXl*
                    { new byte[] { 0xdd, 0xe1 }, 14, static c => c.State.SP = 0xfffe }, // POP IX
                    { new byte[] { 0xdd, 0xe5 }, 15, static c => c.State.SP = 0xffff }, // PUSH IX
                    { new byte[] { 0xdd, 0xe9 }, 8, static c => c.State.IX = 0x0100 }, // JP (IX)
                    { new byte[] { 0xdd, 0xf9 }, 10, null }, // LD SP, IX
                    // FD Table
                    { new byte[] { 0xfd, 0x21, 0x34, 0x12 }, 14, null }, // LD IY, nn
                    { new byte[] { 0xfd, 0x23 }, 10, null }, // INC IY
                    { new byte[] { 0xfd, 0x24 }, 8, null }, // INC IYh*
                    { new byte[] { 0xfd, 0x25 }, 8, null }, // DEC IYh*
                    { new byte[] { 0xfd, 0x26, 0x00 }, 11, null }, // LD IYH, n*
                    { new byte[] { 0xfd, 0x2b }, 10, null }, // DEC IY
                    { new byte[] { 0xfd, 0x2c }, 8, null }, // INC IYl*
                    { new byte[] { 0xfd, 0x2d }, 8, null }, // DEC IYl*
                    { new byte[] { 0xfd, 0x2e, 0x00 }, 11, null }, // LD IYL, n*
                    { new byte[] { 0xfd, 0x44 }, 8, null }, // LD B, IYh*
                    { new byte[] { 0xfd, 0x45 }, 8, null }, // LD B, IYl*
                    { new byte[] { 0xfd, 0x4c }, 8, null }, // LD C, IYh*
                    { new byte[] { 0xfd, 0x4d }, 8, null }, // LD C, IYl*
                    { new byte[] { 0xfd, 0x54 }, 8, null }, // LD D, IYh*
                    { new byte[] { 0xfd, 0x55 }, 8, null }, // LD D, IYl*
                    { new byte[] { 0xfd, 0x5c }, 8, null }, // LD E, IYh*
                    { new byte[] { 0xfd, 0x5d }, 8, null }, // LD E, IYl*
                    { new byte[] { 0xfd, 0x60 }, 8, null }, // LD IYh, B*
                    { new byte[] { 0xfd, 0x61 }, 8, null }, // LD IYh, C*
                    { new byte[] { 0xfd, 0x62 }, 8, null }, // LD IYh, D*
                    { new byte[] { 0xfd, 0x63 }, 8, null }, // LD IYh, E*
                    { new byte[] { 0xfd, 0x64 }, 8, null }, // LD IYh, IXh*
                    { new byte[] { 0xfd, 0x65 }, 8, null }, // LD IYh, IXl*
                    { new byte[] { 0xfd, 0x67 }, 8, null }, // LD IYh, A*
                    { new byte[] { 0xfd, 0x68 }, 8, null }, // LD IYl, B*
                    { new byte[] { 0xfd, 0x69 }, 8, null }, // LD IYl, C*
                    { new byte[] { 0xfd, 0x6a }, 8, null }, // LD IYl, D*
                    { new byte[] { 0xfd, 0x6b }, 8, null }, // LD IYl, E*
                    { new byte[] { 0xfd, 0x6c }, 8, null }, // LD IYl, IXh*
                    { new byte[] { 0xfd, 0x6d }, 8, null }, // LD IYl, IXl*
                    { new byte[] { 0xfd, 0x6f }, 8, null }, // LD IYl, A*
                    { new byte[] { 0xfd, 0x7c }, 8, null }, // LD A, IYh*
                    { new byte[] { 0xfd, 0x7d }, 8, null }, // LD A, IYl*
                    { new byte[] { 0xfd, 0x84 }, 8, null }, // ADD A, IYh*
                    { new byte[] { 0xfd, 0x85 }, 8, null }, // ADD A, IYl*
                    { new byte[] { 0xfd, 0x8c }, 8, null }, // ADC A, IYh*
                    { new byte[] { 0xfd, 0x8d }, 8, null }, // ADC A, IYl*
                    { new byte[] { 0xfd, 0x94 }, 8, null }, // SUB IYh*
                    { new byte[] { 0xfd, 0x95 }, 8, null }, // SUB IYl*
                    { new byte[] { 0xfd, 0x9c }, 8, null }, // SBC A, IYh*
                    { new byte[] { 0xfd, 0x9d }, 8, null }, // SBC A, IYl*
                    { new byte[] { 0xfd, 0xa4 }, 8, null }, // AND IYh*
                    { new byte[] { 0xfd, 0xa5 }, 8, null }, // AND IYl*
                    { new byte[] { 0xfd, 0xac }, 8, null }, // XOR IYh*
                    { new byte[] { 0xfd, 0xad }, 8, null }, // XOR IYl*
                    { new byte[] { 0xfd, 0xb4 }, 8, null }, // OR IYh*
                    { new byte[] { 0xfd, 0xb5 }, 8, null }, // OR IYl*
                    { new byte[] { 0xfd, 0xbc }, 8, null }, // CP IYh*
                    { new byte[] { 0xfd, 0xbd }, 8, null }, // CP IYl*
                    { new byte[] { 0xfd, 0xe1 }, 14, static c => c.State.SP = 0xfffe }, // POP IY
                    { new byte[] { 0xfd, 0xe5 }, 15, static c => c.State.SP = 0xffff }, // PUSH IY
                    { new byte[] { 0xfd, 0xe9 }, 8, static c => c.State.IY = 0x0100 }, // JP (IY)
                    { new byte[] { 0xfd, 0xf9 }, 10, null }, // LD SP, IY
                };

            [Theory]
            [MemberData(nameof(DoesNotModifyWzCases))]
            public void Instruction_DoesNotModifyWz(byte[] code, int tStates, Action<Z80Cpu>? initialize = null)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, code);

                var cpu = new Z80Cpu(bus, bus);

                cpu.Reset();
                initialize?.Invoke(cpu);
                cpu.State.WZ = 0x5a5a;

                TestHelper.AdvanceTicks(cpu, tStates);
                Assert.Equal(0x5a5a, cpu.State.WZ);

                for (ushort i = 0; i < code.Length; i++)
                {
                    Assert.Equal(code[i], bus.ReadByte(i));
                }
            }
        }
    }
}
