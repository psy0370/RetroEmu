using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Load8_Index_Tests
        {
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

                foreach (var (code, r) in Z80State.GetRegister8List(RegisterGroup.Default))
                {
                    var opCode = (byte)(0x46 | (code << 3));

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

            public static TheoryData<Register16, ushort, byte, Register8, byte> IndexedStoreCases()
            {
                var data = new TheoryData<Register16, ushort, byte, Register8, byte>();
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
                    foreach (var (code, r) in Z80State.GetRegister8List(RegisterGroup.Default))
                    {
                        data.Add(index, value, d, r, code);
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
                Register8 r,
                byte code
            )
            {
                var address = (ushort)(indexValue + (sbyte)d);
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var opCode = (byte)(0x70 | code);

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
