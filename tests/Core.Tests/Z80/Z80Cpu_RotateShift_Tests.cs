using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_RotateShift_Tests
        {
            [Theory]
            [InlineData(0x07, 0x00, 0xff, 0x00, 0xc4)] // RLCA
            [InlineData(0x07, 0x55, 0x00, 0xaa, 0x28)]
            [InlineData(0x07, 0x80, 0x00, 0x01, 0x01)]
            [InlineData(0x07, 0xaa, 0xff, 0x55, 0xc5)]
            [InlineData(0x0f, 0x00, 0xff, 0x00, 0xc4)] // RRCA
            [InlineData(0x0f, 0x01, 0x00, 0x80, 0x01)]
            [InlineData(0x0f, 0x55, 0xff, 0xaa, 0xed)]
            [InlineData(0x0f, 0xaa, 0x00, 0x55, 0x00)]
            [InlineData(0x17, 0x00, 0xff, 0x01, 0xc4)] // RLA
            [InlineData(0x17, 0x55, 0x00, 0xaa, 0x28)]
            [InlineData(0x17, 0x80, 0x00, 0x00, 0x01)]
            [InlineData(0x17, 0xaa, 0xff, 0x55, 0xc5)]
            [InlineData(0x1f, 0x00, 0xff, 0x80, 0xc4)] // RRA
            [InlineData(0x1f, 0x01, 0x00, 0x00, 0x01)]
            [InlineData(0x1f, 0x55, 0xff, 0xaa, 0xed)]
            [InlineData(0x1f, 0xaa, 0x00, 0x55, 0x00)]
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
                cpu.Reset();
                cpu.State.A = value;
                cpu.State.F = flags;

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

            [Theory]
            [InlineData(0x00, 0x00, 0x00, 0x00, 0x44)] // RLC B
            [InlineData(0x00, 0x00, 0xff, 0x00, 0x44)]
            [InlineData(0x00, 0x01, 0x00, 0x02, 0x00)]
            [InlineData(0x00, 0x01, 0xff, 0x02, 0x00)]
            [InlineData(0x00, 0x80, 0x00, 0x01, 0x01)]
            [InlineData(0x00, 0x80, 0xff, 0x01, 0x01)]
            [InlineData(0x00, 0x14, 0x00, 0x28, 0x2c)]
            [InlineData(0x00, 0x94, 0x00, 0x29, 0x29)]
            [InlineData(0x08, 0x00, 0x00, 0x00, 0x44)] // RRC B
            [InlineData(0x08, 0x00, 0xff, 0x00, 0x44)]
            [InlineData(0x08, 0x01, 0x00, 0x80, 0x81)]
            [InlineData(0x08, 0x01, 0xff, 0x80, 0x81)]
            [InlineData(0x08, 0x80, 0x00, 0x40, 0x00)]
            [InlineData(0x08, 0x80, 0xff, 0x40, 0x00)]
            [InlineData(0x08, 0x50, 0x00, 0x28, 0x2c)]
            [InlineData(0x08, 0x51, 0x00, 0xa8, 0xa9)]
            [InlineData(0x10, 0x00, 0x00, 0x00, 0x44)] // RL B
            [InlineData(0x10, 0x00, 0xff, 0x01, 0x00)]
            [InlineData(0x10, 0x01, 0x00, 0x02, 0x00)]
            [InlineData(0x10, 0x01, 0xff, 0x03, 0x04)]
            [InlineData(0x10, 0x80, 0x00, 0x00, 0x45)]
            [InlineData(0x10, 0x80, 0xff, 0x01, 0x01)]
            [InlineData(0x10, 0x14, 0x00, 0x28, 0x2c)]
            [InlineData(0x18, 0x00, 0x00, 0x00, 0x44)] // RR B
            [InlineData(0x18, 0x00, 0xff, 0x80, 0x80)]
            [InlineData(0x18, 0x01, 0x00, 0x00, 0x45)]
            [InlineData(0x18, 0x01, 0xff, 0x80, 0x81)]
            [InlineData(0x18, 0x80, 0x00, 0x40, 0x00)]
            [InlineData(0x18, 0x80, 0xff, 0xc0, 0x84)]
            [InlineData(0x18, 0x50, 0x00, 0x28, 0x2c)]
            [InlineData(0x20, 0x00, 0x00, 0x00, 0x44)] // SLA B
            [InlineData(0x20, 0x00, 0xff, 0x00, 0x44)]
            [InlineData(0x20, 0x01, 0x00, 0x02, 0x00)]
            [InlineData(0x20, 0x01, 0xff, 0x02, 0x00)]
            [InlineData(0x20, 0x80, 0x00, 0x00, 0x45)]
            [InlineData(0x20, 0x80, 0xff, 0x00, 0x45)]
            [InlineData(0x20, 0x14, 0x00, 0x28, 0x2c)]
            [InlineData(0x28, 0x00, 0x00, 0x00, 0x44)] // SRA B
            [InlineData(0x28, 0x00, 0xff, 0x00, 0x44)]
            [InlineData(0x28, 0x01, 0x00, 0x00, 0x45)]
            [InlineData(0x28, 0x01, 0xff, 0x00, 0x45)]
            [InlineData(0x28, 0x80, 0x00, 0xc0, 0x84)]
            [InlineData(0x28, 0x80, 0xff, 0xc0, 0x84)]
            [InlineData(0x28, 0x50, 0x00, 0x28, 0x2c)]
            [InlineData(0x30, 0x00, 0x00, 0x01, 0x00)] // SLL B
            [InlineData(0x30, 0x00, 0xff, 0x01, 0x00)]
            [InlineData(0x30, 0x01, 0x00, 0x03, 0x04)]
            [InlineData(0x30, 0x01, 0xff, 0x03, 0x04)]
            [InlineData(0x30, 0x80, 0x00, 0x01, 0x01)]
            [InlineData(0x30, 0x80, 0xff, 0x01, 0x01)]
            [InlineData(0x30, 0x14, 0xff, 0x29, 0x28)]
            [InlineData(0x38, 0x00, 0x00, 0x00, 0x44)] // SRL B
            [InlineData(0x38, 0x00, 0xff, 0x00, 0x44)]
            [InlineData(0x38, 0x01, 0x00, 0x00, 0x45)]
            [InlineData(0x38, 0x01, 0xff, 0x00, 0x45)]
            [InlineData(0x38, 0x80, 0x00, 0x40, 0x00)]
            [InlineData(0x38, 0x80, 0xff, 0x40, 0x00)]
            [InlineData(0x38, 0x50, 0x00, 0x28, 0x2c)]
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
                TestHelper.AdvanceTicks(cpu, 4);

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

            [Theory]
            [InlineData(0x00, Register8.B, 0x01, 0x02)] // RLC B
            [InlineData(0x01, Register8.C, 0x01, 0x02)] // RLC C
            [InlineData(0x02, Register8.D, 0x01, 0x02)] // RLC D
            [InlineData(0x03, Register8.E, 0x01, 0x02)] // RLC E
            [InlineData(0x04, Register8.H, 0x01, 0x02)] // RLC H
            [InlineData(0x05, Register8.L, 0x01, 0x02)] // RLC L
            [InlineData(0x07, Register8.A, 0x01, 0x02)] // RLC A
            [InlineData(0x08, Register8.B, 0x80, 0x40)] // RRC B
            [InlineData(0x09, Register8.C, 0x80, 0x40)] // RRC C
            [InlineData(0x0a, Register8.D, 0x80, 0x40)] // RRC D
            [InlineData(0x0b, Register8.E, 0x80, 0x40)] // RRC E
            [InlineData(0x0c, Register8.H, 0x80, 0x40)] // RRC H
            [InlineData(0x0d, Register8.L, 0x80, 0x40)] // RRC L
            [InlineData(0x0f, Register8.A, 0x80, 0x40)] // RRC A
            [InlineData(0x10, Register8.B, 0x01, 0x02)] // RL B
            [InlineData(0x11, Register8.C, 0x01, 0x02)] // RL C
            [InlineData(0x12, Register8.D, 0x01, 0x02)] // RL D
            [InlineData(0x13, Register8.E, 0x01, 0x02)] // RL E
            [InlineData(0x14, Register8.H, 0x01, 0x02)] // RL H
            [InlineData(0x15, Register8.L, 0x01, 0x02)] // RL L
            [InlineData(0x17, Register8.A, 0x01, 0x02)] // RL A
            [InlineData(0x18, Register8.B, 0x80, 0x40)] // RR B
            [InlineData(0x19, Register8.C, 0x80, 0x40)] // RR C
            [InlineData(0x1a, Register8.D, 0x80, 0x40)] // RR D
            [InlineData(0x1b, Register8.E, 0x80, 0x40)] // RR E
            [InlineData(0x1c, Register8.H, 0x80, 0x40)] // RR H
            [InlineData(0x1d, Register8.L, 0x80, 0x40)] // RR L
            [InlineData(0x1f, Register8.A, 0x80, 0x40)] // RR A
            [InlineData(0x20, Register8.B, 0x01, 0x02)] // SLA B
            [InlineData(0x21, Register8.C, 0x01, 0x02)] // SLA C
            [InlineData(0x22, Register8.D, 0x01, 0x02)] // SLA D
            [InlineData(0x23, Register8.E, 0x01, 0x02)] // SLA E
            [InlineData(0x24, Register8.H, 0x01, 0x02)] // SLA H
            [InlineData(0x25, Register8.L, 0x01, 0x02)] // SLA L
            [InlineData(0x27, Register8.A, 0x01, 0x02)] // SLA A
            [InlineData(0x28, Register8.B, 0x80, 0xc0)] // SRA B
            [InlineData(0x29, Register8.C, 0x80, 0xc0)] // SRA C
            [InlineData(0x2a, Register8.D, 0x80, 0xc0)] // SRA D
            [InlineData(0x2b, Register8.E, 0x80, 0xc0)] // SRA E
            [InlineData(0x2c, Register8.H, 0x80, 0xc0)] // SRA H
            [InlineData(0x2d, Register8.L, 0x80, 0xc0)] // SRA L
            [InlineData(0x2f, Register8.A, 0x80, 0xc0)] // SRA A
            [InlineData(0x30, Register8.B, 0x01, 0x03)] // SLL B
            [InlineData(0x31, Register8.C, 0x01, 0x03)] // SLL C
            [InlineData(0x32, Register8.D, 0x01, 0x03)] // SLL D
            [InlineData(0x33, Register8.E, 0x01, 0x03)] // SLL E
            [InlineData(0x34, Register8.H, 0x01, 0x03)] // SLL H
            [InlineData(0x35, Register8.L, 0x01, 0x03)] // SLL L
            [InlineData(0x37, Register8.A, 0x01, 0x03)] // SLL A
            [InlineData(0x38, Register8.B, 0x80, 0x40)] // SRL B
            [InlineData(0x39, Register8.C, 0x80, 0x40)] // SRL C
            [InlineData(0x3a, Register8.D, 0x80, 0x40)] // SRL D
            [InlineData(0x3b, Register8.E, 0x80, 0x40)] // SRL E
            [InlineData(0x3c, Register8.H, 0x80, 0x40)] // SRL H
            [InlineData(0x3d, Register8.L, 0x80, 0x40)] // SRL L
            [InlineData(0x3f, Register8.A, 0x80, 0x40)] // SRL A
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
                foreach (var (_, r) in Z80State.GetRegister8List(RegisterGroup.Default))
                {
                    cpu.State.SetRegister(r, (byte)(r == register ? value : 0x5a));
                }

                TestHelper.AdvanceTicks(cpu, 8);

                foreach (var (_, r) in Z80State.GetRegister8List(RegisterGroup.Default))
                {
                    Assert.Equal(r == register ? expectedValue : 0x5a, cpu.State.GetRegister(r));
                }
            }

            [Theory]
            [InlineData(0x06, 0x00, 0x00, 0x00, 0x44)] // RLC (HL)
            [InlineData(0x06, 0x00, 0xff, 0x00, 0x44)]
            [InlineData(0x06, 0x01, 0x00, 0x02, 0x00)]
            [InlineData(0x06, 0x01, 0xff, 0x02, 0x00)]
            [InlineData(0x06, 0x80, 0x00, 0x01, 0x01)]
            [InlineData(0x06, 0x80, 0xff, 0x01, 0x01)]
            [InlineData(0x06, 0x14, 0x00, 0x28, 0x2c)]
            [InlineData(0x06, 0x94, 0x00, 0x29, 0x29)]
            [InlineData(0x0e, 0x00, 0x00, 0x00, 0x44)] // RRC (HL)
            [InlineData(0x0e, 0x00, 0xff, 0x00, 0x44)]
            [InlineData(0x0e, 0x01, 0x00, 0x80, 0x81)]
            [InlineData(0x0e, 0x01, 0xff, 0x80, 0x81)]
            [InlineData(0x0e, 0x80, 0x00, 0x40, 0x00)]
            [InlineData(0x0e, 0x80, 0xff, 0x40, 0x00)]
            [InlineData(0x0e, 0x50, 0x00, 0x28, 0x2c)]
            [InlineData(0x0e, 0x51, 0x00, 0xa8, 0xa9)]
            [InlineData(0x16, 0x00, 0x00, 0x00, 0x44)] // RL (HL)
            [InlineData(0x16, 0x00, 0xff, 0x01, 0x00)]
            [InlineData(0x16, 0x01, 0x00, 0x02, 0x00)]
            [InlineData(0x16, 0x01, 0xff, 0x03, 0x04)]
            [InlineData(0x16, 0x80, 0x00, 0x00, 0x45)]
            [InlineData(0x16, 0x80, 0xff, 0x01, 0x01)]
            [InlineData(0x16, 0x14, 0x00, 0x28, 0x2c)]
            [InlineData(0x1e, 0x00, 0x00, 0x00, 0x44)] // RR (HL)
            [InlineData(0x1e, 0x00, 0xff, 0x80, 0x80)]
            [InlineData(0x1e, 0x01, 0x00, 0x00, 0x45)]
            [InlineData(0x1e, 0x01, 0xff, 0x80, 0x81)]
            [InlineData(0x1e, 0x80, 0x00, 0x40, 0x00)]
            [InlineData(0x1e, 0x80, 0xff, 0xc0, 0x84)]
            [InlineData(0x1e, 0x50, 0x00, 0x28, 0x2c)]
            [InlineData(0x26, 0x00, 0x00, 0x00, 0x44)] // SLA (HL)
            [InlineData(0x26, 0x00, 0xff, 0x00, 0x44)]
            [InlineData(0x26, 0x01, 0x00, 0x02, 0x00)]
            [InlineData(0x26, 0x01, 0xff, 0x02, 0x00)]
            [InlineData(0x26, 0x80, 0x00, 0x00, 0x45)]
            [InlineData(0x26, 0x80, 0xff, 0x00, 0x45)]
            [InlineData(0x26, 0x14, 0x00, 0x28, 0x2c)]
            [InlineData(0x2e, 0x00, 0x00, 0x00, 0x44)] // SRA (HL)
            [InlineData(0x2e, 0x00, 0xff, 0x00, 0x44)]
            [InlineData(0x2e, 0x01, 0x00, 0x00, 0x45)]
            [InlineData(0x2e, 0x01, 0xff, 0x00, 0x45)]
            [InlineData(0x2e, 0x80, 0x00, 0xc0, 0x84)]
            [InlineData(0x2e, 0x80, 0xff, 0xc0, 0x84)]
            [InlineData(0x2e, 0x50, 0x00, 0x28, 0x2c)]
            [InlineData(0x36, 0x00, 0x00, 0x01, 0x00)] // SLL (HL)
            [InlineData(0x36, 0x00, 0xff, 0x01, 0x00)]
            [InlineData(0x36, 0x01, 0x00, 0x03, 0x04)]
            [InlineData(0x36, 0x01, 0xff, 0x03, 0x04)]
            [InlineData(0x36, 0x80, 0x00, 0x01, 0x01)]
            [InlineData(0x36, 0x80, 0xff, 0x01, 0x01)]
            [InlineData(0x36, 0x14, 0xff, 0x29, 0x28)]
            [InlineData(0x3e, 0x00, 0x00, 0x00, 0x44)] // SRL (HL)
            [InlineData(0x3e, 0x00, 0xff, 0x00, 0x44)]
            [InlineData(0x3e, 0x01, 0x00, 0x00, 0x45)]
            [InlineData(0x3e, 0x01, 0xff, 0x00, 0x45)]
            [InlineData(0x3e, 0x80, 0x00, 0x40, 0x00)]
            [InlineData(0x3e, 0x80, 0xff, 0x40, 0x00)]
            [InlineData(0x3e, 0x50, 0x00, 0x28, 0x2c)]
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
                TestHelper.AdvanceTicks(cpu, 4);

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

            [Theory]
            [InlineData(0x67, 0x00, 0x88, 0xff, 0x08, 0x08, 0x09)] // RRD
            [InlineData(0x67, 0x12, 0x34, 0xff, 0x14, 0x23, 0x05)]
            [InlineData(0x67, 0x20, 0x10, 0x00, 0x20, 0x01, 0x20)]
            [InlineData(0x67, 0x05, 0xa0, 0x00, 0x00, 0x5a, 0x44)]
            [InlineData(0x67, 0x05, 0xa0, 0xff, 0x00, 0x5a, 0x45)]
            [InlineData(0x67, 0xa0, 0x58, 0x00, 0xa8, 0x05, 0xa8)]
            [InlineData(0x67, 0xff, 0xff, 0xff, 0xff, 0xff, 0xad)]
            [InlineData(0x6f, 0x00, 0x88, 0xff, 0x08, 0x80, 0x09)] // RLD
            [InlineData(0x6f, 0x05, 0x0a, 0x00, 0x00, 0xa5, 0x44)]
            [InlineData(0x6f, 0x05, 0x0a, 0xff, 0x00, 0xa5, 0x45)]
            [InlineData(0x6f, 0x12, 0x34, 0xff, 0x13, 0x42, 0x01)]
            [InlineData(0x6f, 0x20, 0x01, 0x00, 0x20, 0x10, 0x20)]
            [InlineData(0x6f, 0xa0, 0x85, 0x00, 0xa8, 0x50, 0xa8)]
            [InlineData(0x6f, 0xff, 0xff, 0xff, 0xff, 0xff, 0xad)]
            public void RldRrd_CompletesInEighteenTStates_AndAdvancesPcAndR(
                byte opCode,
                byte a,
                byte value,
                byte flags,
                byte expectedA,
                byte expectedValue,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xed, opCode);
                bus.LoadAt(0x1233, 0xff, value, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.A = a;
                cpu.State.F = flags;
                cpu.State.WZ = 0x5a5a;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(a, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte(0x1233));
                Assert.Equal(value, bus.ReadByte(0x1234));
                Assert.Equal(0xff, bus.ReadByte(0x1235));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(0x1233));
                    Assert.Equal(value, bus.ReadByte(0x1234));
                    Assert.Equal(0xff, bus.ReadByte(0x1235));
                }

                // 8〜10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(0x1233));
                    Assert.Equal(value, bus.ReadByte(0x1234));
                    Assert.Equal(0xff, bus.ReadByte(0x1235));
                }

                // 11〜14 Tステート目：メモリの読み込みが完了し、Internalへ遷移
                for (var t = 11; t <= 14; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 11, 4, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(a, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(0x1233));
                    Assert.Equal(value, bus.ReadByte(0x1234));
                    Assert.Equal(0xff, bus.ReadByte(0x1235));
                }

                // 15〜17 Tステート目：演算が完了し、MemoryWriteへ遷移
                for (var t = 15; t <= 17; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 15, 3, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(expectedA, cpu.State.A);
                    Assert.Equal(expectedFlags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(0x1233));
                    Assert.Equal(value, bus.ReadByte(0x1234));
                    Assert.Equal(0xff, bus.ReadByte(0x1235));
                }

                // 18 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(expectedA, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal(0x1235, cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte(0x1233));
                Assert.Equal(expectedValue, bus.ReadByte(0x1234));
                Assert.Equal(0xff, bus.ReadByte(0x1235));
            }
        }
    }
}
