using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Arithmetic8_Index_Tests
        {
            [Theory]
            [InlineData(Register16.IX, 0x34, 0xbb, 0xa9, 0xbc)] // INC (IX+d)
            [InlineData(Register16.IX, 0x35, 0xbb, 0xab, 0xba)] // DEC (IX+d)
            [InlineData(Register16.IY, 0x34, 0xbb, 0xa9, 0xbc)] // INC (IY+d)
            [InlineData(Register16.IY, 0x35, 0xbb, 0xab, 0xba)] // DEC (IY+d)
            public void IncDecIndirectIndex_CompletesInTwentyThreeTStates_AndAdvancesPcAndR(
                Register16 index,
                byte opCode,
                byte initialValue,
                byte expectedFlags,
                byte expectedValue
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var ix = (ushort?)(index == Register16.IX ? 0x1233 : null);
                var iy = (ushort?)(index == Register16.IY ? 0x1233 : null);

                var data = new byte[] { 0xaa, initialValue, 0xcc };
                var cpu = TestHelper.CreateCpu([prefix, opCode, 0x05], 0x1237, data, c =>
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

                // 11～15 Tステート目：変位dを取得し、PCが進んで次のInternalへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 11, 5, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 16～19 Tステート目：アドレス計算が完了し、MemoryReadへ遷移
                for (var t = 16; t <= 19; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 16, 4, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0x1238);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 20～22 Tステート目：フラグレジスタの更新が完了し、MemoryWriteへ遷移
                for (var t = 20; t <= 22; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 20, 3, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, f: expectedFlags, ix: ix, iy: iy, wz: 0x1238);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 23 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0103, r: 0x02);
                TestHelper.AssertRegister(cpu, f: expectedFlags, ix: ix, iy: iy, wz: 0x1238);
                Assert.Equal(0xaa, cpu.Memory.ReadByte(0x1237));
                Assert.Equal(expectedValue, cpu.Memory.ReadByte(0x1238));
                Assert.Equal(0xcc, cpu.Memory.ReadByte(0x1239));
            }

            public static TheoryData<Register16, byte, byte, byte> IncDecIndirectIndexCases()
            {
                var data = new TheoryData<Register16, byte, byte, byte>();

                foreach (var index in new[] { Register16.IX, Register16.IY })
                {
                    foreach (var opCode in new byte[] { 0x34, 0x35 })
                    {
                        for (var value = 0; value < 256; value++)
                        {
                            foreach (var flags in new byte[] { 0x00, 0xff })
                            {
                                data.Add(index, opCode, (byte)value, flags);
                            }
                        }
                    }
                }

                return data;
            }

            [Theory]
            [MemberData(nameof(IncDecIndirectIndexCases))]
            public void IncDecIndirectIndex_MatchesIncDecIndirectHl(
                Register16 index,
                byte opCode,
                byte initialValue,
                byte initialFlags
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);

                var hl = TestHelper.CreateCpu([opCode], 0x1238, [initialValue], c =>
                {
                    c.State.HL = 0x1238;
                    c.State.F = initialFlags;
                });
                var hlTicks = TestHelper.RunInstruction(hl, endPc: 0x0101);

                var ix = TestHelper.CreateCpu([prefix, opCode, 0x05], 0x1238, [initialValue], c =>
                {
                    c.State.SetRegister(index, 0x1233);
                    c.State.F = initialFlags;
                });
                var ixTicks = TestHelper.RunInstruction(ix, endPc: 0x0103);

                Assert.Equal(hlTicks + 12, ixTicks);
                Assert.Equal(hl.State.F, ix.State.F);
                Assert.Equal(0x1238, ix.State.WZ);
                Assert.Equal(hl.Memory.ReadByte(0x1238), ix.Memory.ReadByte(0x1238));
            }
        }
    }
}
