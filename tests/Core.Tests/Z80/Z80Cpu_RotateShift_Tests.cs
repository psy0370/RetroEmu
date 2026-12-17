using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_RotateShift_Tests
        {
            public static TheoryData<byte, byte, byte, byte, byte> RotateRegCases =>
                new()
                {
                    { 0x07, 0x00, 0xff, 0x00, 0xc4 }, // RLCA
                    { 0x07, 0x55, 0x00, 0xaa, 0x28 },
                    { 0x07, 0x80, 0x00, 0x01, 0x01 },
                    { 0x07, 0xaa, 0xff, 0x55, 0xc5 },
                    { 0x0f, 0x00, 0xff, 0x00, 0xc4 }, // RRCA
                    { 0x0f, 0x01, 0x00, 0x80, 0x01 },
                    { 0x0f, 0x55, 0xff, 0xaa, 0xed },
                    { 0x0f, 0xaa, 0x00, 0x55, 0x00 },
                    { 0x17, 0x00, 0xff, 0x01, 0xc4 }, // RLA
                    { 0x17, 0x55, 0x00, 0xaa, 0x28 },
                    { 0x17, 0x80, 0x00, 0x00, 0x01 },
                    { 0x17, 0xaa, 0xff, 0x55, 0xc5 },
                    { 0x1f, 0x00, 0xff, 0x80, 0xc4 }, // RRA
                    { 0x1f, 0x01, 0x00, 0x00, 0x01 },
                    { 0x1f, 0x55, 0xff, 0xaa, 0xed },
                    { 0x1f, 0xaa, 0x00, 0x55, 0x00 },
                };

            [Theory]
            [MemberData(nameof(RotateRegCases))]
            public void RotateReg_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                byte value,
                byte flags,
                byte expectedValue,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.A = value;
                cpu.State.F = flags;
                cpu.Reset();

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(value, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                }

                // 4 Tステート目：演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(expectedValue, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
            }

            public static TheoryData<byte, byte, byte, byte, byte> CbPrefixRotateShiftRegCalcCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0x00, 0x44 }, // RLC B
                    { 0x00, 0x00, 0xff, 0x00, 0x44 },
                    { 0x00, 0x01, 0x00, 0x02, 0x00 },
                    { 0x00, 0x01, 0xff, 0x02, 0x00 },
                    { 0x00, 0x80, 0x00, 0x01, 0x01 },
                    { 0x00, 0x80, 0xff, 0x01, 0x01 },
                    { 0x00, 0x14, 0x00, 0x28, 0x2c },
                    { 0x00, 0x94, 0x00, 0x29, 0x29 },
                    { 0x08, 0x00, 0x00, 0x00, 0x44 }, // RRC B
                    { 0x08, 0x00, 0xff, 0x00, 0x44 },
                    { 0x08, 0x01, 0x00, 0x80, 0x81 },
                    { 0x08, 0x01, 0xff, 0x80, 0x81 },
                    { 0x08, 0x80, 0x00, 0x40, 0x00 },
                    { 0x08, 0x80, 0xff, 0x40, 0x00 },
                    { 0x08, 0x50, 0x00, 0x28, 0x2c },
                    { 0x08, 0x51, 0x00, 0xa8, 0xa9 },
                    { 0x10, 0x00, 0x00, 0x00, 0x44 }, // RL B
                    { 0x10, 0x00, 0xff, 0x01, 0x00 },
                    { 0x10, 0x01, 0x00, 0x02, 0x00 },
                    { 0x10, 0x01, 0xff, 0x03, 0x04 },
                    { 0x10, 0x80, 0x00, 0x00, 0x45 },
                    { 0x10, 0x80, 0xff, 0x01, 0x01 },
                    { 0x10, 0x14, 0x00, 0x28, 0x2c },
                    { 0x18, 0x00, 0x00, 0x00, 0x44 }, // RR B
                    { 0x18, 0x00, 0xff, 0x80, 0x80 },
                    { 0x18, 0x01, 0x00, 0x00, 0x45 },
                    { 0x18, 0x01, 0xff, 0x80, 0x81 },
                    { 0x18, 0x80, 0x00, 0x40, 0x00 },
                    { 0x18, 0x80, 0xff, 0xc0, 0x84 },
                    { 0x18, 0x50, 0x00, 0x28, 0x2c },
                    { 0x20, 0x00, 0x00, 0x00, 0x44 }, // SLA B
                    { 0x20, 0x00, 0xff, 0x00, 0x44 },
                    { 0x20, 0x01, 0x00, 0x02, 0x00 },
                    { 0x20, 0x01, 0xff, 0x02, 0x00 },
                    { 0x20, 0x80, 0x00, 0x00, 0x45 },
                    { 0x20, 0x80, 0xff, 0x00, 0x45 },
                    { 0x20, 0x14, 0x00, 0x28, 0x2c },
                    { 0x28, 0x00, 0x00, 0x00, 0x44 }, // SRA B
                    { 0x28, 0x00, 0xff, 0x00, 0x44 },
                    { 0x28, 0x01, 0x00, 0x00, 0x45 },
                    { 0x28, 0x01, 0xff, 0x00, 0x45 },
                    { 0x28, 0x80, 0x00, 0xc0, 0x84 },
                    { 0x28, 0x80, 0xff, 0xc0, 0x84 },
                    { 0x28, 0x50, 0x00, 0x28, 0x2c },
                    { 0x30, 0x00, 0x00, 0x01, 0x00 }, // SLL B
                    { 0x30, 0x00, 0xff, 0x01, 0x00 },
                    { 0x30, 0x01, 0x00, 0x03, 0x04 },
                    { 0x30, 0x01, 0xff, 0x03, 0x04 },
                    { 0x30, 0x80, 0x00, 0x01, 0x01 },
                    { 0x30, 0x80, 0xff, 0x01, 0x01 },
                    { 0x30, 0x14, 0xff, 0x29, 0x28 },
                    { 0x38, 0x00, 0x00, 0x00, 0x44 }, // SRL B
                    { 0x38, 0x00, 0xff, 0x00, 0x44 },
                    { 0x38, 0x01, 0x00, 0x00, 0x45 },
                    { 0x38, 0x01, 0xff, 0x00, 0x45 },
                    { 0x38, 0x80, 0x00, 0x40, 0x00 },
                    { 0x38, 0x80, 0xff, 0x40, 0x00 },
                    { 0x38, 0x50, 0x00, 0x28, 0x2c },
                };

            [Theory]
            [MemberData(nameof(CbPrefixRotateShiftRegCalcCases))]
            public void CbPrefixRotateShiftRegCalc_CompletesInEightTStates_AndAdvancesPcAndR(
                byte opCode,
                byte value,
                byte flags,
                byte expectedValue,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = value;
                cpu.State.F = flags;

                // CBプレフィクスをスキップ
                TestHelper.SkipTick(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(value, cpu.State.B);
                Assert.Equal(flags, cpu.State.F);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(value, cpu.State.B);
                    Assert.Equal(flags, cpu.State.F);
                }

                // 8 Tステート目：演算が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(expectedValue, cpu.State.B);
                Assert.Equal(expectedFlags, cpu.State.F);
            }

            public static TheoryData<byte, Register8, byte, byte> CbPrefixRotateShiftRegTargetCases =>
                new()
                {
                    { 0x00, Register8.B, 0x01, 0x02 }, // RLC B
                    { 0x01, Register8.C, 0x01, 0x02 }, // RLC C
                    { 0x02, Register8.D, 0x01, 0x02 }, // RLC D
                    { 0x03, Register8.E, 0x01, 0x02 }, // RLC E
                    { 0x04, Register8.H, 0x01, 0x02 }, // RLC H
                    { 0x05, Register8.L, 0x01, 0x02 }, // RLC L
                    { 0x07, Register8.A, 0x01, 0x02 }, // RLC A
                    { 0x08, Register8.B, 0x80, 0x40 }, // RRC B
                    { 0x09, Register8.C, 0x80, 0x40 }, // RRC C
                    { 0x0a, Register8.D, 0x80, 0x40 }, // RRC D
                    { 0x0b, Register8.E, 0x80, 0x40 }, // RRC E
                    { 0x0c, Register8.H, 0x80, 0x40 }, // RRC H
                    { 0x0d, Register8.L, 0x80, 0x40 }, // RRC L
                    { 0x0f, Register8.A, 0x80, 0x40 }, // RRC A
                    { 0x10, Register8.B, 0x01, 0x02 }, // RL B
                    { 0x11, Register8.C, 0x01, 0x02 }, // RL C
                    { 0x12, Register8.D, 0x01, 0x02 }, // RL D
                    { 0x13, Register8.E, 0x01, 0x02 }, // RL E
                    { 0x14, Register8.H, 0x01, 0x02 }, // RL H
                    { 0x15, Register8.L, 0x01, 0x02 }, // RL L
                    { 0x17, Register8.A, 0x01, 0x02 }, // RL A
                    { 0x18, Register8.B, 0x80, 0x40 }, // RR B
                    { 0x19, Register8.C, 0x80, 0x40 }, // RR C
                    { 0x1a, Register8.D, 0x80, 0x40 }, // RR D
                    { 0x1b, Register8.E, 0x80, 0x40 }, // RR E
                    { 0x1c, Register8.H, 0x80, 0x40 }, // RR H
                    { 0x1d, Register8.L, 0x80, 0x40 }, // RR L
                    { 0x1f, Register8.A, 0x80, 0x40 }, // RR A
                    { 0x20, Register8.B, 0x01, 0x02 }, // SLA B
                    { 0x21, Register8.C, 0x01, 0x02 }, // SLA C
                    { 0x22, Register8.D, 0x01, 0x02 }, // SLA D
                    { 0x23, Register8.E, 0x01, 0x02 }, // SLA E
                    { 0x24, Register8.H, 0x01, 0x02 }, // SLA H
                    { 0x25, Register8.L, 0x01, 0x02 }, // SLA L
                    { 0x27, Register8.A, 0x01, 0x02 }, // SLA A
                    { 0x28, Register8.B, 0x80, 0xc0 }, // SRA B
                    { 0x29, Register8.C, 0x80, 0xc0 }, // SRA C
                    { 0x2a, Register8.D, 0x80, 0xc0 }, // SRA D
                    { 0x2b, Register8.E, 0x80, 0xc0 }, // SRA E
                    { 0x2c, Register8.H, 0x80, 0xc0 }, // SRA H
                    { 0x2d, Register8.L, 0x80, 0xc0 }, // SRA L
                    { 0x2f, Register8.A, 0x80, 0xc0 }, // SRA A
                    { 0x30, Register8.B, 0x01, 0x03 }, // SLL B
                    { 0x31, Register8.C, 0x01, 0x03 }, // SLL C
                    { 0x32, Register8.D, 0x01, 0x03 }, // SLL D
                    { 0x33, Register8.E, 0x01, 0x03 }, // SLL E
                    { 0x34, Register8.H, 0x01, 0x03 }, // SLL H
                    { 0x35, Register8.L, 0x01, 0x03 }, // SLL L
                    { 0x37, Register8.A, 0x01, 0x03 }, // SLL A
                    { 0x38, Register8.B, 0x80, 0x40 }, // SRL B
                    { 0x39, Register8.C, 0x80, 0x40 }, // SRL C
                    { 0x3a, Register8.D, 0x80, 0x40 }, // SRL D
                    { 0x3b, Register8.E, 0x80, 0x40 }, // SRL E
                    { 0x3c, Register8.H, 0x80, 0x40 }, // SRL H
                    { 0x3d, Register8.L, 0x80, 0x40 }, // SRL L
                    { 0x3f, Register8.A, 0x80, 0x40 }, // SRL A
                };

            [Theory]
            [MemberData(nameof(CbPrefixRotateShiftRegTargetCases))]
            public void CbPrefixRotateShiftRegTarget_CompletesInEightTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 register,
                byte value,
                byte expectedValue
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                foreach (var r in Enum.GetValues<Register8>())
                {
                    cpu.State.SetRegister(r, (byte)(r == register ? value : 0x5a));
                }

                TestHelper.SkipTick(cpu, 8);

                foreach (var r in Enum.GetValues<Register8>())
                {
                    Assert.Equal(r == register ? expectedValue : 0x5a, cpu.State.GetRegister(r));
                }
            }

            [Fact]
            public void CbPrefix_TableReset()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, 0x00, 0x3c); // RLC B + INC A

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.A = 0x00;

                TestHelper.SkipTick(cpu, 12);

                Assert.Equal(0x01, cpu.State.A);
            }

            public static TheoryData<byte, byte, byte, byte, byte> CbPrefixRotateShiftIndirectHlCalcCases =>
                new()
                {
                    { 0x06, 0x00, 0x00, 0x00, 0x44 }, // RLC (HL)
                    { 0x06, 0x00, 0xff, 0x00, 0x44 },
                    { 0x06, 0x01, 0x00, 0x02, 0x00 },
                    { 0x06, 0x01, 0xff, 0x02, 0x00 },
                    { 0x06, 0x80, 0x00, 0x01, 0x01 },
                    { 0x06, 0x80, 0xff, 0x01, 0x01 },
                    { 0x06, 0x14, 0x00, 0x28, 0x2c },
                    { 0x06, 0x94, 0x00, 0x29, 0x29 },
                    { 0x0e, 0x00, 0x00, 0x00, 0x44 }, // RRC (HL)
                    { 0x0e, 0x00, 0xff, 0x00, 0x44 },
                    { 0x0e, 0x01, 0x00, 0x80, 0x81 },
                    { 0x0e, 0x01, 0xff, 0x80, 0x81 },
                    { 0x0e, 0x80, 0x00, 0x40, 0x00 },
                    { 0x0e, 0x80, 0xff, 0x40, 0x00 },
                    { 0x0e, 0x50, 0x00, 0x28, 0x2c },
                    { 0x0e, 0x51, 0x00, 0xa8, 0xa9 },
                    { 0x16, 0x00, 0x00, 0x00, 0x44 }, // RL (HL)
                    { 0x16, 0x00, 0xff, 0x01, 0x00 },
                    { 0x16, 0x01, 0x00, 0x02, 0x00 },
                    { 0x16, 0x01, 0xff, 0x03, 0x04 },
                    { 0x16, 0x80, 0x00, 0x00, 0x45 },
                    { 0x16, 0x80, 0xff, 0x01, 0x01 },
                    { 0x16, 0x14, 0x00, 0x28, 0x2c },
                    { 0x1e, 0x00, 0x00, 0x00, 0x44 }, // RR (HL)
                    { 0x1e, 0x00, 0xff, 0x80, 0x80 },
                    { 0x1e, 0x01, 0x00, 0x00, 0x45 },
                    { 0x1e, 0x01, 0xff, 0x80, 0x81 },
                    { 0x1e, 0x80, 0x00, 0x40, 0x00 },
                    { 0x1e, 0x80, 0xff, 0xc0, 0x84 },
                    { 0x1e, 0x50, 0x00, 0x28, 0x2c },
                    { 0x26, 0x00, 0x00, 0x00, 0x44 }, // SLA (HL)
                    { 0x26, 0x00, 0xff, 0x00, 0x44 },
                    { 0x26, 0x01, 0x00, 0x02, 0x00 },
                    { 0x26, 0x01, 0xff, 0x02, 0x00 },
                    { 0x26, 0x80, 0x00, 0x00, 0x45 },
                    { 0x26, 0x80, 0xff, 0x00, 0x45 },
                    { 0x26, 0x14, 0x00, 0x28, 0x2c },
                    { 0x2e, 0x00, 0x00, 0x00, 0x44 }, // SRA (HL)
                    { 0x2e, 0x00, 0xff, 0x00, 0x44 },
                    { 0x2e, 0x01, 0x00, 0x00, 0x45 },
                    { 0x2e, 0x01, 0xff, 0x00, 0x45 },
                    { 0x2e, 0x80, 0x00, 0xc0, 0x84 },
                    { 0x2e, 0x80, 0xff, 0xc0, 0x84 },
                    { 0x2e, 0x50, 0x00, 0x28, 0x2c },
                    { 0x36, 0x00, 0x00, 0x01, 0x00 }, // SLL (HL)
                    { 0x36, 0x00, 0xff, 0x01, 0x00 },
                    { 0x36, 0x01, 0x00, 0x03, 0x04 },
                    { 0x36, 0x01, 0xff, 0x03, 0x04 },
                    { 0x36, 0x80, 0x00, 0x01, 0x01 },
                    { 0x36, 0x80, 0xff, 0x01, 0x01 },
                    { 0x36, 0x14, 0xff, 0x29, 0x28 },
                    { 0x3e, 0x00, 0x00, 0x00, 0x44 }, // SRL (HL)
                    { 0x3e, 0x00, 0xff, 0x00, 0x44 },
                    { 0x3e, 0x01, 0x00, 0x00, 0x45 },
                    { 0x3e, 0x01, 0xff, 0x00, 0x45 },
                    { 0x3e, 0x80, 0x00, 0x40, 0x00 },
                    { 0x3e, 0x80, 0xff, 0x40, 0x00 },
                    { 0x3e, 0x50, 0x00, 0x28, 0x2c },
                };

            [Theory]
            [MemberData(nameof(CbPrefixRotateShiftIndirectHlCalcCases))]
            public void CbPrefixRotateShiftIndirectHlCalc_CompletesInFifteenTStates_AndAdvancesPcAndR(
                byte opCode,
                byte value,
                byte flags,
                byte expectedValue,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, opCode);
                bus.LoadAt(0x1233, 0xff, value, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.F = flags;

                // CBプレフィクスをスキップ
                TestHelper.SkipTick(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xff, bus.ReadByte(0x1233));
                Assert.Equal(value, bus.ReadByte(0x1234));
                Assert.Equal(0xff, bus.ReadByte(0x1235));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xff, bus.ReadByte(0x1233));
                    Assert.Equal(value, bus.ReadByte(0x1234));
                    Assert.Equal(0xff, bus.ReadByte(0x1235));
                }

                // 8〜11 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 4, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xff, bus.ReadByte(0x1233));
                    Assert.Equal(value, bus.ReadByte(0x1234));
                    Assert.Equal(0xff, bus.ReadByte(0x1235));
                }

                // 12〜14 Tステート目：MemoryWriteへ遷移
                for (var t = 12; t <= 14; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 12, 3, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(expectedFlags, cpu.State.F);
                    Assert.Equal(0xff, bus.ReadByte(0x1233));
                    Assert.Equal(value, bus.ReadByte(0x1234));
                    Assert.Equal(0xff, bus.ReadByte(0x1235));
                }

                // 15 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal(0xff, bus.ReadByte(0x1233));
                Assert.Equal(expectedValue, bus.ReadByte(0x1234));
                Assert.Equal(0xff, bus.ReadByte(0x1235));
            }
        }
    }
}
