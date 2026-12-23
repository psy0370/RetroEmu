using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Load8_Tests
        {
            [Theory]
            [InlineData(0x40, Register8.B, Register8.B)] // LD B, B
            [InlineData(0x41, Register8.B, Register8.C)] // LD B, C
            [InlineData(0x42, Register8.B, Register8.D)] // LD B, D
            [InlineData(0x43, Register8.B, Register8.E)] // LD B, E
            [InlineData(0x44, Register8.B, Register8.H)] // LD B, H
            [InlineData(0x45, Register8.B, Register8.L)] // LD B, L
            [InlineData(0x47, Register8.B, Register8.A)] // LD B, A
            [InlineData(0x48, Register8.C, Register8.B)] // LD C, B
            [InlineData(0x49, Register8.C, Register8.C)] // LD C, C
            [InlineData(0x4a, Register8.C, Register8.D)] // LD C, D
            [InlineData(0x4b, Register8.C, Register8.E)] // LD C, E
            [InlineData(0x4c, Register8.C, Register8.H)] // LD C, H
            [InlineData(0x4d, Register8.C, Register8.L)] // LD C, L
            [InlineData(0x4f, Register8.C, Register8.A)] // LD C, A
            [InlineData(0x50, Register8.D, Register8.B)] // LD D, B
            [InlineData(0x51, Register8.D, Register8.C)] // LD D, C
            [InlineData(0x52, Register8.D, Register8.D)] // LD D, D
            [InlineData(0x53, Register8.D, Register8.E)] // LD D, E
            [InlineData(0x54, Register8.D, Register8.H)] // LD D, H
            [InlineData(0x55, Register8.D, Register8.L)] // LD D, L
            [InlineData(0x57, Register8.D, Register8.A)] // LD D, A
            [InlineData(0x58, Register8.E, Register8.B)] // LD E, B
            [InlineData(0x59, Register8.E, Register8.C)] // LD E, C
            [InlineData(0x5a, Register8.E, Register8.D)] // LD E, D
            [InlineData(0x5b, Register8.E, Register8.E)] // LD E, E
            [InlineData(0x5c, Register8.E, Register8.H)] // LD E, H
            [InlineData(0x5d, Register8.E, Register8.L)] // LD E, L
            [InlineData(0x5f, Register8.E, Register8.A)] // LD E, A
            [InlineData(0x60, Register8.H, Register8.B)] // LD H, B
            [InlineData(0x61, Register8.H, Register8.C)] // LD H, C
            [InlineData(0x62, Register8.H, Register8.D)] // LD H, D
            [InlineData(0x63, Register8.H, Register8.E)] // LD H, E
            [InlineData(0x64, Register8.H, Register8.H)] // LD H, H
            [InlineData(0x65, Register8.H, Register8.L)] // LD H, L
            [InlineData(0x67, Register8.H, Register8.A)] // LD H, A
            [InlineData(0x68, Register8.L, Register8.B)] // LD L, B
            [InlineData(0x69, Register8.L, Register8.C)] // LD L, C
            [InlineData(0x6a, Register8.L, Register8.D)] // LD L, D
            [InlineData(0x6b, Register8.L, Register8.E)] // LD L, E
            [InlineData(0x6c, Register8.L, Register8.H)] // LD L, H
            [InlineData(0x6d, Register8.L, Register8.L)] // LD L, L
            [InlineData(0x6f, Register8.L, Register8.A)] // LD L, A
            [InlineData(0x78, Register8.A, Register8.B)] // LD A, B
            [InlineData(0x79, Register8.A, Register8.C)] // LD A, C
            [InlineData(0x7a, Register8.A, Register8.D)] // LD A, D
            [InlineData(0x7b, Register8.A, Register8.E)] // LD A, E
            [InlineData(0x7c, Register8.A, Register8.H)] // LD A, H
            [InlineData(0x7d, Register8.A, Register8.L)] // LD A, L
            [InlineData(0x7f, Register8.A, Register8.A)] // LD A, A
            public void LoadRegReg_CompletesInFourTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8 dstReg,
                Register8 srcReg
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
                var srcVal = cpu.State.GetRegister(srcReg);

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

            [Theory]
            [InlineData(0x06, Register8.B)] // LD B, n
            [InlineData(0x0e, Register8.C)] // LD C, n
            [InlineData(0x16, Register8.D)] // LD D, n
            [InlineData(0x1e, Register8.E)] // LD E, n
            [InlineData(0x26, Register8.H)] // LD H, n
            [InlineData(0x2e, Register8.L)] // LD L, n
            [InlineData(0x3e, Register8.A)] // LD A, n
            public void LoadRegImm8_CompletesInSevenTStates_AndAdvancesPcAndR(byte opCode, Register8 dstReg)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode, 0xff);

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

            [Theory]
            [InlineData(0x46, Register8.B)] // LD B, (HL)
            [InlineData(0x4e, Register8.C)] // LD C, (HL)
            [InlineData(0x56, Register8.D)] // LD D, (HL)
            [InlineData(0x5e, Register8.E)] // LD E, (HL)
            [InlineData(0x66, Register8.H)] // LD H, (HL)
            [InlineData(0x6e, Register8.L)] // LD L, (HL)
            [InlineData(0x7e, Register8.A)] // LD A, (HL)
            public void LoadRegIndirectHl_CompletesInSevenTStates_AndAdvancesPcAndR(byte opCode, Register8 dstReg)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);
                bus.LoadAt(0x1234, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = 0x77;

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

            [Theory]
            [InlineData(0x70, Register8.B)] // LD (HL), B
            [InlineData(0x71, Register8.C)] // LD (HL), C
            [InlineData(0x72, Register8.D)] // LD (HL), D
            [InlineData(0x73, Register8.E)] // LD (HL), E
            [InlineData(0x74, Register8.H)] // LD (HL), H
            [InlineData(0x75, Register8.L)] // LD (HL), L
            [InlineData(0x77, Register8.A)] // LD (HL), A
            public void LoadIndirectHlReg_CompletesInSevenTStates_AndAdvancesPcAndR(byte opCode, Register8 srcReg)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode); // LD (HL), r
                bus.LoadAt(0x1233, 0xaa, 0xbb, 0xcc);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = 0x77;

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
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = 0x77;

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

            [Theory]
            [InlineData(0x0a, Register16.BC, 0x1234, 0x1235)] // LD A, (BC)
            [InlineData(0x0a, Register16.BC, 0x12ff, 0x1300)]
            [InlineData(0x1a, Register16.DE, 0x1234, 0x1235)] // LD A, (DE)
            [InlineData(0x1a, Register16.DE, 0x12ff, 0x1300)]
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
                cpu.Reset();
                cpu.State.BC = bcValue;
                cpu.State.DE = deValue;
                cpu.State.HL = 0x5566;
                cpu.State.A = 0x77;
                cpu.State.WZ = 0xa5a5;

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

            [Theory]
            [InlineData(0x02, Register16.BC, 0x1234, 0x7735)] // LD (BC), A
            [InlineData(0x02, Register16.BC, 0x12ff, 0x7700)]
            [InlineData(0x12, Register16.DE, 0x1234, 0x7735)] // LD (DE), A
            [InlineData(0x12, Register16.DE, 0x12ff, 0x7700)]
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
                cpu.Reset();
                cpu.State.BC = bcValue;
                cpu.State.DE = deValue;
                cpu.State.HL = 0x5566;
                cpu.State.A = 0x77;
                cpu.State.WZ = 0xa5a5;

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

            [Theory]
            [InlineData(0x1234)]
            [InlineData(0x12ff)]
            [InlineData(0xffff)]
            public void LoadRegDirect_CompletesInThirteenTStates_AndAdvancesPcAndR(ushort address)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x3a, (byte)address, (byte)(address >> 8)); // LD A, (nn)
                bus.LoadAt(address, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = 0x1122;
                cpu.State.DE = 0x3344;
                cpu.State.HL = 0x5566;
                cpu.State.A = 0x77;
                cpu.State.WZ = 0xa5a5;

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

            [Theory]
            [InlineData(0x1234, 0x7735)]
            [InlineData(0x12ff, 0x7700)]
            public void LoadDirectReg_CompletesInThirteenTStates_AndAdvancesPcAndR(ushort address, ushort expectedWz)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x32, (byte)address, (byte)(address >> 8)); // LD (nn), A
                bus.LoadAt(address, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.A = 0x77;
                cpu.State.WZ = 0xa5a5;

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

            [Theory]
            [InlineData(0x57, false, 0x00, 0x00, 0x00, 0x00, 0x40)] // LD A, I
            [InlineData(0x57, true, 0xff, 0x00, 0x00, 0x00, 0x45)]
            [InlineData(0x57, false, 0xff, 0x80, 0x00, 0x80, 0x81)]
            [InlineData(0x57, true, 0x00, 0x28, 0x00, 0x28, 0x2c)]
            [InlineData(0x57, false, 0xff, 0xd7, 0x00, 0xd7, 0x81)]
            [InlineData(0x57, true, 0x00, 0xff, 0x00, 0xff, 0xac)]
            [InlineData(0x5f, false, 0x00, 0x00, 0x00, 0x02, 0x00)] // LD A, R
            [InlineData(0x5f, true, 0xff, 0x00, 0x7e, 0x00, 0x45)]
            [InlineData(0x5f, false, 0x00, 0x00, 0x7f, 0x01, 0x00)]
            [InlineData(0x5f, true, 0xff, 0x00, 0x80, 0x82, 0x85)]
            [InlineData(0x5f, false, 0xff, 0x00, 0xfe, 0x80, 0x81)]
            [InlineData(0x5f, true, 0x00, 0x00, 0xa6, 0xa8, 0xac)]
            public void LdRegIR_CompletesInNineTStates_AndAdvancesPcAndR(
                byte opCode,
                bool iff2,
                byte flags,
                byte i,
                byte r,
                byte expectedA,
                byte expectedFlags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xed, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x55;
                cpu.State.L = 0x66;
                cpu.State.A = 0x77;
                cpu.State.F = flags;
                cpu.State.I = i;
                cpu.State.R = r;
                cpu.State.IFF2 = iff2;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: TestHelper.CalcR(r, 1));
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(
                        cpu,
                        MachineCycleKind.OpCodeFetch,
                        t - 4,
                        4,
                        pc: 0x0001,
                        r: TestHelper.CalcR(r, 2)
                    );
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                }

                // 8 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x0002, r: TestHelper.CalcR(r, 2));

                // 9 Tステート目：代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: TestHelper.CalcR(r, 2));
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
                Assert.Equal(expectedA, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
            }

            [Theory]
            [InlineData(0x47, 0x88, 0x99, 0x77, 0x9b)] // LD I, A
            [InlineData(0x4f, 0x88, 0x99, 0x88, 0x77)] // LD R, A
            public void LdIRReg_CompletesInNineTStates_AndAdvancesPcAndR(
                byte opCode,
                byte i,
                byte r,
                byte expectedI,
                byte expectedR
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xed, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x55;
                cpu.State.L = 0x66;
                cpu.State.A = 0x77;
                cpu.State.I = i;
                cpu.State.R = r;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: TestHelper.CalcR(r, 1));
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(
                        cpu,
                        MachineCycleKind.OpCodeFetch,
                        t - 4,
                        4,
                        pc: 0x0001,
                        r: TestHelper.CalcR(r, 2)
                    );
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                }

                // 8 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x0002, r: TestHelper.CalcR(r, 2));

                // 9 Tステート目：代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: expectedR);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
                Assert.Equal(expectedI, cpu.State.I);
            }

            [Theory]
            [InlineData(0x1234, 0x7f, 0x12b3)]
            [InlineData(0xffff, 0x01, 0x0000)]
            [InlineData(0x1234, 0x80, 0x11b4)]
            [InlineData(0x0000, 0xff, 0xffff)]
            public void LoadRegIndirectIndex_CompletesInNinteenTStates_AndAdvancesPcAndR(
                ushort address,
                byte displacement,
                ushort expectedAddress
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xdd, 0x46, displacement); // LD B, (IX+d)
                bus.LoadAt(expectedAddress, 0xff);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x55;
                cpu.State.L = 0x66;
                cpu.State.A = 0x77;
                cpu.State.IX = address;
                cpu.State.IY = 0x8899;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0xa5a5;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(address, cpu.State.IX);
                Assert.Equal(0x8899, cpu.State.IY);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(address, cpu.State.IX);
                    Assert.Equal(0x8899, cpu.State.IY);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(address, cpu.State.IX);
                    Assert.Equal(0x8899, cpu.State.IY);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 11～15 Tステート目：変位dを取得し、PCが進んでInternalへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 11, 5, pc: 0x0103, r: 0x02);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(address, cpu.State.IX);
                    Assert.Equal(0x8899, cpu.State.IY);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 16～18 Tステート目：アドレス計算が完了し、MemoryReadへ遷移
                for (var t = 16; t <= 18; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 16, 3, pc: 0x0103, r: 0x02);
                    Assert.Equal(0x11, cpu.State.B);
                    Assert.Equal(0x22, cpu.State.C);
                    Assert.Equal(0x33, cpu.State.D);
                    Assert.Equal(0x44, cpu.State.E);
                    Assert.Equal(0x55, cpu.State.H);
                    Assert.Equal(0x66, cpu.State.L);
                    Assert.Equal(0x77, cpu.State.A);
                    Assert.Equal(address, cpu.State.IX);
                    Assert.Equal(0x8899, cpu.State.IY);
                    Assert.Equal(expectedAddress, cpu.State.WZ);
                }

                // 19 Tステート目：レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0103, r: 0x02);
                Assert.Equal(0xff, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x55, cpu.State.H);
                Assert.Equal(0x66, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(address, cpu.State.IX);
                Assert.Equal(0x8899, cpu.State.IY);
                Assert.Equal(expectedAddress, cpu.State.WZ);
            }

            [Theory]
            [InlineData(Register16.IX, 0x1234, 0x00)]
            [InlineData(Register16.IX, 0x1234, 0x7f)] // +127
            [InlineData(Register16.IX, 0x1234, 0x80)] // -128
            [InlineData(Register16.IX, 0x1234, 0xff)] // -1
            [InlineData(Register16.IX, 0xffff, 0x01)] // 0xffff + 1 = 0x0000
            [InlineData(Register16.IX, 0x0000, 0xff)] // 0x0000 - 1 = 0xffff
            [InlineData(Register16.IY, 0x1234, 0x80)]
            [InlineData(Register16.IY, 0xffff, 0x01)]
            public void LoadRegIndirectIndex_MatchesLoadRegIndirectHl(Register16 index, ushort indexValue, byte d)
            {
                var address = (ushort)(indexValue + (sbyte)d);
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);

                foreach (var r in Enum.GetValues<Register8>())
                {
                    var opCode = (byte)(0x46 | ((byte)r << 3));

                    // 基準：LD r,(HL)
                    var hl = TestHelper.CreateCpu([opCode], address, [0xff], c => c.State.HL = address);
                    var hlTicks = TestHelper.RunInstruction(hl, endPc: 0x0101);

                    // 検証：LD r,(IX+d)。HL は別の値にして、使われていないことも確認する
                    var ix = TestHelper.CreateCpu([prefix, opCode, d], address, [0xff], c =>
                    {
                        c.State.SetRegister(index, indexValue);
                        c.State.HL = 0x5566;
                    });
                    var ixTicks = TestHelper.RunInstruction(ix, endPc: 0x0103);

                    // 読み込んだ結果が同じ
                    Assert.Equal(hl.State.GetRegister(r), ix.State.GetRegister(r));

                    // フラグは変わらない
                    Assert.Equal(hl.State.F, ix.State.F);

                    // T ステートは +12（プレフィクス 4 + 変位 3 + 内部 5）、R は +1（フェッチが 1 回増える）
                    Assert.Equal(hlTicks + 12, ixTicks);
                    Assert.Equal(TestHelper.CalcR(hl.State.R, 1), ix.State.R);

                    // IX 版だけ：WZ = IX+d、IX/IY は変わらない
                    Assert.Equal(address, ix.State.WZ);
                    Assert.Equal(indexValue, ix.State.GetRegister(index));
                }
            }

            [Theory]
            [InlineData(Register16.IX)] // LD (IX+d), n
            [InlineData(Register16.IY)] // LD (IY+d), n
            public void LoadIndirectIndexReg_CompletesInNinteenTStates_AndAdvancesPcAndR(Register16 index)
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var ix = (ushort?)(index == Register16.IX ? 0x1233 : null);
                var iy = (ushort?)(index == Register16.IY ? 0x1233 : null);

                var data = new byte[] { 0xaa, 0xbb, 0xcc };
                var cpu = TestHelper.CreateCpu([prefix, 0x70, 0x01], 0x1233, data, c =>
                {
                    c.State.SetRegister(index, 0x1233);
                });

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                TestHelper.AssertMemory(cpu, 0x1233, data);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                    TestHelper.AssertMemory(cpu, 0x1233, data);
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                    TestHelper.AssertMemory(cpu, 0x1233, data);
                }

                // 11～15 Tステート目：変位dを取得し、PCが進んでInternalへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 11, 5, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                    TestHelper.AssertMemory(cpu, 0x1233, data);
                }

                // 16～18 Tステート目：アドレス計算が完了し、MemoryWriteへ遷移
                for (var t = 16; t <= 18; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 16, 3, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0x1234);
                    TestHelper.AssertMemory(cpu, 0x1233, data);
                }

                // 19 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0103, r: 0x02);
                TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0x1234);
                Assert.Equal(0xaa, cpu.Memory.ReadByte(0x1233));
                Assert.Equal(0x11, cpu.Memory.ReadByte(0x1234));
                Assert.Equal(0xcc, cpu.Memory.ReadByte(0x1235));
            }

            public static TheoryData<Register16, ushort, byte, Register8> IndexedStoreCases()
            {
                var data = new TheoryData<Register16, ushort, byte, Register8>();
                (Register16, ushort, byte)[] rows =
                [
                    (Register16.IX, 0x1234, 0x00),
                    (Register16.IX, 0x1234, 0x7f),   // +127
                    (Register16.IX, 0x1234, 0x80),   // -128
                    (Register16.IX, 0x1234, 0xff),   // -1
                    (Register16.IX, 0xffff, 0x01),   // 0xffff + 1 = 0x0000
                    (Register16.IX, 0x0000, 0xff),   // 0x0000 - 1 = 0xffff
                    (Register16.IY, 0x1234, 0x80),
                    (Register16.IY, 0xffff, 0x01),
                ];

                foreach (var (index, value, d) in rows)
                {
                    foreach (var r in Enum.GetValues<Register8>())
                    {
                        data.Add(index, value, d, r);
                    }
                }

                return data;
            }

            [Theory]
            [MemberData(nameof(IndexedStoreCases))]
            public void LoadIndirectIndexReg_StoresRegisterAtIndexedAddress(
                Register16 index,
                ushort indexValue,
                byte d,
                Register8 r
            )
            {
                var address = (ushort)(indexValue + (sbyte)d);
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var opCode = (byte)(0x70 | (byte)r);

                var cpu = TestHelper.CreateCpu([prefix, opCode, d], address, [0xff], c =>
                {
                    c.State.SetRegister(index, indexValue);
                });
                var expected = cpu.State.GetRegister(r);

                var ticks = TestHelper.RunInstruction(cpu, endPc: 0x0103);

                Assert.Equal(19, ticks);
                Assert.Equal(address, cpu.State.WZ);
                Assert.Equal(expected, cpu.Memory.ReadByte(address));
            }

            [Theory]
            [InlineData(Register16.IX)] // LD (IX+d), n
            [InlineData(Register16.IY)] // LD (IY+d), n
            public void LoadIndirectIndexImm8_CompletesInNinteenTStates_AndAdvancesPcAndR(Register16 index)
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var ix = (ushort?)(index == Register16.IX ? 0x1233 : null);
                var iy = (ushort?)(index == Register16.IY ? 0x1233 : null);

                var data = new byte[] { 0xaa, 0xbb, 0xcc };
                var cpu = TestHelper.CreateCpu([prefix, 0x36, 0x05, 0xc3], 0x1237, data, c =>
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

                // 11～15 Tステート目：変位dを取得し、PCが進んで次のMemoryReadへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 5, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0xa505);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 16～18 Tステート目：アドレス計算が完了し、PCが進んでMemoryWriteへ遷移
                for (var t = 16; t <= 18; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 16, 3, pc: 0x0104, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0x1238);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 19 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0104, r: 0x02);
                TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0x1238);
                Assert.Equal(0xaa, cpu.Memory.ReadByte(0x1237));
                Assert.Equal(0xc3, cpu.Memory.ReadByte(0x1238));
                Assert.Equal(0xcc, cpu.Memory.ReadByte(0x1239));
            }

            [Theory]
            [InlineData(Register16.IX, 0x1234, 0x00)]
            [InlineData(Register16.IX, 0x1234, 0x7f)] // +127
            [InlineData(Register16.IX, 0x1234, 0x80)] // -128
            [InlineData(Register16.IX, 0x1234, 0xff)] // -1
            [InlineData(Register16.IX, 0xffff, 0x01)] // 0xffff + 1 = 0x0000
            [InlineData(Register16.IX, 0x0000, 0xff)] // 0x0000 - 1 = 0xffff
            [InlineData(Register16.IY, 0x1234, 0x80)]
            [InlineData(Register16.IY, 0xffff, 0x01)]
            public void LoadIndirectIndexImm8_StoresImmediateAtIndexedAddress(
                Register16 index,
                ushort indexValue,
                byte d
            )
            {
                var address = (ushort)(indexValue + (sbyte)d);
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);

                var cpu = TestHelper.CreateCpu([prefix, 0x36, d, 0x3c], address, [0xff], c =>
                {
                    c.State.SetRegister(index, indexValue);
                });

                var ticks = TestHelper.RunInstruction(cpu, endPc: 0x0104);

                Assert.Equal(19, ticks);
                Assert.Equal(address, cpu.State.WZ);
                Assert.Equal(0x3c, cpu.Memory.ReadByte(address));
            }
        }
    }
}
