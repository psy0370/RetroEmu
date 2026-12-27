using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_InputOutput_Tests
        {
            [Theory]
            [InlineData(0x12, 0x34, 0x1234, 0x1235)]
            [InlineData(0x12, 0xff, 0x12ff, 0x1300)]
            [InlineData(0xff, 0xff, 0xffff, 0x0000)]
            public void InADirect_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte value,
                byte port,
                ushort expectedPort,
                ushort expectedWz
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xdb, port); // IN A, (n)
                bus.WriteIo(expectedPort, 0x5a);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.A = value;
                cpu.State.WZ = 0x5a5a;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(value, cpu.State.A);
                Assert.Equal(0x5a5a, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                }

                // 4〜6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                }

                // 7〜10 Tステート目：ポート番号の取得が完了し、PCが進んでIOReadへ遷移
                for (var t = 7; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IORead, t - 7, 4, pc: 0x0002, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(value, cpu.State.W);
                    Assert.Equal(port, cpu.State.Z);
                }

                // 11 Tステート目：ポート入力が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x01);
                Assert.Equal(0x5a, cpu.State.A);
                Assert.Equal(expectedWz, cpu.State.WZ);
            }

            [Theory]
            [InlineData(0x12, 0x34, 0x1234, 0x1235)]
            [InlineData(0x12, 0xff, 0x12ff, 0x1200)]
            [InlineData(0xff, 0xff, 0xffff, 0xff00)]
            public void OutDirectA_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte value,
                byte port,
                ushort expectedPort,
                ushort expectedWz
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xd3, port); // OUT (n), A
                bus.WriteIo(expectedPort, 0x5a);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.A = value;
                cpu.State.WZ = 0x5a5a;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(value, cpu.State.A);
                Assert.Equal(0x5a5a, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                }

                // 4〜6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                }

                // 7〜10 Tステート目：ポート番号の取得が完了し、PCが進んでIOWriteへ遷移
                for (var t = 7; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IOWrite, t - 7, 4, pc: 0x0002, r: 0x01);
                    Assert.Equal(value, cpu.State.A);
                    Assert.Equal(value, cpu.State.W);
                    Assert.Equal(port, cpu.State.Z);
                    Assert.Equal(0x5a, bus.ReadIo(expectedPort));
                }

                // 11 Tステート目：ポート出力が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x01);
                Assert.Equal(value, cpu.State.A);
                Assert.Equal(expectedWz, cpu.State.WZ);
                Assert.Equal(value, bus.ReadIo(expectedPort));
            }

            [Theory]
            [InlineData(0x40, Register8.B, 0x00, 0x1234, 0x00, 0x44, 0x1235)] // IN B, (C)
            [InlineData(0x40, Register8.B, 0xff, 0x1234, 0x00, 0x45, 0x1235)]
            [InlineData(0x40, Register8.B, 0x00, 0x1234, 0x81, 0x84, 0x1235)]
            [InlineData(0x40, Register8.B, 0xff, 0x1234, 0x81, 0x85, 0x1235)]
            [InlineData(0x40, Register8.B, 0x00, 0x12ff, 0x5a, 0x0c, 0x1300)]
            [InlineData(0x40, Register8.B, 0xff, 0x12ff, 0x5a, 0x0d, 0x1300)]
            [InlineData(0x40, Register8.B, 0x00, 0xffff, 0xff, 0xac, 0x0000)]
            [InlineData(0x40, Register8.B, 0xff, 0xffff, 0xff, 0xad, 0x0000)]
            [InlineData(0x48, Register8.C, 0x00, 0x1234, 0x00, 0x44, 0x1235)] // IN C, (C)
            [InlineData(0x48, Register8.C, 0xff, 0x1234, 0x00, 0x45, 0x1235)]
            [InlineData(0x48, Register8.C, 0x00, 0x1234, 0x81, 0x84, 0x1235)]
            [InlineData(0x48, Register8.C, 0xff, 0x1234, 0x81, 0x85, 0x1235)]
            [InlineData(0x48, Register8.C, 0x00, 0x12ff, 0x5a, 0x0c, 0x1300)]
            [InlineData(0x48, Register8.C, 0xff, 0x12ff, 0x5a, 0x0d, 0x1300)]
            [InlineData(0x48, Register8.C, 0x00, 0xffff, 0xff, 0xac, 0x0000)]
            [InlineData(0x48, Register8.C, 0xff, 0xffff, 0xff, 0xad, 0x0000)]
            [InlineData(0x50, Register8.D, 0x00, 0x1234, 0x00, 0x44, 0x1235)] // IN D, (C)
            [InlineData(0x50, Register8.D, 0xff, 0x1234, 0x00, 0x45, 0x1235)]
            [InlineData(0x50, Register8.D, 0x00, 0x1234, 0x81, 0x84, 0x1235)]
            [InlineData(0x50, Register8.D, 0xff, 0x1234, 0x81, 0x85, 0x1235)]
            [InlineData(0x50, Register8.D, 0x00, 0x12ff, 0x5a, 0x0c, 0x1300)]
            [InlineData(0x50, Register8.D, 0xff, 0x12ff, 0x5a, 0x0d, 0x1300)]
            [InlineData(0x50, Register8.D, 0x00, 0xffff, 0xff, 0xac, 0x0000)]
            [InlineData(0x50, Register8.D, 0xff, 0xffff, 0xff, 0xad, 0x0000)]
            [InlineData(0x58, Register8.E, 0x00, 0x1234, 0x00, 0x44, 0x1235)] // IN E, (C)
            [InlineData(0x58, Register8.E, 0xff, 0x1234, 0x00, 0x45, 0x1235)]
            [InlineData(0x58, Register8.E, 0x00, 0x1234, 0x81, 0x84, 0x1235)]
            [InlineData(0x58, Register8.E, 0xff, 0x1234, 0x81, 0x85, 0x1235)]
            [InlineData(0x58, Register8.E, 0x00, 0x12ff, 0x5a, 0x0c, 0x1300)]
            [InlineData(0x58, Register8.E, 0xff, 0x12ff, 0x5a, 0x0d, 0x1300)]
            [InlineData(0x58, Register8.E, 0x00, 0xffff, 0xff, 0xac, 0x0000)]
            [InlineData(0x58, Register8.E, 0xff, 0xffff, 0xff, 0xad, 0x0000)]
            [InlineData(0x60, Register8.H, 0x00, 0x1234, 0x00, 0x44, 0x1235)] // IN H, (C)
            [InlineData(0x60, Register8.H, 0xff, 0x1234, 0x00, 0x45, 0x1235)]
            [InlineData(0x60, Register8.H, 0x00, 0x1234, 0x81, 0x84, 0x1235)]
            [InlineData(0x60, Register8.H, 0xff, 0x1234, 0x81, 0x85, 0x1235)]
            [InlineData(0x60, Register8.H, 0x00, 0x12ff, 0x5a, 0x0c, 0x1300)]
            [InlineData(0x60, Register8.H, 0xff, 0x12ff, 0x5a, 0x0d, 0x1300)]
            [InlineData(0x60, Register8.H, 0x00, 0xffff, 0xff, 0xac, 0x0000)]
            [InlineData(0x60, Register8.H, 0xff, 0xffff, 0xff, 0xad, 0x0000)]
            [InlineData(0x68, Register8.L, 0x00, 0x1234, 0x00, 0x44, 0x1235)] // IN L, (C)
            [InlineData(0x68, Register8.L, 0xff, 0x1234, 0x00, 0x45, 0x1235)]
            [InlineData(0x68, Register8.L, 0x00, 0x1234, 0x81, 0x84, 0x1235)]
            [InlineData(0x68, Register8.L, 0xff, 0x1234, 0x81, 0x85, 0x1235)]
            [InlineData(0x68, Register8.L, 0x00, 0x12ff, 0x5a, 0x0c, 0x1300)]
            [InlineData(0x68, Register8.L, 0xff, 0x12ff, 0x5a, 0x0d, 0x1300)]
            [InlineData(0x68, Register8.L, 0x00, 0xffff, 0xff, 0xac, 0x0000)]
            [InlineData(0x68, Register8.L, 0xff, 0xffff, 0xff, 0xad, 0x0000)]
            [InlineData(0x70, null, 0x00, 0x1234, 0x00, 0x44, 0x1235)] // IN F, (C)* / IN (C)*
            [InlineData(0x70, null, 0xff, 0x1234, 0x00, 0x45, 0x1235)]
            [InlineData(0x70, null, 0x00, 0x1234, 0x81, 0x84, 0x1235)]
            [InlineData(0x70, null, 0xff, 0x1234, 0x81, 0x85, 0x1235)]
            [InlineData(0x70, null, 0x00, 0x12ff, 0x5a, 0x0c, 0x1300)]
            [InlineData(0x70, null, 0xff, 0x12ff, 0x5a, 0x0d, 0x1300)]
            [InlineData(0x70, null, 0x00, 0xffff, 0xff, 0xac, 0x0000)]
            [InlineData(0x70, null, 0xff, 0xffff, 0xff, 0xad, 0x0000)]
            [InlineData(0x78, Register8.A, 0x00, 0x1234, 0x00, 0x44, 0x1235)] // IN A, (C)
            [InlineData(0x78, Register8.A, 0xff, 0x1234, 0x00, 0x45, 0x1235)]
            [InlineData(0x78, Register8.A, 0x00, 0x1234, 0x81, 0x84, 0x1235)]
            [InlineData(0x78, Register8.A, 0xff, 0x1234, 0x81, 0x85, 0x1235)]
            [InlineData(0x78, Register8.A, 0x00, 0x12ff, 0x5a, 0x0c, 0x1300)]
            [InlineData(0x78, Register8.A, 0xff, 0x12ff, 0x5a, 0x0d, 0x1300)]
            [InlineData(0x78, Register8.A, 0x00, 0xffff, 0xff, 0xac, 0x0000)]
            [InlineData(0x78, Register8.A, 0xff, 0xffff, 0xff, 0xad, 0x0000)]
            public void InRegBc_CompletesInTwelveTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8? register,
                byte flags,
                ushort port,
                byte value,
                byte expectedFlags,
                ushort expectedWz
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xed, opCode);
                bus.WriteIo(port, value);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = port;
                cpu.State.D = 0x11;
                cpu.State.E = 0x22;
                cpu.State.H = 0x33;
                cpu.State.L = 0x44;
                cpu.State.A = 0x55;
                cpu.State.F = flags;
                cpu.State.WZ = 0x5a5a;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(port, cpu.State.BC);
                Assert.Equal(0x11, cpu.State.D);
                Assert.Equal(0x22, cpu.State.E);
                Assert.Equal(0x33, cpu.State.H);
                Assert.Equal(0x44, cpu.State.L);
                Assert.Equal(0x55, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(port, cpu.State.BC);
                    Assert.Equal(0x11, cpu.State.D);
                    Assert.Equal(0x22, cpu.State.E);
                    Assert.Equal(0x33, cpu.State.H);
                    Assert.Equal(0x44, cpu.State.L);
                    Assert.Equal(0x55, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                }

                // 8〜11 Tステート目：PCが進んでIOReadへ遷移
                for (var t = 8; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IORead, t - 8, 4, pc: 0x0002, r: 0x02);
                    Assert.Equal(port, cpu.State.BC);
                    Assert.Equal(0x11, cpu.State.D);
                    Assert.Equal(0x22, cpu.State.E);
                    Assert.Equal(0x33, cpu.State.H);
                    Assert.Equal(0x44, cpu.State.L);
                    Assert.Equal(0x55, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                }

                // 12 Tステート目：ポート入力が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(register == Register8.B ? value : port >> 8, cpu.State.B);
                Assert.Equal(register == Register8.C ? value : (byte)port, cpu.State.C);
                Assert.Equal(register == Register8.D ? value : 0x11, cpu.State.D);
                Assert.Equal(register == Register8.E ? value : 0x22, cpu.State.E);
                Assert.Equal(register == Register8.H ? value : 0x33, cpu.State.H);
                Assert.Equal(register == Register8.L ? value : 0x44, cpu.State.L);
                Assert.Equal(register == Register8.A ? value : 0x55, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal(expectedWz, cpu.State.WZ);
            }

            [Theory]
            [InlineData(0x41, Register8.B, 0x1234, 0x1235)] // OUT (C), B
            [InlineData(0x41, Register8.B, 0x12ff, 0x1300)]
            [InlineData(0x41, Register8.B, 0xffff, 0x0000)]
            [InlineData(0x49, Register8.C, 0x1234, 0x1235)] // OUT (C), C
            [InlineData(0x49, Register8.C, 0x12ff, 0x1300)]
            [InlineData(0x49, Register8.C, 0xffff, 0x0000)]
            [InlineData(0x51, Register8.D, 0x1234, 0x1235)] // OUT (C), D
            [InlineData(0x51, Register8.D, 0x12ff, 0x1300)]
            [InlineData(0x51, Register8.D, 0xffff, 0x0000)]
            [InlineData(0x59, Register8.E, 0x1234, 0x1235)] // OUT (C), E
            [InlineData(0x59, Register8.E, 0x12ff, 0x1300)]
            [InlineData(0x59, Register8.E, 0xffff, 0x0000)]
            [InlineData(0x61, Register8.H, 0x1234, 0x1235)] // OUT (C), H
            [InlineData(0x61, Register8.H, 0x12ff, 0x1300)]
            [InlineData(0x61, Register8.H, 0xffff, 0x0000)]
            [InlineData(0x69, Register8.L, 0x1234, 0x1235)] // OUT (C), L
            [InlineData(0x69, Register8.L, 0x12ff, 0x1300)]
            [InlineData(0x69, Register8.L, 0xffff, 0x0000)]
            [InlineData(0x71, null, 0x1234, 0x1235)] // OUT (C), 0*
            [InlineData(0x71, null, 0x12ff, 0x1300)]
            [InlineData(0x71, null, 0xffff, 0x0000)]
            [InlineData(0x79, Register8.A, 0x1234, 0x1235)] // OUT (C), A
            [InlineData(0x79, Register8.A, 0x12ff, 0x1300)]
            [InlineData(0x79, Register8.A, 0xffff, 0x0000)]
            public void OutBcReg_CompletesInTwelveTStates_AndAdvancesPcAndR(
                byte opCode,
                Register8? register,
                ushort port,
                ushort expectedWz
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xed, opCode);
                bus.WriteIo(port, 0x5a);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = port;
                cpu.State.WZ = 0x5a5a;

                byte expectedValue;
                if (register is { } r)
                {
                    if (r != Register8.B && r != Register8.C)
                    {
                        cpu.State.SetRegister(r, 0xff);
                    }
                    expectedValue = cpu.State.GetRegister(r);
                }
                else
                {
                    expectedValue = Z80Cpu.ED71OutValue;
                }

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(port, cpu.State.BC);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0x5a, bus.ReadIo(port));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(port, cpu.State.BC);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0x5a, bus.ReadIo(port));
                }

                // 8〜11 Tステート目：PCが進んでIOWriteへ遷移
                for (var t = 8; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IOWrite, t - 8, 4, pc: 0x0002, r: 0x02);
                    Assert.Equal(port, cpu.State.BC);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0x5a, bus.ReadIo(port));
                }

                // 12 Tステート目：ポート出力が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x02);
                Assert.Equal(port, cpu.State.BC);
                Assert.Equal(expectedWz, cpu.State.WZ);
                Assert.Equal(expectedValue, bus.ReadIo(port));
            }

            [Theory]
            [InlineData(0xa2, 0x0100, 0x8000, 0x00, 0x00, 0x00, 0x8001, 0x40, 0x0101)] // INI
            [InlineData(0xa2, 0x1201, 0x8000, 0x00, 0x00, 0x11, 0x8001, 0x00, 0x1202)]
            [InlineData(0xa2, 0x1201, 0x8000, 0x00, 0x01, 0x11, 0x8001, 0x04, 0x1202)]
            [InlineData(0xa2, 0x1201, 0x8000, 0x00, 0xff, 0x11, 0x8001, 0x13, 0x1202)]
            [InlineData(0xa2, 0x12ff, 0x8000, 0x00, 0x80, 0x11, 0x8001, 0x06, 0x1300)]
            [InlineData(0xa2, 0xffff, 0xffff, 0x00, 0x5a, 0xfe, 0x0000, 0xac, 0x0000)]
            [InlineData(0xaa, 0x0100, 0x8000, 0x00, 0x00, 0x00, 0x7fff, 0x40, 0x00ff)] // IND
            [InlineData(0xaa, 0x1201, 0x8000, 0x00, 0x00, 0x11, 0x7fff, 0x04, 0x1200)]
            [InlineData(0xaa, 0x1201, 0x8000, 0x00, 0x01, 0x11, 0x7fff, 0x00, 0x1200)]
            [InlineData(0xaa, 0x1201, 0x8000, 0x00, 0xff, 0x11, 0x7fff, 0x02, 0x1200)]
            [InlineData(0xaa, 0x12ff, 0x8000, 0x00, 0x80, 0x11, 0x7fff, 0x17, 0x12fe)]
            [InlineData(0xaa, 0xffff, 0x0000, 0x00, 0x5a, 0xfe, 0xffff, 0xb9, 0xfffe)]
            public void IniInd_CompletesInSixteenTStates_AndAdvancesPcAndR(
                byte opCode,
                ushort bc,
                ushort hl,
                byte flags,
                byte ioValue,
                byte expectedB,
                ushort expectedHl,
                byte expectedFlags,
                ushort expectedWz
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode);
                bus.LoadAt(hl, 0xcc);
                bus.WriteIo(bc, ioValue);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.HL = hl;
                cpu.State.F = flags;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0x5a5a;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0xcc, bus.ReadByte(hl));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xcc, bus.ReadByte(hl));
                }

                // 8 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x0102, r: 0x02);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0xcc, bus.ReadByte(hl));

                // 9〜12 Tステート目：PCが進んでIOReadへ遷移
                for (var t = 9; t <= 12; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IORead, t - 9, 4, pc: 0x0102, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xcc, bus.ReadByte(hl));
                }

                // 13〜15 Tステート目：ポート入力が完了し、MemoryWriteへ遷移
                for (var t = 13; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 13, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xcc, bus.ReadByte(hl));
                }

                // 16 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                Assert.Equal(expectedB, cpu.State.B);
                Assert.Equal((byte)bc, cpu.State.C);
                Assert.Equal(expectedHl, cpu.State.HL);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal(expectedWz, cpu.State.WZ);
                Assert.Equal(ioValue, bus.ReadByte(hl));
            }

            [Theory]
            [InlineData(0xb2, 1, 0x0100, 0x0200, 0x8000, 0x00, 0x01, 0x8001, 0x04, 0x00, 0x0101, false)] // INIR
            [InlineData(0xb2, 1, 0x0100, 0x0900, 0x8000, 0x00, 0x08, 0x8001, 0x0c, 0x04, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x0800, 0x8000, 0x00, 0x07, 0x8001, 0x04, 0x00, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x0400, 0x8000, 0x80, 0x03, 0x8001, 0x02, 0x02, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x1100, 0x8000, 0xff, 0x10, 0x8001, 0x13, 0x17, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x1200, 0x8000, 0xff, 0x11, 0x8001, 0x17, 0x07, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x0f00, 0x8000, 0xff, 0x0e, 0x8001, 0x1b, 0x03, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x2100, 0x8000, 0xff, 0x20, 0x8001, 0x33, 0x17, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x0900, 0x8000, 0xff, 0x08, 0x8001, 0x1b, 0x07, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x0200, 0x8000, 0xff, 0x01, 0x8001, 0x13, 0x03, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x20f0, 0x8000, 0x7f, 0x1f, 0x8001, 0x19, 0x11, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x21f0, 0x8000, 0x7f, 0x20, 0x8001, 0x31, 0x05, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x1ff0, 0x8000, 0x7f, 0x1e, 0x8001, 0x1d, 0x01, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x08f0, 0x8000, 0x7f, 0x07, 0x8001, 0x11, 0x01, 0x0101, false)]
            [InlineData(0xb2, 1, 0x0100, 0x00f0, 0x8000, 0x7f, 0xff, 0x8001, 0xbd, 0x95, 0x0101, false)]
            [InlineData(0xb2, 1, 0x1fff, 0x0200, 0x8000, 0x00, 0x01, 0x8001, 0x04, 0x08, 0x2000, false)]
            [InlineData(0xb2, 1, 0x2800, 0x0102, 0x8000, 0xff, 0x00, 0x8001, 0x53, 0x53, 0x0103, true)]
            [InlineData(0xb2, 1, 0x2900, 0x0200, 0x8000, 0x00, 0x01, 0x8001, 0x04, 0x28, 0x2901, false)]
            [InlineData(0xb2, 1, 0x2900, 0x0200, 0x8000, 0xff, 0x01, 0x8001, 0x13, 0x2b, 0x2901, false)]
            [InlineData(0xb2, 1, 0x2af0, 0x0200, 0x8000, 0x7f, 0x01, 0x8001, 0x00, 0x2c, 0x2af1, false)]
            [InlineData(0xba, -1, 0x0100, 0x1102, 0x8000, 0xff, 0x10, 0x7fff, 0x13, 0x17, 0x0101, false)] // INDR
            [InlineData(0xba, -1, 0x0100, 0x2010, 0x8000, 0x7f, 0x1f, 0x7fff, 0x08, 0x04, 0x0101, false)]
            public void InirIndr_SingleIteration_AndAdvancesPcAndR(
                byte opCode,
                int direction,
                ushort pc,
                ushort bc,
                ushort hl,
                byte data,
                byte expectedB,
                ushort expectedHl,
                byte intermediateFlags,
                byte expectedFlags,
                ushort expectedWz,
                bool isLastIteration
            )
            {
                var bus = new TestBus();
                bus.LoadAt(pc, 0xed, opCode);
                bus.WriteByte(hl, 0xcc);
                bus.WriteIo(bc, data);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.HL = hl;
                cpu.State.F = 0xff;
                cpu.State.PC = pc;
                cpu.State.WZ = 0x5a5a;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: (ushort)(pc + 1), r: 0x01);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0xcc, bus.ReadByte(hl));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: (ushort)(pc + 1), r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xcc, bus.ReadByte(hl));
                }

                // 8 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: (ushort)(pc + 2), r: 0x02);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0xcc, bus.ReadByte(hl));

                // 9〜12 Tステート目：PCが進んでIOReadへ遷移
                for (var t = 9; t <= 12; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IORead, t - 9, 4, pc: (ushort)(pc + 2), r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xcc, bus.ReadByte(hl));
                }

                // 13〜15 Tステート目：ポート入力が完了し、MemoryWriteへ遷移
                for (var t = 13; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 13, 3, pc: (ushort)(pc + 2), r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xcc, bus.ReadByte(hl));
                }

                if (isLastIteration)
                {
                    // 16 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: (ushort)(pc + 2), r: 0x02);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal((byte)bc, cpu.State.C);
                    Assert.Equal(expectedHl, cpu.State.HL);
                    Assert.Equal(intermediateFlags, cpu.State.F);
                    Assert.Equal(expectedWz, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                }
                else
                {
                    // 16〜20 Tステート目：メモリの書き込みが完了し、Internalへ遷移
                    for (var t = 16; t <= 20; t++)
                    {
                        TestHelper.AssertCycle(
                            cpu,
                            MachineCycleKind.Internal,
                            t - 16,
                            5,
                            pc: (ushort)(pc + 2),
                            r: 0x02
                        );
                        Assert.Equal(expectedB, cpu.State.B);
                        Assert.Equal((byte)bc, cpu.State.C);
                        Assert.Equal(expectedHl, cpu.State.HL);
                        Assert.Equal(intermediateFlags, cpu.State.F);
                        Assert.Equal((ushort)(bc + direction), cpu.State.WZ);
                        Assert.Equal(data, bus.ReadByte(hl));
                    }

                    // 21 Tステート目：ループ用の演算が完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: pc, r: 0x02);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal((byte)bc, cpu.State.C);
                    Assert.Equal(expectedHl, cpu.State.HL);
                    Assert.Equal(expectedFlags, cpu.State.F);
                    Assert.Equal(expectedWz, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadByte(hl));
                }
            }

            [Theory]
            [InlineData(0xb2, 1, 0x0100, 0x0000, 16, 0x0000, 0x0001, 0x02)]
            [InlineData(0xb2, 1, 0x0200, 0x0000, 37, 0x0000, 0x0002, 0x04)]
            [InlineData(0xb2, 1, 0x0300, 0x0000, 58, 0x0000, 0x0003, 0x06)]
            [InlineData(0xba, -1, 0x0100, 0x0000, 16, 0x0000, 0xffff, 0x02)]
            [InlineData(0xba, -1, 0x0200, 0x0000, 37, 0x0000, 0xfffe, 0x04)]
            [InlineData(0xba, -1, 0x0300, 0x0000, 58, 0x0000, 0xfffd, 0x06)]
            public void InirIndr_MultipleBytes(
                byte opCode,
                int direction,
                ushort bc,
                ushort hl,
                int tStates,
                ushort expectedBC,
                ushort expectedHL,
                byte expectedR
            )
            {
                var count = bc >> 8;

                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode);
                bus.WriteIo(bc, 0x11);
                bus.WriteIo((ushort)(((count - 1) << 8) | (byte)bc), 0x22);
                bus.WriteIo((ushort)(((count - 2) << 8) | (byte)bc), 0x33);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.HL = hl;
                cpu.State.PC = 0x0100;

                TestHelper.AdvanceTicks(cpu, tStates - 1);
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: expectedR);
                Assert.Equal(expectedBC, cpu.State.BC);
                Assert.Equal(expectedHL, cpu.State.HL);
                Assert.Equal(0x11, bus.ReadByte(hl));
                Assert.Equal(count > 1 ? 0x22 : 0x00, bus.ReadByte((ushort)(hl + direction)));
                Assert.Equal(count > 2 ? 0x33 : 0x00, bus.ReadByte((ushort)(hl + (direction * 2))));
            }

            [Theory]
            [InlineData(0xa3, 0x0100, 0x8000, 0x00, 0x00, 0x0000, 0x00, 0x8001, 0x40, 0x0001)] // OUTI
            [InlineData(0xa3, 0x0010, 0x8000, 0x00, 0x80, 0xff10, 0xff, 0x8001, 0xaa, 0xff11)]
            [InlineData(0xa3, 0x0220, 0x8080, 0xff, 0x7f, 0x0120, 0x01, 0x8081, 0x11, 0x0121)]
            [InlineData(0xa3, 0x0220, 0x8080, 0x00, 0x80, 0x0120, 0x01, 0x8081, 0x17, 0x0121)]
            [InlineData(0xa3, 0x0320, 0x8080, 0x00, 0x80, 0x0220, 0x02, 0x8081, 0x17, 0x0221)]
            [InlineData(0xa3, 0x1030, 0x80ff, 0x00, 0x01, 0x0f30, 0x0f, 0x8100, 0x08, 0x0f31)]
            [InlineData(0xa3, 0xffff, 0xffff, 0x5a, 0xcc, 0xfeff, 0xfe, 0x0000, 0xae, 0xff00)]
            [InlineData(0xab, 0x0100, 0x8000, 0xff, 0x00, 0x0000, 0x00, 0x7fff, 0x40, 0xffff)] // OUTD
            [InlineData(0xab, 0x0010, 0x8000, 0x00, 0x80, 0xff10, 0xff, 0x7fff, 0xbb, 0xff0f)]
            [InlineData(0xab, 0x0220, 0x8080, 0xff, 0x7f, 0x0120, 0x01, 0x807f, 0x00, 0x011f)]
            [InlineData(0xab, 0x0220, 0x8080, 0x00, 0x80, 0x0120, 0x01, 0x807f, 0x06, 0x011f)]
            [InlineData(0xab, 0x0320, 0x8080, 0x00, 0x80, 0x0220, 0x02, 0x807f, 0x06, 0x021f)]
            [InlineData(0xab, 0xffff, 0x0000, 0x5a, 0xcc, 0xfeff, 0xfe, 0xffff, 0xbb, 0xfefe)]
            public void OutiOutd_CompletesInSixteenTStates_AndAdvancesPcAndR(
                byte opCode,
                ushort bc,
                ushort hl,
                byte flags,
                byte data,
                ushort port,
                byte expectedB,
                ushort expectedHl,
                byte expectedFlags,
                ushort expectedWz
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode);
                bus.LoadAt(hl, data);
                bus.WriteIo(port, 0x55);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.HL = hl;
                cpu.State.F = flags;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0x5a5a;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0x55, bus.ReadIo(port));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0x55, bus.ReadIo(port));
                }

                // 8 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x0102, r: 0x02);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0x55, bus.ReadIo(port));

                // 9〜11 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 9; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 9, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0x55, bus.ReadIo(port));
                }

                // 12〜15 Tステート目：メモリの読み込みが完了し、IOWriteへ遷移
                for (var t = 12; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IOWrite, t - 12, 4, pc: 0x0102, r: 0x02);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal((byte)bc, cpu.State.C);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0x55, bus.ReadIo(port));
                }

                // 16 Tステート目：ポート出力が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                Assert.Equal(expectedB, cpu.State.B);
                Assert.Equal((byte)bc, cpu.State.C);
                Assert.Equal(expectedHl, cpu.State.HL);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal(expectedWz, cpu.State.WZ);
                Assert.Equal(data, bus.ReadIo(port));
            }

            [Theory]
            [InlineData(0xb3, 0x1100, 0x80fe, 0x1000, 0xff, 0x10, 0x80ff, 0x13, 0x17, 0x1001, 0x0101, false)] // OTIR
            [InlineData(0xb3, 0x2000, 0x80fe, 0x1f00, 0x7f, 0x1f, 0x80ff, 0x19, 0x11, 0x1f01, 0x0101, false)]
            [InlineData(0xb3, 0x0102, 0x8000, 0x0002, 0xff, 0x00, 0x8001, 0x57, 0x57, 0x0000, 0x0003, true)]
            [InlineData(0xbb, 0x1100, 0x8100, 0x1000, 0xff, 0x10, 0x80ff, 0x13, 0x17, 0x0fff, 0x0101, false)] // OTDR
            [InlineData(0xbb, 0x2000, 0x8100, 0x1f00, 0x7f, 0x1f, 0x80ff, 0x19, 0x11, 0x1eff, 0x0101, false)]
            [InlineData(0xbb, 0x0102, 0x8000, 0x0002, 0xff, 0x00, 0x7fff, 0x57, 0x57, 0x0000, 0x0001, true)]
            public void OtirOtdr_SingleIteration_AndAdvancesPcAndR(
                byte opCode,
                ushort bc,
                ushort hl,
                ushort port,
                byte data,
                byte expectedB,
                ushort expectedHl,
                byte intermediateFlags,
                byte expectedFlags,
                ushort intermediateWz,
                ushort expectedWz,
                bool isLastIteration
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode);
                bus.LoadAt(hl, data);
                bus.WriteIo(port, 0x55);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.HL = hl;
                cpu.State.F = 0xff;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0x5a5a;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(0xff, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0x55, bus.ReadIo(port));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(0xff, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0x55, bus.ReadIo(port));
                }

                // 8 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x0102, r: 0x02);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(0xff, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0x55, bus.ReadIo(port));

                // 9〜11 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 9; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 9, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(0xff, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0x55, bus.ReadIo(port));
                }

                // 12〜15 Tステート目：メモリの読み込みが完了し、IOWriteへ遷移
                for (var t = 12; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IOWrite, t - 12, 4, pc: 0x0102, r: 0x02);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal((byte)bc, cpu.State.C);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(0xff, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0x55, bus.ReadIo(port));
                }

                if (isLastIteration)
                {
                    // 16 Tステート目：ポート出力が完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal((byte)bc, cpu.State.C);
                    Assert.Equal(expectedHl, cpu.State.HL);
                    Assert.Equal(intermediateFlags, cpu.State.F);
                    Assert.Equal(expectedWz, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadIo(port));
                }
                else
                {
                    // 16〜20 Tステート目：ポート出力が完了し、Internalへ遷移
                    for (var t = 16; t <= 20; t++)
                    {
                        TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 16, 5, pc: 0x0102, r: 0x02);
                        Assert.Equal(expectedB, cpu.State.B);
                        Assert.Equal((byte)bc, cpu.State.C);
                        Assert.Equal(expectedHl, cpu.State.HL);
                        Assert.Equal(intermediateFlags, cpu.State.F);
                        Assert.Equal(intermediateWz, cpu.State.WZ);
                        Assert.Equal(data, bus.ReadIo(port));
                    }

                    // 21 Tステート目：ループ用の演算が完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0100, r: 0x02);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal((byte)bc, cpu.State.C);
                    Assert.Equal(expectedHl, cpu.State.HL);
                    Assert.Equal(expectedFlags, cpu.State.F);
                    Assert.Equal(expectedWz, cpu.State.WZ);
                    Assert.Equal(data, bus.ReadIo(port));
                }
            }

            [Theory]
            [InlineData(0xb3, 1, 0x0100, 0x0000, 16, 0x0000, 0x0001, 0x02)]
            [InlineData(0xb3, 1, 0x0200, 0x0000, 37, 0x0000, 0x0002, 0x04)]
            [InlineData(0xb3, 1, 0x0300, 0x0000, 58, 0x0000, 0x0003, 0x06)]
            [InlineData(0xbb, -1, 0x0100, 0x0000, 16, 0x0000, 0xffff, 0x02)]
            [InlineData(0xbb, -1, 0x0200, 0x0000, 37, 0x0000, 0xfffe, 0x04)]
            [InlineData(0xbb, -1, 0x0300, 0x0000, 58, 0x0000, 0xfffd, 0x06)]
            public void BlockInOut_MultipleBytes(
                byte opCode,
                int direction,
                ushort bc,
                ushort hl,
                int tStates,
                ushort expectedBC,
                ushort expectedHL,
                byte expectedR
            )
            {
                var count = bc >> 8;

                var bus = new TestBus();
                bus.LoadAt(0x0100, 0xed, opCode);
                bus.WriteByte(hl, 0x11);
                bus.WriteByte((ushort)(hl + direction), 0x22);
                bus.WriteByte((ushort)(hl + (direction * 2)), 0x33);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.BC = bc;
                cpu.State.HL = hl;
                cpu.State.PC = 0x0100;

                TestHelper.AdvanceTicks(cpu, tStates - 1);
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: expectedR);
                Assert.Equal(expectedBC, cpu.State.BC);
                Assert.Equal(expectedHL, cpu.State.HL);
                Assert.Equal(0x11, bus.ReadIo((ushort)(((count - 1) << 8) | (byte)bc)));
                Assert.Equal(count > 1 ? 0x22 : 0x55, bus.ReadIo((ushort)(((count - 2) << 8) | (byte)bc)));
                Assert.Equal(count > 2 ? 0x33 : 0x55, bus.ReadIo((ushort)(((count - 3) << 8) | (byte)bc)));
            }
        }
    }
}
