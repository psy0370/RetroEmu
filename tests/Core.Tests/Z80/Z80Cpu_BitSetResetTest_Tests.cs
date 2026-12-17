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

                        TestHelper.AdvanceTicks(cpu, 8);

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

                // 12 Tステート目：ビットテストが完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal(0xff, bus.ReadByte(0x1233));
                Assert.Equal(value, bus.ReadByte(0x1234));
                Assert.Equal(0xff, bus.ReadByte(0x1235));
            }

            [Theory]
            [InlineData(0xc0, Register8.B, 0)] // SET 0, B
            [InlineData(0xc1, Register8.C, 0)] // SET 0, C
            [InlineData(0xc2, Register8.D, 0)] // SET 0, D
            [InlineData(0xc3, Register8.E, 0)] // SET 0, E
            [InlineData(0xc4, Register8.H, 0)] // SET 0, H
            [InlineData(0xc5, Register8.L, 0)] // SET 0, L
            [InlineData(0xc7, Register8.A, 0)] // SET 0, A
            [InlineData(0xc8, Register8.B, 1)] // SET 1, B
            [InlineData(0xc9, Register8.C, 1)] // SET 1, C
            [InlineData(0xca, Register8.D, 1)] // SET 1, D
            [InlineData(0xcb, Register8.E, 1)] // SET 1, E
            [InlineData(0xcc, Register8.H, 1)] // SET 1, H
            [InlineData(0xcd, Register8.L, 1)] // SET 1, L
            [InlineData(0xcf, Register8.A, 1)] // SET 1, A
            [InlineData(0xd0, Register8.B, 2)] // SET 2, B
            [InlineData(0xd1, Register8.C, 2)] // SET 2, C
            [InlineData(0xd2, Register8.D, 2)] // SET 2, D
            [InlineData(0xd3, Register8.E, 2)] // SET 2, E
            [InlineData(0xd4, Register8.H, 2)] // SET 2, H
            [InlineData(0xd5, Register8.L, 2)] // SET 2, L
            [InlineData(0xd7, Register8.A, 2)] // SET 2, A
            [InlineData(0xd8, Register8.B, 3)] // SET 3, B
            [InlineData(0xd9, Register8.C, 3)] // SET 3, C
            [InlineData(0xda, Register8.D, 3)] // SET 3, D
            [InlineData(0xdb, Register8.E, 3)] // SET 3, E
            [InlineData(0xdc, Register8.H, 3)] // SET 3, H
            [InlineData(0xdd, Register8.L, 3)] // SET 3, L
            [InlineData(0xdf, Register8.A, 3)] // SET 3, A
            [InlineData(0xe0, Register8.B, 4)] // SET 4, B
            [InlineData(0xe1, Register8.C, 4)] // SET 4, C
            [InlineData(0xe2, Register8.D, 4)] // SET 4, D
            [InlineData(0xe3, Register8.E, 4)] // SET 4, E
            [InlineData(0xe4, Register8.H, 4)] // SET 4, H
            [InlineData(0xe5, Register8.L, 4)] // SET 4, L
            [InlineData(0xe7, Register8.A, 4)] // SET 4, A
            [InlineData(0xe8, Register8.B, 5)] // SET 5, B
            [InlineData(0xe9, Register8.C, 5)] // SET 5, C
            [InlineData(0xea, Register8.D, 5)] // SET 5, D
            [InlineData(0xeb, Register8.E, 5)] // SET 5, E
            [InlineData(0xec, Register8.H, 5)] // SET 5, H
            [InlineData(0xed, Register8.L, 5)] // SET 5, L
            [InlineData(0xef, Register8.A, 5)] // SET 5, A
            [InlineData(0xf0, Register8.B, 6)] // SET 6, B
            [InlineData(0xf1, Register8.C, 6)] // SET 6, C
            [InlineData(0xf2, Register8.D, 6)] // SET 6, D
            [InlineData(0xf3, Register8.E, 6)] // SET 6, E
            [InlineData(0xf4, Register8.H, 6)] // SET 6, H
            [InlineData(0xf5, Register8.L, 6)] // SET 6, L
            [InlineData(0xf7, Register8.A, 6)] // SET 6, A
            [InlineData(0xf8, Register8.B, 7)] // SET 7, B
            [InlineData(0xf9, Register8.C, 7)] // SET 7, C
            [InlineData(0xfa, Register8.D, 7)] // SET 7, D
            [InlineData(0xfb, Register8.E, 7)] // SET 7, E
            [InlineData(0xfc, Register8.H, 7)] // SET 7, H
            [InlineData(0xfd, Register8.L, 7)] // SET 7, L
            [InlineData(0xff, Register8.A, 7)] // SET 7, A
            public void SetReg_CompletesInEightTStates_AndAdvancesPcAndR(byte opCode, Register8 register, int bit)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();

                foreach (var r in Enum.GetValues<Register8>())
                {
                    cpu.State.SetRegister(r, 0xaa);
                }

                // CBプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                foreach (var r in Enum.GetValues<Register8>())
                {
                    Assert.Equal(0xaa, cpu.State.GetRegister(r));
                }

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    foreach (var r in Enum.GetValues<Register8>())
                    {
                        Assert.Equal(0xaa, cpu.State.GetRegister(r));
                    }
                }

                // 8 Tステート目：ビットセットが完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                foreach (var r in Enum.GetValues<Register8>())
                {
                    Assert.Equal(r == register ? 0xaa | 0x01 << bit : 0xaa, cpu.State.GetRegister(r));
                }
            }

            [Theory]
            [InlineData(0xc6, 0)] // SET 0, (HL)
            [InlineData(0xce, 1)] // SET 1, (HL)
            [InlineData(0xd6, 2)] // SET 2, (HL)
            [InlineData(0xde, 3)] // SET 3, (HL)
            [InlineData(0xe6, 4)] // SET 4, (HL)
            [InlineData(0xee, 5)] // SET 5, (HL)
            [InlineData(0xf6, 6)] // SET 6, (HL)
            [InlineData(0xfe, 7)] // SET 7, (HL)
            public void SetIndirectHl_CompletesInFifteenTStates_AndAdvancesPcAndR(byte opCode, int bit)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, opCode);
                bus.LoadAt(0x1233, 0x00, 0xaa, 0x00);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;

                // CBプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x00, bus.ReadByte(0x1233));
                Assert.Equal(0xaa, bus.ReadByte(0x1234));
                Assert.Equal(0x00, bus.ReadByte(0x1235));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(0x00, bus.ReadByte(0x1233));
                    Assert.Equal(0xaa, bus.ReadByte(0x1234));
                    Assert.Equal(0x00, bus.ReadByte(0x1235));
                }

                // 8〜11 Tステート目：PCが進んでMemoryWriteへ遷移
                for (var t = 8; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 4, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x00, bus.ReadByte(0x1233));
                    Assert.Equal(0xaa, bus.ReadByte(0x1234));
                    Assert.Equal(0x00, bus.ReadByte(0x1235));
                }

                // 12〜14 Tステート目：メモリの読み込みとビットセットが完了しが完了し、MemoryWriteへ遷移
                for (var t = 12; t <= 14; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 12, 3, pc: 0x0002, r: 0x02);
                    Assert.Equal(0x00, bus.ReadByte(0x1233));
                    Assert.Equal(0xaa, bus.ReadByte(0x1234));
                    Assert.Equal(0x00, bus.ReadByte(0x1235));
                }

                // 15 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(0x00, bus.ReadByte(0x1233));
                Assert.Equal(0xaa | 0x01 << bit, bus.ReadByte(0x1234));
                Assert.Equal(0x00, bus.ReadByte(0x1235));
            }

            [Theory]
            [InlineData(0x80, Register8.B, 0)] // RES 0, B
            [InlineData(0x81, Register8.C, 0)] // RES 0, C
            [InlineData(0x82, Register8.D, 0)] // RES 0, D
            [InlineData(0x83, Register8.E, 0)] // RES 0, E
            [InlineData(0x84, Register8.H, 0)] // RES 0, H
            [InlineData(0x85, Register8.L, 0)] // RES 0, L
            [InlineData(0x87, Register8.A, 0)] // RES 0, A
            [InlineData(0x88, Register8.B, 1)] // RES 1, B
            [InlineData(0x89, Register8.C, 1)] // RES 1, C
            [InlineData(0x8a, Register8.D, 1)] // RES 1, D
            [InlineData(0x8b, Register8.E, 1)] // RES 1, E
            [InlineData(0x8c, Register8.H, 1)] // RES 1, H
            [InlineData(0x8d, Register8.L, 1)] // RES 1, L
            [InlineData(0x8f, Register8.A, 1)] // RES 1, A
            [InlineData(0x90, Register8.B, 2)] // RES 2, B
            [InlineData(0x91, Register8.C, 2)] // RES 2, C
            [InlineData(0x92, Register8.D, 2)] // RES 2, D
            [InlineData(0x93, Register8.E, 2)] // RES 2, E
            [InlineData(0x94, Register8.H, 2)] // RES 2, H
            [InlineData(0x95, Register8.L, 2)] // RES 2, L
            [InlineData(0x97, Register8.A, 2)] // RES 2, A
            [InlineData(0x98, Register8.B, 3)] // RES 3, B
            [InlineData(0x99, Register8.C, 3)] // RES 3, C
            [InlineData(0x9a, Register8.D, 3)] // RES 3, D
            [InlineData(0x9b, Register8.E, 3)] // RES 3, E
            [InlineData(0x9c, Register8.H, 3)] // RES 3, H
            [InlineData(0x9d, Register8.L, 3)] // RES 3, L
            [InlineData(0x9f, Register8.A, 3)] // RES 3, A
            [InlineData(0xa0, Register8.B, 4)] // RES 4, B
            [InlineData(0xa1, Register8.C, 4)] // RES 4, C
            [InlineData(0xa2, Register8.D, 4)] // RES 4, D
            [InlineData(0xa3, Register8.E, 4)] // RES 4, E
            [InlineData(0xa4, Register8.H, 4)] // RES 4, H
            [InlineData(0xa5, Register8.L, 4)] // RES 4, L
            [InlineData(0xa7, Register8.A, 4)] // RES 4, A
            [InlineData(0xa8, Register8.B, 5)] // RES 5, B
            [InlineData(0xa9, Register8.C, 5)] // RES 5, C
            [InlineData(0xaa, Register8.D, 5)] // RES 5, D
            [InlineData(0xab, Register8.E, 5)] // RES 5, E
            [InlineData(0xac, Register8.H, 5)] // RES 5, H
            [InlineData(0xad, Register8.L, 5)] // RES 5, L
            [InlineData(0xaf, Register8.A, 5)] // RES 5, A
            [InlineData(0xb0, Register8.B, 6)] // RES 6, B
            [InlineData(0xb1, Register8.C, 6)] // RES 6, C
            [InlineData(0xb2, Register8.D, 6)] // RES 6, D
            [InlineData(0xb3, Register8.E, 6)] // RES 6, E
            [InlineData(0xb4, Register8.H, 6)] // RES 6, H
            [InlineData(0xb5, Register8.L, 6)] // RES 6, L
            [InlineData(0xb7, Register8.A, 6)] // RES 6, A
            [InlineData(0xb8, Register8.B, 7)] // RES 7, B
            [InlineData(0xb9, Register8.C, 7)] // RES 7, C
            [InlineData(0xba, Register8.D, 7)] // RES 7, D
            [InlineData(0xbb, Register8.E, 7)] // RES 7, E
            [InlineData(0xbc, Register8.H, 7)] // RES 7, H
            [InlineData(0xbd, Register8.L, 7)] // RES 7, L
            [InlineData(0xbf, Register8.A, 7)] // RES 7, A
            public void ResetReg_CompletesInEightTStates_AndAdvancesPcAndR(byte opCode, Register8 register, int bit)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();

                foreach (var r in Enum.GetValues<Register8>())
                {
                    cpu.State.SetRegister(r, 0xaa);
                }

                // CBプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                foreach (var r in Enum.GetValues<Register8>())
                {
                    Assert.Equal(0xaa, cpu.State.GetRegister(r));
                }

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    foreach (var r in Enum.GetValues<Register8>())
                    {
                        Assert.Equal(0xaa, cpu.State.GetRegister(r));
                    }
                }

                // 8 Tステート目：ビットリセットが完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                foreach (var r in Enum.GetValues<Register8>())
                {
                    Assert.Equal(r == register ? 0xaa & ~(0x01 << bit) : 0xaa, cpu.State.GetRegister(r));
                }
            }

            [Theory]
            [InlineData(0x86, 0)] // RES 0, (HL)
            [InlineData(0x8e, 1)] // RES 1, (HL)
            [InlineData(0x96, 2)] // RES 2, (HL)
            [InlineData(0x9e, 3)] // RES 3, (HL)
            [InlineData(0xa6, 4)] // RES 4, (HL)
            [InlineData(0xae, 5)] // RES 5, (HL)
            [InlineData(0xb6, 6)] // RES 6, (HL)
            [InlineData(0xbe, 7)] // RES 7, (HL)
            public void ResetIndirectHl_CompletesInFifteenTStates_AndAdvancesPcAndR(byte opCode, int bit)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xcb, opCode);
                bus.LoadAt(0x1233, 0xff, 0xaa, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;

                // CBプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0xff, bus.ReadByte(0x1233));
                Assert.Equal(0xaa, bus.ReadByte(0x1234));
                Assert.Equal(0xff, bus.ReadByte(0x1235));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(0xff, bus.ReadByte(0x1233));
                    Assert.Equal(0xaa, bus.ReadByte(0x1234));
                    Assert.Equal(0xff, bus.ReadByte(0x1235));
                }

                // 8〜11 Tステート目：PCが進んでMemoryWriteへ遷移
                for (var t = 8; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 4, pc: 0x0002, r: 0x02);
                    Assert.Equal(0xff, bus.ReadByte(0x1233));
                    Assert.Equal(0xaa, bus.ReadByte(0x1234));
                    Assert.Equal(0xff, bus.ReadByte(0x1235));
                }

                // 12〜14 Tステート目：メモリの読み込みとビットリセットが完了しが完了し、MemoryWriteへ遷移
                for (var t = 12; t <= 14; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 12, 3, pc: 0x0002, r: 0x02);
                    Assert.Equal(0xff, bus.ReadByte(0x1233));
                    Assert.Equal(0xaa, bus.ReadByte(0x1234));
                    Assert.Equal(0xff, bus.ReadByte(0x1235));
                }

                // 15 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(0xff, bus.ReadByte(0x1233));
                Assert.Equal(0xaa & ~(0x01 << bit), bus.ReadByte(0x1234));
                Assert.Equal(0xff, bus.ReadByte(0x1235));
            }
        }
    }
}
