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
                cpu.State.A = 0x55;
                cpu.State.F = flags;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0x5a5a;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(0x55, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0xcc, bus.ReadByte(hl));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(0x55, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xcc, bus.ReadByte(hl));
                }

                // 8 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x0102, r: 0x02);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(0x55, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0xcc, bus.ReadByte(hl));

                // 9〜12 Tステート目：PCが進んでIOReadへ遷移
                for (var t = 9; t <= 12; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.IORead, t - 9, 4, pc: 0x0102, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(0x55, cpu.State.A);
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
                    Assert.Equal(0x55, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xcc, bus.ReadByte(hl));
                }

                // 16 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                Assert.Equal(expectedB, cpu.State.B);
                Assert.Equal((byte)bc, cpu.State.C);
                Assert.Equal(expectedHl, cpu.State.HL);
                Assert.Equal(0x55, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal(expectedWz, cpu.State.WZ);
                Assert.Equal(ioValue, bus.ReadByte(hl));
            }

            [Theory]
            [InlineData(0xa3, 0x0100, 0x8000, 0x00, 0x00, 0x0000, 0x00, 0x8001, 0x40, 0x0001)]
            [InlineData(0xa3, 0x0010, 0x8000, 0x00, 0x80, 0xff10, 0xff, 0x8001, 0xaa, 0xff11)]
            [InlineData(0xa3, 0x0220, 0x8080, 0xff, 0x7f, 0x0120, 0x01, 0x8081, 0x11, 0x0121)]
            [InlineData(0xa3, 0x0220, 0x8080, 0x00, 0x80, 0x0120, 0x01, 0x8081, 0x17, 0x0121)]
            [InlineData(0xa3, 0x0320, 0x8080, 0x00, 0x80, 0x0220, 0x02, 0x8081, 0x17, 0x0221)]
            [InlineData(0xa3, 0x1030, 0x80ff, 0x00, 0x01, 0x0f30, 0x0f, 0x8100, 0x08, 0x0f31)]
            [InlineData(0xa3, 0xffff, 0xffff, 0x5a, 0xcc, 0xfeff, 0xfe, 0x0000, 0xae, 0xff00)]
            [InlineData(0xab, 0x0100, 0x8000, 0xff, 0x00, 0x0000, 0x00, 0x7fff, 0x40, 0xffff)]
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
                cpu.State.A = 0x55;
                cpu.State.F = flags;
                cpu.State.PC = 0x0100;
                cpu.State.WZ = 0x5a5a;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(0x55, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0x55, bus.ReadIo(port));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(0x55, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0x55, bus.ReadIo(port));
                }

                // 8 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x0102, r: 0x02);
                Assert.Equal(bc, cpu.State.BC);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(0x55, cpu.State.A);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0x55, bus.ReadIo(port));

                // 9〜11 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 9; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 9, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(bc, cpu.State.BC);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(0x55, cpu.State.A);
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
                    Assert.Equal(0x55, cpu.State.A);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0x55, bus.ReadIo(port));
                }

                // 16 Tステート目：ポート出力が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                Assert.Equal(expectedB, cpu.State.B);
                Assert.Equal((byte)bc, cpu.State.C);
                Assert.Equal(expectedHl, cpu.State.HL);
                Assert.Equal(0x55, cpu.State.A);
                Assert.Equal(expectedFlags, cpu.State.F);
                Assert.Equal(expectedWz, cpu.State.WZ);
                Assert.Equal(data, bus.ReadIo(port));
            }
        }
    }
}
