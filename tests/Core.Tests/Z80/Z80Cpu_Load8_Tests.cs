using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Load8_Tests
        {
            public static TheoryData<byte, Register8, Register8> LoadRegRegCases =>
                new()
                {
                    { 0x40, Register8.B, Register8.B }, // LD B, B
                    { 0x41, Register8.B, Register8.C }, // LD B, C
                    { 0x42, Register8.B, Register8.D }, // LD B, D
                    { 0x43, Register8.B, Register8.E }, // LD B, E
                    { 0x44, Register8.B, Register8.H }, // LD B, H
                    { 0x45, Register8.B, Register8.L }, // LD B, L
                    { 0x47, Register8.B, Register8.A }, // LD B, A
                    { 0x48, Register8.C, Register8.B }, // LD C, B
                    { 0x49, Register8.C, Register8.C }, // LD C, C
                    { 0x4a, Register8.C, Register8.D }, // LD C, D
                    { 0x4b, Register8.C, Register8.E }, // LD C, E
                    { 0x4c, Register8.C, Register8.H }, // LD C, H
                    { 0x4d, Register8.C, Register8.L }, // LD C, L
                    { 0x4f, Register8.C, Register8.A }, // LD C, A
                    { 0x50, Register8.D, Register8.B }, // LD D, B
                    { 0x51, Register8.D, Register8.C }, // LD D, C
                    { 0x52, Register8.D, Register8.D }, // LD D, D
                    { 0x53, Register8.D, Register8.E }, // LD D, E
                    { 0x54, Register8.D, Register8.H }, // LD D, H
                    { 0x55, Register8.D, Register8.L }, // LD D, L
                    { 0x57, Register8.D, Register8.A }, // LD D, A
                    { 0x58, Register8.E, Register8.B }, // LD E, B
                    { 0x59, Register8.E, Register8.C }, // LD E, C
                    { 0x5a, Register8.E, Register8.D }, // LD E, D
                    { 0x5b, Register8.E, Register8.E }, // LD E, E
                    { 0x5c, Register8.E, Register8.H }, // LD E, H
                    { 0x5d, Register8.E, Register8.L }, // LD E, L
                    { 0x5f, Register8.E, Register8.A }, // LD E, A
                    { 0x60, Register8.H, Register8.B }, // LD H, B
                    { 0x61, Register8.H, Register8.C }, // LD H, C
                    { 0x62, Register8.H, Register8.D }, // LD H, D
                    { 0x63, Register8.H, Register8.E }, // LD H, E
                    { 0x64, Register8.H, Register8.H }, // LD H, H
                    { 0x65, Register8.H, Register8.L }, // LD H, L
                    { 0x67, Register8.H, Register8.A }, // LD H, A
                    { 0x68, Register8.L, Register8.B }, // LD L, B
                    { 0x69, Register8.L, Register8.C }, // LD L, C
                    { 0x6a, Register8.L, Register8.D }, // LD L, D
                    { 0x6b, Register8.L, Register8.E }, // LD L, E
                    { 0x6c, Register8.L, Register8.H }, // LD L, H
                    { 0x6d, Register8.L, Register8.L }, // LD L, L
                    { 0x6f, Register8.L, Register8.A }, // LD L, A
                    { 0x78, Register8.A, Register8.B }, // LD A, B
                    { 0x79, Register8.A, Register8.C }, // LD A, C
                    { 0x7a, Register8.A, Register8.D }, // LD A, D
                    { 0x7b, Register8.A, Register8.E }, // LD A, E
                    { 0x7c, Register8.A, Register8.H }, // LD A, H
                    { 0x7d, Register8.A, Register8.L }, // LD A, L
                    { 0x7f, Register8.A, Register8.A }, // LD A, A
                };

            [Theory]
            [MemberData(nameof(LoadRegRegCases))]
            public void LoadRegReg_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 dstReg,
                Register8 srcReg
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
                var srcVal = cpu.State.GetRegister(srcReg);
                cpu.Reset();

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

                // 4 Tステート目：レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(dstReg == Register8.B ? srcVal : 0x11, cpu.State.B);
                Assert.Equal(dstReg == Register8.C ? srcVal : 0x22, cpu.State.C);
                Assert.Equal(dstReg == Register8.D ? srcVal : 0x33, cpu.State.D);
                Assert.Equal(dstReg == Register8.E ? srcVal : 0x44, cpu.State.E);
                Assert.Equal(dstReg == Register8.H ? srcVal : 0x55, cpu.State.H);
                Assert.Equal(dstReg == Register8.L ? srcVal : 0x66, cpu.State.L);
                Assert.Equal(dstReg == Register8.A ? srcVal : 0x77, cpu.State.A);
            }

            public static TheoryData<byte, Register8> LoadRegImm8Cases =>
                new()
                {
                    { 0x06, Register8.B }, // LD B, n
                    { 0x0e, Register8.C }, // LD C, n
                    { 0x16, Register8.D }, // LD D, n
                    { 0x1e, Register8.E }, // LD E, n
                    { 0x26, Register8.H }, // LD H, n
                    { 0x2e, Register8.L }, // LD L, n
                    { 0x3e, Register8.A }, // LD A, n
                };

            [Theory]
            [MemberData(nameof(LoadRegImm8Cases))]
            public void LoadRegImm8_CompletesInSevenTStates_AndAdvancesPcAndR(byte opCode, Register8 dstReg)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode, 0xff);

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

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                }

                // 7 Tステート目：レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x01);
                Assert.Equal(dstReg == Register8.B ? 0xff : 0x11, cpu.State.B);
                Assert.Equal(dstReg == Register8.C ? 0xff : 0x22, cpu.State.C);
                Assert.Equal(dstReg == Register8.D ? 0xff : 0x33, cpu.State.D);
                Assert.Equal(dstReg == Register8.E ? 0xff : 0x44, cpu.State.E);
                Assert.Equal(dstReg == Register8.H ? 0xff : 0x55, cpu.State.H);
                Assert.Equal(dstReg == Register8.L ? 0xff : 0x66, cpu.State.L);
                Assert.Equal(dstReg == Register8.A ? 0xff : 0x77, cpu.State.A);
            }

            public static TheoryData<byte, Register8> LoadRegIndirectHlCases =>
                new()
                {
                    { 0x46, Register8.B }, // LD B, (HL)
                    { 0x4e, Register8.C }, // LD C, (HL)
                    { 0x56, Register8.D }, // LD D, (HL)
                    { 0x5e, Register8.E }, // LD E, (HL)
                    { 0x66, Register8.H }, // LD H, (HL)
                    { 0x6e, Register8.L }, // LD L, (HL)
                    { 0x7e, Register8.A }, // LD A, (HL)
                };

            [Theory]
            [MemberData(nameof(LoadRegIndirectHlCases))]
            public void LoadRegIndirectHl_CompletesInSevenTStates_AndAdvancesPcAndR(byte opCode, Register8 dstReg)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);
                bus.LoadAt(0x1234, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = 0x77;
                cpu.Reset();

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x12, cpu.State.H);
                Assert.Equal(0x34, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);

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
                    Assert.Equal(0x77, cpu.State.A);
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
                    Assert.Equal(0x77, cpu.State.A);
                }

                // 7 Tステート目：レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(dstReg == Register8.B ? 0xff : 0x11, cpu.State.B);
                Assert.Equal(dstReg == Register8.C ? 0xff : 0x22, cpu.State.C);
                Assert.Equal(dstReg == Register8.D ? 0xff : 0x33, cpu.State.D);
                Assert.Equal(dstReg == Register8.E ? 0xff : 0x44, cpu.State.E);
                Assert.Equal(dstReg == Register8.H ? 0xff : 0x12, cpu.State.H);
                Assert.Equal(dstReg == Register8.L ? 0xff : 0x34, cpu.State.L);
                Assert.Equal(dstReg == Register8.A ? 0xff : 0x77, cpu.State.A);
            }

            public static TheoryData<byte, Register8> LoadIndirectHlRegCases =>
                new()
                {
                    { 0x70, Register8.B }, // LD (HL), B
                    { 0x71, Register8.C }, // LD (HL), C
                    { 0x72, Register8.D }, // LD (HL), D
                    { 0x73, Register8.E }, // LD (HL), E
                    { 0x74, Register8.H }, // LD (HL), H
                    { 0x75, Register8.L }, // LD (HL), L
                    { 0x77, Register8.A }, // LD (HL), A
                };

            [Theory]
            [MemberData(nameof(LoadIndirectHlRegCases))]
            public void LoadIndirectHlReg_CompletesInSevenTStates_AndAdvancesPcAndR(byte opCode, Register8 srcReg)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode); // LD (HL), r
                bus.LoadAt(0x1233, 0xaa, 0xbb, 0xcc);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = 0x77;
                cpu.Reset();

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0xbb, bus.ReadByte(0x1234));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0xbb, bus.ReadByte(0x1234));
                }

                // 4～6 Tステート目：PCが進んでMemoryWriteへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(0xbb, bus.ReadByte(0x1234));
                }

                // 7 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x12, cpu.State.H);
                Assert.Equal(0x34, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(0xaa, bus.ReadByte(0x1233));
                Assert.Equal(cpu.State.GetRegister(srcReg), bus.ReadByte(0x1234));
                Assert.Equal(0xcc, bus.ReadByte(0x1235));
            }

            [Fact]
            public void LoadIndirectHlImm8_CompletesInTenTStates_AndAdvancesPcAndR()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x36, 0xff); // LD (HL), n
                bus.LoadAt(0x1233, 0xaa, 0xbb, 0xcc);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = 0x77;
                cpu.Reset();

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0xbb, bus.ReadByte(0x1234));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0xbb, bus.ReadByte(0x1234));
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(0xbb, bus.ReadByte(0x1234));
                }

                // 7～9 Tステート目：PCが進んでMemoryWriteへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 7, 3, pc: 0x0002, r: 0x01);
                    Assert.Equal(0xbb, bus.ReadByte(0x1234));
                }

                // 10 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x01);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x12, cpu.State.H);
                Assert.Equal(0x34, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(0xaa, bus.ReadByte(0x1233));
                Assert.Equal(0xff, bus.ReadByte(0x1234));
                Assert.Equal(0xcc, bus.ReadByte(0x1235));
            }

            public static TheoryData<byte, Register16, ushort, ushort> LoadRegIndirectBcOrDeCases =>
                new()
                {
                    { 0x0a, Register16.BC, 0x1234, 0x1235 }, // LD A, (BC)
                    { 0x0a, Register16.BC, 0x12ff, 0x1300 },
                    { 0x1a, Register16.DE, 0x1234, 0x1235 }, // LD A, (DE)
                    { 0x1a, Register16.DE, 0x12ff, 0x1300 },
                };

            [Theory]
            [MemberData(nameof(LoadRegIndirectBcOrDeCases))]
            public void LoadRegIndirectBcOrDe_CompletesInSevenTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 srcReg,
                ushort address,
                ushort expectedWz
            )
            {
                var bcValue = (ushort)(srcReg == Register16.BC ? address : 0x1122);
                var deValue = (ushort)(srcReg == Register16.DE ? address : 0x3344);

                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);
                bus.LoadAt(address, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.BC = bcValue;
                cpu.State.DE = deValue;
                cpu.State.HL = 0x5566;
                cpu.State.A = 0x77;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(bcValue, cpu.State.BC);
                Assert.Equal(deValue, cpu.State.DE);
                Assert.Equal(0x5566, cpu.State.HL);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(bcValue, cpu.State.BC);
                    Assert.Equal(deValue, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(bcValue, cpu.State.BC);
                    Assert.Equal(deValue, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 7 Tステート目：レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(bcValue, cpu.State.BC);
                Assert.Equal(deValue, cpu.State.DE);
                Assert.Equal(0x5566, cpu.State.HL);
                Assert.Equal(0xff, cpu.State.A);
                Assert.Equal(expectedWz, cpu.State.WZ);
            }

            public static TheoryData<byte, Register16, ushort, ushort> LoadIndirectBcOrDeRegCases =>
                new()
                {
                    { 0x02, Register16.BC, 0x1234, 0x7735 }, // LD (BC), A
                    { 0x02, Register16.BC, 0x12ff, 0x7700 },
                    { 0x12, Register16.DE, 0x1234, 0x7735 }, // LD (DE), A
                    { 0x12, Register16.DE, 0x12ff, 0x7700 },
                };

            [Theory]
            [MemberData(nameof(LoadIndirectBcOrDeRegCases))]
            public void LoadIndirectBcOrDeReg_CompletesInSevenTStates_AndAdvancesPcAndR(
                byte opCode,
                Register16 srcReg,
                ushort address,
                ushort expectedWz
            )
            {
                var bcValue = (ushort)(srcReg == Register16.BC ? address : 0x1122);
                var deValue = (ushort)(srcReg == Register16.DE ? address : 0x3344);

                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);
                bus.LoadAt(address, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.BC = bcValue;
                cpu.State.DE = deValue;
                cpu.State.HL = 0x5566;
                cpu.State.A = 0x77;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(bcValue, cpu.State.BC);
                Assert.Equal(deValue, cpu.State.DE);
                Assert.Equal(0x5566, cpu.State.HL);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(0xa5a5, cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte(address));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(bcValue, cpu.State.BC);
                    Assert.Equal(deValue, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(bcValue, cpu.State.BC);
                    Assert.Equal(deValue, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                }

                // 7 Tステート目：メモリの書き込みが完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(bcValue, cpu.State.BC);
                Assert.Equal(deValue, cpu.State.DE);
                Assert.Equal(0x5566, cpu.State.HL);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(expectedWz, cpu.State.WZ);
                Assert.Equal(0x77, bus.ReadByte(address));
            }

            public static TheoryData<ushort> LoadRegDirectCases =>
                new()
                {
                    { 0x1234 },
                    { 0x12FF },
                    { 0xffff },
                };

            [Theory]
            [MemberData(nameof(LoadRegDirectCases))]
            public void LoadRegDirect_CompletesInThirteenTStates_AndAdvancesPcAndR(ushort address)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x3a, (byte)address, (byte)(address >> 8)); // LD A, (nn)
                bus.LoadAt(address, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.BC = 0x1122;
                cpu.State.DE = 0x3344;
                cpu.State.HL = 0x5566;
                cpu.State.A = 0x77;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0x1122, cpu.State.BC);
                Assert.Equal(0x3344, cpu.State.DE);
                Assert.Equal(0x5566, cpu.State.HL);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 7～9 Tステート目：下位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 3, pc: 0x0002, r: 0x01);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal((byte)address, cpu.State.Z);
                }

                // 10～12 Tステート目：上位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 10; t <= 12; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 10, 3, pc: 0x0003, r: 0x01);
                    Assert.Equal(0x1122, cpu.State.BC);
                    Assert.Equal(0x3344, cpu.State.DE);
                    Assert.Equal(0x5566, cpu.State.HL);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(address, cpu.State.WZ);
                }

                // 13 Tステート目：レジスタの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0003, r: 0x01);
                Assert.Equal(0x1122, cpu.State.BC);
                Assert.Equal(0x3344, cpu.State.DE);
                Assert.Equal(0x5566, cpu.State.HL);
                Assert.Equal(0xff, cpu.State.A);
                Assert.Equal((ushort)(address + 1), cpu.State.WZ);
            }

            public static TheoryData<ushort, ushort> LoadDirectRegCases =>
                new() { { 0x1234, 0x7735 }, { 0x12FF, 0x7700 } };

            [Theory]
            [MemberData(nameof(LoadDirectRegCases))]
            public void LoadDirectReg_CompletesInThirteenTStates_AndAdvancesPcAndR(ushort address, ushort expectedWz)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x32, (byte)address, (byte)(address >> 8)); // LD (nn), A
                bus.LoadAt(address, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.A = 0x77;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0xa5a5, cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte(address));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                }

                // 7～9 Tステート目：下位アドレスの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 3, pc: 0x0002, r: 0x01);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal((byte)address, cpu.State.Z);
                    Assert.Equal(0xff, bus.ReadByte(address));
                }

                // 10～12 Tステート目：上位アドレスの取得が完了し、PCが進んでMemoryWriteへ遷移
                for (var t = 10; t <= 12; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 10, 3, pc: 0x0003, r: 0x01);
                    Assert.Equal(address, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                }

                // 13 Tステート目：レジスタの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0003, r: 0x01);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(expectedWz, cpu.State.WZ);
                Assert.Equal(0x77, bus.ReadByte(address));
            }
        }
    }
}
