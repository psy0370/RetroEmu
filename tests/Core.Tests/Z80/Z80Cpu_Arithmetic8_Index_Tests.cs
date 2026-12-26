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

            [Theory]
            [InlineData(Register16.IX, 0x86, 0x77, 0x88, 0xff, 0xa8)] // ADD A, (IX+d)
            [InlineData(Register16.IX, 0x8e, 0x77, 0x88, 0x00, 0x51)] // ADC A, (IX+d)
            [InlineData(Register16.IX, 0x96, 0x77, 0x88, 0xef, 0xbf)] // SUB (IX+d)
            [InlineData(Register16.IX, 0x9e, 0x77, 0x88, 0xee, 0xbf)] // SBC A, (IX+d)
            [InlineData(Register16.IX, 0xa6, 0x5a, 0x88, 0x08, 0x18)] // AND (IX+d)
            [InlineData(Register16.IX, 0xae, 0x5a, 0x88, 0xd2, 0x84)] // XOR (IX+d)
            [InlineData(Register16.IX, 0xb6, 0x5a, 0x88, 0xda, 0x88)] // OR (IX+d)
            [InlineData(Register16.IX, 0xbe, 0x77, 0x88, 0x77, 0x9f)] // CP (IX+d)
            [InlineData(Register16.IY, 0x86, 0x77, 0x88, 0xff, 0xa8)] // ADD A, (IY+d)
            [InlineData(Register16.IY, 0x8e, 0x77, 0x88, 0x00, 0x51)] // ADC A, (IY+d)
            [InlineData(Register16.IY, 0x96, 0x77, 0x88, 0xef, 0xbf)] // SUB (IY+d)
            [InlineData(Register16.IY, 0x9e, 0x77, 0x88, 0xee, 0xbf)] // SBC A, (IY+d)
            [InlineData(Register16.IY, 0xa6, 0x5a, 0x88, 0x08, 0x18)] // AND (IY+d)
            [InlineData(Register16.IY, 0xae, 0x5a, 0x88, 0xd2, 0x84)] // XOR (IY+d)
            [InlineData(Register16.IY, 0xb6, 0x5a, 0x88, 0xda, 0x88)] // OR (IY+d)
            [InlineData(Register16.IY, 0xbe, 0x77, 0x88, 0x77, 0x9f)] // CP (IY+d)
            public void Arithmetic8IndirectIndex_CompletesInNinteenTStates_AndAdvancesPcAndR(
                Register16 index,
                byte opCode,
                byte initialValue,
                byte value,
                byte expectedValue,
                byte expectedFlags
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var ix = (ushort?)(index == Register16.IX ? 0x1233 : null);
                var iy = (ushort?)(index == Register16.IY ? 0x1233 : null);

                var data = new byte[] { 0xaa, value, 0xcc };
                var cpu = TestHelper.CreateCpu([prefix, opCode, 0x05], 0x1237, data, c =>
                {
                    c.State.A = initialValue;
                    c.State.SetRegister(index, 0x1233);
                });

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                TestHelper.AssertRegister(cpu, a: initialValue, ix: ix, iy: iy);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    TestHelper.AssertRegister(cpu, a: initialValue, ix: ix, iy: iy);
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    TestHelper.AssertRegister(cpu, a: initialValue, ix: ix, iy: iy);
                }

                // 11～15 Tステート目：変位dを取得し、PCが進んで次のInternalへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 11, 5, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, a: initialValue, ix: ix, iy: iy);
                }

                // 16～18 Tステート目：アドレス計算が完了し、MemoryReadへ遷移
                for (var t = 16; t <= 18; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 16, 3, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, a: initialValue, ix: ix, iy: iy, wz: 0x1238);
                }

                // 19 Tステート目：演算が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0103, r: 0x02);
                TestHelper.AssertRegister(cpu, a: expectedValue, f: expectedFlags, ix: ix, iy: iy, wz: 0x1238);
            }

            public static TheoryData<Register16, byte, byte, byte, byte> Arithmetic8IndirectIndexCases()
            {
                var data = new TheoryData<Register16, byte, byte, byte, byte>();

                foreach (var index in new[] { Register16.IX, Register16.IY })
                {
                    foreach (var opCode in new byte[] { 0x86, 0x8e, 0x96, 0x9e, 0xa6, 0xae, 0xb6, 0xbe })
                    {
                        foreach (var a in new byte[] { 0x00, 0x01, 0x0f, 0x10, 0x7f, 0x80, 0xff })
                        {
                            foreach (var operand in new byte[] { 0x00, 0x01, 0x0f, 0x10, 0x7f, 0x80, 0xff })
                            {
                                foreach (var flags in new byte[] { 0x00, 0xff })
                                {
                                    data.Add(index, opCode, a, operand, flags);
                                }
                            }
                        }
                    }
                }

                return data;
            }

            [Theory]
            [MemberData(nameof(Arithmetic8IndirectIndexCases))]
            public void Arithmetic8IndirectIndex_MatchesArithmetic8IndirectHl(
                Register16 index,
                byte opCode,
                byte initialA,
                byte operand,
                byte initialFlags
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);

                var hl = TestHelper.CreateCpu([opCode], 0x1238, [operand], c =>
                {
                    c.State.A = initialA;
                    c.State.HL = 0x1238;
                    c.State.F = initialFlags;
                });
                var hlTicks = TestHelper.RunInstruction(hl, endPc: 0x0101);

                var ix = TestHelper.CreateCpu([prefix, opCode, 0x05], 0x1238, [operand], c =>
                {
                    c.State.A = initialA;
                    c.State.SetRegister(index, 0x1233);
                    c.State.F = initialFlags;
                });
                var ixTicks = TestHelper.RunInstruction(ix, endPc: 0x0103);

                Assert.Equal(hlTicks + 12, ixTicks);
                Assert.Equal(hl.State.A, ix.State.A);
                Assert.Equal(hl.State.F, ix.State.F);
                Assert.Equal(0x1238, ix.State.WZ);
                Assert.Equal(hl.Memory.ReadByte(0x1238), ix.Memory.ReadByte(0x1238));
            }

            [Theory]
            [InlineData(Register16.IX, 0x84, 0xff, 0xa8)] // ADD A, IXh*
            [InlineData(Register16.IX, 0x85, 0x10, 0x11)] // ADD A, IXl*
            [InlineData(Register16.IX, 0x8c, 0x00, 0x51)] // ADC A, IXh*
            [InlineData(Register16.IX, 0x8d, 0x11, 0x11)] // ADC A, IXl*
            [InlineData(Register16.IX, 0x94, 0xef, 0xbf)] // SUB IXh*
            [InlineData(Register16.IX, 0x95, 0xde, 0x9f)] // SUB IXl*
            [InlineData(Register16.IX, 0x9c, 0xee, 0xbf)] // SBC A, IXh*
            [InlineData(Register16.IX, 0x9d, 0xdd, 0x9f)] // SBC A, IXl*
            [InlineData(Register16.IX, 0xa4, 0x00, 0x54)] // AND IXh*
            [InlineData(Register16.IX, 0xa5, 0x11, 0x14)] // AND IXl*
            [InlineData(Register16.IX, 0xac, 0xff, 0xac)] // XOR IXh*
            [InlineData(Register16.IX, 0xad, 0xee, 0xac)] // XOR IXl*
            [InlineData(Register16.IX, 0xb4, 0xff, 0xac)] // OR IXh*
            [InlineData(Register16.IX, 0xb5, 0xff, 0xac)] // OR IXl*
            [InlineData(Register16.IX, 0xbc, null, 0x9f)] // CP IXh*
            [InlineData(Register16.IX, 0xbd, null, 0x9f)] // CP IXl*
            [InlineData(Register16.IY, 0x84, 0x21, 0x31)] // ADD A, IYh*
            [InlineData(Register16.IY, 0x85, 0x32, 0x31)] // ADD A, IYl*
            [InlineData(Register16.IY, 0x8c, 0x22, 0x31)] // ADC A, IYh*
            [InlineData(Register16.IY, 0x8d, 0x33, 0x31)] // ADC A, IYl*
            [InlineData(Register16.IY, 0x94, 0xcd, 0x9f)] // SUB IYh*
            [InlineData(Register16.IY, 0x95, 0xbc, 0xbf)] // SUB IYl*
            [InlineData(Register16.IY, 0x9c, 0xcc, 0x9f)] // SBC A, IYh*
            [InlineData(Register16.IY, 0x9d, 0xbb, 0xbf)] // SBC A, IYl*
            [InlineData(Register16.IY, 0xa4, 0x22, 0x34)] // AND IYh*
            [InlineData(Register16.IY, 0xa5, 0x33, 0x34)] // AND IYl*
            [InlineData(Register16.IY, 0xac, 0xdd, 0x8c)] // XOR IYh*
            [InlineData(Register16.IY, 0xad, 0xcc, 0x8c)] // XOR IYl*
            [InlineData(Register16.IY, 0xb4, 0xff, 0xac)] // OR IYh*
            [InlineData(Register16.IY, 0xb5, 0xff, 0xac)] // OR IYl*
            [InlineData(Register16.IY, 0xbc, null, 0xbf)] // CP IYh*
            [InlineData(Register16.IY, 0xbd, null, 0xbf)] // CP IYl*
            public void Arithmetic8Index_CompletesInEightTStates_AndAdvancesPcAndR(
                Register16 index,
                byte opCode,
                int? expectedA,
                byte expectedFlags
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);

                var cpu = TestHelper.CreateCpu([prefix, opCode]);

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                TestHelper.AssertRegister(cpu);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    TestHelper.AssertRegister(cpu);
                }

                // 8 Tステート目：レジスタの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                TestHelper.AssertRegister(cpu, f: expectedFlags,
                    assignList: expectedA is { } e ? [(Register8.A, (byte)e)] : null);
            }

            public static TheoryData<Register16, byte, byte, byte, byte, Register8> Arithmetic8IndexCases()
            {
                var data = new TheoryData<Register16, byte, byte, byte, byte, Register8>();

                foreach (var index in new[] { Register16.IX, Register16.IY })
                {
                    foreach (var opBase in new byte[] { 0x80, 0x88, 0x90, 0x98, 0xa0, 0xa8, 0xb0, 0xb8 })
                    {
                        foreach (var (code, r) in Z80State.GetRegister8List(index))
                        {
                            if (Z80State.IsPartIndexRegister(r))
                            {
                                foreach (var a in new byte[] { 0x00, 0x01, 0x0f, 0x10, 0x7f, 0x80, 0xff })
                                {
                                    foreach (var operand in new byte[] { 0x00, 0x01, 0x0f, 0x10, 0x7f, 0x80, 0xff })
                                    {
                                        foreach (var flags in new byte[] { 0x00, 0xff })
                                        {
                                            data.Add(index, (byte)(opBase | code), a, operand, flags, r);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                return data;
            }

            [Theory]
            [MemberData(nameof(Arithmetic8IndexCases))]
            public void Arithmetic8Index_MatchesArithmetic8Hl(
                Register16 index,
                byte opCode,
                byte initialA,
                byte operand,
                byte initialFlags,
                Register8 register
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var srcRegHl = (register is Register8.IXH or Register8.IYH) ? Register8.H : Register8.L;

                var hl = TestHelper.CreateCpu([opCode], init: c =>
                {
                    c.State.A = initialA;
                    c.State.SetRegister(srcRegHl, operand);
                    c.State.F = initialFlags;
                });
                var hlTicks = TestHelper.RunInstruction(hl, endPc: 0x0101);

                var ix = TestHelper.CreateCpu([prefix, opCode], init: c =>
                {
                    c.State.A = initialA;
                    c.State.SetRegister(register, operand);
                    c.State.F = initialFlags;
                });
                var ixTicks = TestHelper.RunInstruction(ix, endPc: 0x0102);

                Assert.Equal(hlTicks + 4, ixTicks);
                Assert.Equal(hl.State.A, ix.State.A);
                Assert.Equal(hl.State.F, ix.State.F);
            }

            [Theory]
            [InlineData(Register16.IX, 0x24, Register8.IXH, 0x89, 0x89)] // INC IXh*
            [InlineData(Register16.IX, 0x25, Register8.IXH, 0x87, 0x83)] // DEC IXh*
            [InlineData(Register16.IX, 0x2c, Register8.IXL, 0x9a, 0x89)] // INC IXl*
            [InlineData(Register16.IX, 0x2d, Register8.IXL, 0x98, 0x8b)] // DEC IXl*
            [InlineData(Register16.IY, 0x24, Register8.IYH, 0xab, 0xa9)] // INC IYh*
            [InlineData(Register16.IY, 0x25, Register8.IYH, 0xa9, 0xab)] // DEC IYh*
            [InlineData(Register16.IY, 0x2c, Register8.IYL, 0xbc, 0xa9)] // INC IYl*
            [InlineData(Register16.IY, 0x2d, Register8.IYL, 0xba, 0xab)] // DEC IYl*
            public void IncDecIndex_CompletesInEightTStates_AndAdvancesPcAndR(
                Register16 index,
                byte opCode,
                Register8 register,
                byte expectedValue,
                byte expectedFlags
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);

                var cpu = TestHelper.CreateCpu([prefix, opCode]);

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                TestHelper.AssertRegister(cpu);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    TestHelper.AssertRegister(cpu);
                }

                // 8 Tステート目：レジスタの増減が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                TestHelper.AssertRegister(cpu, f: expectedFlags, assignList: [(register, expectedValue)]);
            }

            public static TheoryData<Register16, byte, byte, byte, Register8> IncDecIndexCases()
            {
                var data = new TheoryData<Register16, byte, byte, byte, Register8>();

                foreach (var index in new[] { Register16.IX, Register16.IY })
                {
                    foreach (var opBase in new byte[] { 0x04, 0x05 })
                    {
                        foreach (var (code, r) in Z80State.GetRegister8List(index))
                        {
                            if (Z80State.IsPartIndexRegister(r))
                            {
                                for (var v = 0; v <= 0xff; v++)
                                {
                                    foreach (var flags in new byte[] { 0x00, 0xff })
                                    {
                                        data.Add(index, (byte)(opBase | (code << 3)), (byte)v, flags, r);
                                    }
                                }
                            }
                        }
                    }
                }

                return data;
            }

            [Theory]
            [MemberData(nameof(IncDecIndexCases))]
            public void IncDecIndex_MatchesIncDecHl(
                Register16 index,
                byte opCode,
                byte initialValue,
                byte initialFlags,
                Register8 register
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var dstRegHl = (register is Register8.IXH or Register8.IYH) ? Register8.H : Register8.L;

                var hl = TestHelper.CreateCpu([opCode], init: c =>
                {
                    c.State.SetRegister(dstRegHl, initialValue);
                    c.State.F = initialFlags;
                });
                var hlTicks = TestHelper.RunInstruction(hl, endPc: 0x0101);

                var ix = TestHelper.CreateCpu([prefix, opCode], init: c =>
                {
                    c.State.SetRegister(register, initialValue);
                    c.State.F = initialFlags;
                });
                var ixTicks = TestHelper.RunInstruction(ix, endPc: 0x0102);

                Assert.Equal(hlTicks + 4, ixTicks);
                Assert.Equal(hl.State.GetRegister(dstRegHl), ix.State.GetRegister(register));
                Assert.Equal(hl.State.F, ix.State.F);
            }
        }
    }
}
