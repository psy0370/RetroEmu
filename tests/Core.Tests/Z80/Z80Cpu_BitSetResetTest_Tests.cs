using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_BitSetResetTest_Tests
        {
            public static TheoryData<byte, byte, byte, byte> BitRegCases =>
                new()
                {
                    { 0x40, 0x00, 0x00, 0x54 },
                    { 0x40, 0x00, 0xff, 0x55 },
                    { 0x40, 0x01, 0x00, 0x10 },
                    { 0x40, 0x01, 0xff, 0x11 },
                    { 0x78, 0x80, 0x00, 0x90 },
                    { 0x78, 0x80, 0xff, 0x91 },
                    { 0x78, 0x7f, 0x00, 0x7c },
                    { 0x78, 0x7f, 0xff, 0x7d },
                    { 0x40, 0x28, 0x00, 0x7c },
                    { 0x40, 0x28, 0xff, 0x7d },
                    { 0x40, 0xd7, 0x00, 0x10 },
                    { 0x40, 0xd7, 0xff, 0x11 },
                    { 0x58, 0x28, 0x00, 0x38 },
                    { 0x68, 0x28, 0xff, 0x39 },
                };

            [Theory]
            [MemberData(nameof(BitRegCases))]
            public void BitReg_CompletesInEightTStates_AndAdvancesPcAndR(
                byte opCode,
                byte value,
                byte flags,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, opCode); // BIT b, B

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

                // 8 Tステート目：ビットテストが完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(value, cpu.State.B);
                Assert.Equal(expectedFlags, cpu.State.F);
            }

            public static TheoryData<byte, Register8, int> BitRegTargetCases =>
                new()
                {
                    { 0x40, Register8.B, 0 }, // BIT 0, B
                    { 0x41, Register8.C, 0 }, // BIT 0, C
                    { 0x42, Register8.D, 0 }, // BIT 0, D
                    { 0x43, Register8.E, 0 }, // BIT 0, E
                    { 0x44, Register8.H, 0 }, // BIT 0, H
                    { 0x45, Register8.L, 0 }, // BIT 0, L
                    { 0x47, Register8.A, 0 }, // BIT 0, A
                    { 0x48, Register8.B, 1 }, // BIT 1, B
                    { 0x49, Register8.C, 1 }, // BIT 1, C
                    { 0x4a, Register8.D, 1 }, // BIT 1, D
                    { 0x4b, Register8.E, 1 }, // BIT 1, E
                    { 0x4c, Register8.H, 1 }, // BIT 1, H
                    { 0x4d, Register8.L, 1 }, // BIT 1, L
                    { 0x4f, Register8.A, 1 }, // BIT 1, A
                    { 0x50, Register8.B, 2 }, // BIT 2, B
                    { 0x51, Register8.C, 2 }, // BIT 2, C
                    { 0x52, Register8.D, 2 }, // BIT 2, D
                    { 0x53, Register8.E, 2 }, // BIT 2, E
                    { 0x54, Register8.H, 2 }, // BIT 2, H
                    { 0x55, Register8.L, 2 }, // BIT 2, L
                    { 0x57, Register8.A, 2 }, // BIT 2, A
                    { 0x58, Register8.B, 3 }, // BIT 3, B
                    { 0x59, Register8.C, 3 }, // BIT 3, C
                    { 0x5a, Register8.D, 3 }, // BIT 3, D
                    { 0x5b, Register8.E, 3 }, // BIT 3, E
                    { 0x5c, Register8.H, 3 }, // BIT 3, H
                    { 0x5d, Register8.L, 3 }, // BIT 3, L
                    { 0x5f, Register8.A, 3 }, // BIT 3, A
                    { 0x60, Register8.B, 4 }, // BIT 4, B
                    { 0x61, Register8.C, 4 }, // BIT 4, C
                    { 0x62, Register8.D, 4 }, // BIT 4, D
                    { 0x63, Register8.E, 4 }, // BIT 4, E
                    { 0x64, Register8.H, 4 }, // BIT 4, H
                    { 0x65, Register8.L, 4 }, // BIT 4, L
                    { 0x67, Register8.A, 4 }, // BIT 4, A
                    { 0x68, Register8.B, 5 }, // BIT 5, B
                    { 0x69, Register8.C, 5 }, // BIT 5, C
                    { 0x6a, Register8.D, 5 }, // BIT 5, D
                    { 0x6b, Register8.E, 5 }, // BIT 5, E
                    { 0x6c, Register8.H, 5 }, // BIT 5, H
                    { 0x6d, Register8.L, 5 }, // BIT 5, L
                    { 0x6f, Register8.A, 5 }, // BIT 5, A
                    { 0x70, Register8.B, 6 }, // BIT 6, B
                    { 0x71, Register8.C, 6 }, // BIT 6, C
                    { 0x72, Register8.D, 6 }, // BIT 6, D
                    { 0x73, Register8.E, 6 }, // BIT 6, E
                    { 0x74, Register8.H, 6 }, // BIT 6, H
                    { 0x75, Register8.L, 6 }, // BIT 6, L
                    { 0x77, Register8.A, 6 }, // BIT 6, A
                    { 0x78, Register8.B, 7 }, // BIT 7, B
                    { 0x79, Register8.C, 7 }, // BIT 7, C
                    { 0x7a, Register8.D, 7 }, // BIT 7, D
                    { 0x7b, Register8.E, 7 }, // BIT 7, E
                    { 0x7c, Register8.H, 7 }, // BIT 7, H
                    { 0x7d, Register8.L, 7 }, // BIT 7, L
                    { 0x7f, Register8.A, 7 }, // BIT 7, A
                };

            [Theory]
            [MemberData(nameof(BitRegTargetCases))]
            public void BitRegTarget_CompletesInEightTStates_AndAdvancesPcAndR(byte opCode, Register8 register, int bit)
            {
                foreach (var r in Enum.GetValues<Register8>())
                {
                    for (var b = 0; b <= 7; b++)
                    {
                        var bus = new TestBus();
                        bus.LoadAt(0x0000, 0xcb, opCode);

                        var cpu = new Z80Cpu(bus, bus);
                        cpu.Reset();
                        cpu.State.SetRegister(r, (byte)(0x01 << b));

                        TestHelper.SkipTick(cpu, 8);

                        Assert.Equal(r != register || b != bit, cpu.State.Zero);
                    }
                }
            }

            public static TheoryData<byte, byte, byte, ushort, byte> BitIndirectHlCases =>
                new()
                {
                    { 0x46, 0x00, 0x00, 0x0000, 0x54 },
                    { 0x46, 0x00, 0xff, 0x00ff, 0x55 },
                    { 0x46, 0x01, 0x00, 0x0000, 0x10 },
                    { 0x46, 0x01, 0xff, 0x00ff, 0x11 },
                    { 0x7e, 0x80, 0x00, 0x0000, 0x90 },
                    { 0x7e, 0x80, 0xff, 0x00ff, 0x91 },
                    { 0x7e, 0x7f, 0x00, 0x0000, 0x54 },
                    { 0x7e, 0x7f, 0xff, 0x00ff, 0x55 },
                    { 0x46, 0x28, 0x00, 0xd7ff, 0x54 },
                    { 0x46, 0x28, 0xff, 0xd7ff, 0x55 },
                    { 0x46, 0xd7, 0x00, 0x2800, 0x38 },
                    { 0x46, 0xd7, 0xff, 0x2800, 0x39 },
                    { 0x46, 0x20, 0x00, 0x0800, 0x5c },
                    { 0x46, 0x20, 0xff, 0x0800, 0x5d },
                    { 0x46, 0x08, 0x00, 0x2000, 0x74 },
                    { 0x46, 0x08, 0xff, 0x2000, 0x75 },
                    { 0x5e, 0x08, 0x00, 0x0000, 0x10 },
                    { 0x5e, 0x08, 0xff, 0x0000, 0x11 },
                    { 0x5e, 0x00, 0x00, 0x0800, 0x5c },
                    { 0x5e, 0x00, 0xff, 0x0800, 0x5d },
                    { 0x6e, 0x20, 0x00, 0x0000, 0x10 },
                    { 0x6e, 0x20, 0xff, 0x0000, 0x11 },
                    { 0x6e, 0x00, 0x00, 0x2000, 0x74 },
                    { 0x6e, 0x00, 0xff, 0x2000, 0x75 },
                };

            [Theory]
            [MemberData(nameof(BitIndirectHlCases))]
            public void BitIndirectHl_CompletesInTwelveTStates_AndAdvancesPcAndR(
                byte opCode,
                byte value,
                byte flags,
                ushort wz,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, opCode); // BIT b, (HL)
                bus.LoadAt(0x1233, 0xff, value, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.F = flags;
                cpu.State.WZ = wz;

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

                // 12 Tステート目：ビットテストが完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal(0xff, bus.ReadByte(0x1233));
                Assert.Equal(value, bus.ReadByte(0x1234));
                Assert.Equal(0xff, bus.ReadByte(0x1235));
            }
        }
    }
}
