using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_RotateShift_Index_Tests
        {
            public static TheoryData<Register16, ushort, byte, ushort> DisplacementCases()
            {
                var data = new TheoryData<Register16, ushort, byte, ushort>();
                foreach (var index in new[] { Register16.IX, Register16.IY })
                {
                    // (インデックス初期値, 変位d, 期待アドレス)
                    data.Add(index, 0x2000, 0x00, 0x2000);
                    data.Add(index, 0x2000, 0x7f, 0x207f);
                    data.Add(index, 0x2000, 0x80, 0x1f80); // 負：-128
                    data.Add(index, 0x2000, 0xff, 0x1fff); // 負：-1
                    data.Add(index, 0xffff, 0x01, 0x0000); // 上方向の桁あふれ
                    data.Add(index, 0x0000, 0xff, 0xffff); // 下方向の桁あふれ
                }
                return data;
            }

            [Theory]
            [MemberData(nameof(DisplacementCases))]
            public void CbTableRotateShiftIndirectIndex_UsesSignedDisplacement(
                Register16 index, ushort indexValue, byte d, ushort address)
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var cpu = TestHelper.CreateCpu([prefix, 0xcb, d, 0x06], address, [0x81], c =>
                {
                    c.State.SetRegister(index, indexValue);
                });

                TestHelper.RunInstruction(cpu, endPc: 0x0104);

                Assert.Equal(address, cpu.State.WZ);
                Assert.Equal(0x03, cpu.Memory.ReadByte(address)); // RLC 0x81 = 0x03（キャリー1）
            }

            [Theory]
            [InlineData(Register16.IX, Register8.B, 0x00, 0x77, 0x25)] // RLC (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x01, 0x77, 0x25)] // RLC (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x02, 0x77, 0x25)] // RLC (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x03, 0x77, 0x25)] // RLC (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x04, 0x77, 0x25)] // RLC (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x05, 0x77, 0x25)] // RLC (IX+d), L*
            [InlineData(Register16.IX, null, 0x06, 0x77, 0x25)] // RLC (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x07, 0x77, 0x25)] // RLC (IX+d), A*
            [InlineData(Register16.IY, null, 0x06, 0x77, 0x25)] // RLC (IY+d)
            [InlineData(Register16.IX, Register8.B, 0x08, 0xdd, 0x8d)] // RRC (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x09, 0xdd, 0x8d)] // RRC (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x0a, 0xdd, 0x8d)] // RRC (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x0b, 0xdd, 0x8d)] // RRC (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x0c, 0xdd, 0x8d)] // RRC (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x0d, 0xdd, 0x8d)] // RRC (IX+d), L*
            [InlineData(Register16.IX, null, 0x0e, 0xdd, 0x8d)] // RRC (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x0f, 0xdd, 0x8d)] // RRC (IX+d), A*
            [InlineData(Register16.IY, null, 0x0e, 0xdd, 0x8d)] // RRC (IY+d)
            [InlineData(Register16.IX, Register8.B, 0x10, 0x77, 0x25)] // RL (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x11, 0x77, 0x25)] // RL (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x12, 0x77, 0x25)] // RL (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x13, 0x77, 0x25)] // RL (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x14, 0x77, 0x25)] // RL (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x15, 0x77, 0x25)] // RL (IX+d), L*
            [InlineData(Register16.IX, null, 0x16, 0x77, 0x25)] // RL (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x17, 0x77, 0x25)] // RL (IX+d), A*
            [InlineData(Register16.IY, null, 0x16, 0x77, 0x25)] // RL (IY+d)
            [InlineData(Register16.IX, Register8.B, 0x18, 0xdd, 0x8d)] // RR (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x19, 0xdd, 0x8d)] // RR (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x1a, 0xdd, 0x8d)] // RR (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x1b, 0xdd, 0x8d)] // RR (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x1c, 0xdd, 0x8d)] // RR (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x1d, 0xdd, 0x8d)] // RR (IX+d), L*
            [InlineData(Register16.IX, null, 0x1e, 0xdd, 0x8d)] // RR (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x1f, 0xdd, 0x8d)] // RR (IX+d), A*
            [InlineData(Register16.IY, null, 0x1e, 0xdd, 0x8d)] // RR (IY+d)
            [InlineData(Register16.IX, Register8.B, 0x20, 0x76, 0x21)] // SLA (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x21, 0x76, 0x21)] // SLA (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x22, 0x76, 0x21)] // SLA (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x23, 0x76, 0x21)] // SLA (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x24, 0x76, 0x21)] // SLA (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x25, 0x76, 0x21)] // SLA (IX+d), L*
            [InlineData(Register16.IX, null, 0x26, 0x76, 0x21)] // SLA (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x27, 0x76, 0x21)] // SLA (IX+d), A*
            [InlineData(Register16.IY, null, 0x26, 0x76, 0x21)] // SLA (IY+d)
            [InlineData(Register16.IX, Register8.B, 0x28, 0xdd, 0x8d)] // SRA (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x29, 0xdd, 0x8d)] // SRA (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x2a, 0xdd, 0x8d)] // SRA (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x2b, 0xdd, 0x8d)] // SRA (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x2c, 0xdd, 0x8d)] // SRA (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x2d, 0xdd, 0x8d)] // SRA (IX+d), L*
            [InlineData(Register16.IX, null, 0x2e, 0xdd, 0x8d)] // SRA (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x2f, 0xdd, 0x8d)] // SRA (IX+d), A*
            [InlineData(Register16.IY, null, 0x2e, 0xdd, 0x8d)] // SRA (IY+d)
            [InlineData(Register16.IX, Register8.B, 0x30, 0x77, 0x25)] // SLL (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x31, 0x77, 0x25)] // SLL (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x32, 0x77, 0x25)] // SLL (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x33, 0x77, 0x25)] // SLL (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x34, 0x77, 0x25)] // SLL (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x35, 0x77, 0x25)] // SLL (IX+d), L*
            [InlineData(Register16.IX, null, 0x36, 0x77, 0x25)] // SLL (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x37, 0x77, 0x25)] // SLL (IX+d), A*
            [InlineData(Register16.IY, null, 0x36, 0x77, 0x25)] // SLL (IY+d)
            [InlineData(Register16.IX, Register8.B, 0x38, 0x5d, 0x09)] // SRL (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x39, 0x5d, 0x09)] // SRL (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x3a, 0x5d, 0x09)] // SRL (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x3b, 0x5d, 0x09)] // SRL (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x3c, 0x5d, 0x09)] // SRL (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x3d, 0x5d, 0x09)] // SRL (IX+d), L*
            [InlineData(Register16.IX, null, 0x3e, 0x5d, 0x09)] // SRL (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x3f, 0x5d, 0x09)] // SRL (IX+d), A*
            [InlineData(Register16.IY, null, 0x3e, 0x5d, 0x09)] // SRL (IY+d)
            public void CbTableRotateShift_CompletesInTwentyThreeTStates_AndAdvancesPcAndR(
                Register16 index,
                Register8? register,
                byte opCode,
                byte expectedValue,
                byte expectedFlags
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var ix = (ushort?)(index == Register16.IX ? 0x1233 : null);
                var iy = (ushort?)(index == Register16.IY ? 0x1233 : null);

                var data = new byte[] { 0xaa, 0xbb, 0xcc };
                var cpu = TestHelper.CreateCpu([prefix, 0xcb, 0x05, opCode], 0x1237, data, c =>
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

                // 16～19 Tステート目：オペコードの取得とアドレス計算が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 16; t <= 19; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 16, 4, pc: 0x0104, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0x1238);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 20～22 Tステート目：メモリの読み込みが完了し、MemoryWriteへ遷移
                for (var t = 20; t <= 22; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 20, 3, pc: 0x0104, r: 0x02);
                    TestHelper.AssertRegister(cpu, f: expectedFlags, ix: ix, iy: iy, wz: 0x1238);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 23 Tステート目：演算とメモリ書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0104, r: 0x02);
                TestHelper.AssertRegister(cpu, f: expectedFlags, ix: ix, iy: iy, wz: 0x1238,
                    assignList: register is { } r ? [(r, expectedValue)] : null);
                Assert.Equal(0xaa, cpu.Memory.ReadByte(0x1237));
                Assert.Equal(expectedValue, cpu.Memory.ReadByte(0x1238));
                Assert.Equal(0xcc, cpu.Memory.ReadByte(0x1239));
            }

            public static TheoryData<Register16, byte, byte, byte, byte> CbTableRotateShiftIndirectIndexCases()
            {
                var data = new TheoryData<Register16, byte, byte, byte, byte>();

                foreach (var index in new[] { Register16.IX, Register16.IY })
                {
                    foreach (var opBase in new byte[] { 0x00, 0x08, 0x10, 0x18, 0x20, 0x28, 0x30, 0x38 })
                    {
                        for (byte r = 0; r <= 7; r++)
                        {
                            var opCode = opBase | r;

                            foreach (var v in new byte[] { 0x00, 0x01, 0x0f, 0x10, 0x7f, 0x80, 0xff })
                            {
                                foreach (var flags in new byte[] { 0x00, 0xff })
                                {
                                    data.Add(index, (byte)(opBase | 0x06), (byte)opCode, v, flags);
                                }
                            }
                        }
                    }
                }

                return data;
            }

            [Theory]
            [MemberData(nameof(CbTableRotateShiftIndirectIndexCases))]
            public void CbTableRotateShiftIndirectIndex_MatchesIndirectHl(
                Register16 index,
                byte opCode,
                byte opCodeIndex,
                byte initialValue,
                byte initialFlags
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);

                var hl = TestHelper.CreateCpu([0xcb, opCode], 0x1238, [initialValue], c =>
                {
                    c.State.HL = 0x1238;
                    c.State.F = initialFlags;
                });
                var hlTicks = TestHelper.RunInstruction(hl, endPc: 0x0102);

                var ix = TestHelper.CreateCpu([prefix, 0xcb, 0x05, opCodeIndex], 0x1238, [initialValue], c =>
                {
                    c.State.SetRegister(index, 0x1233);
                    c.State.F = initialFlags;
                });
                var ixTicks = TestHelper.RunInstruction(ix, endPc: 0x0104);

                Assert.Equal(hlTicks + 8, ixTicks);
                Assert.Equal(hl.State.F, ix.State.F);
                Assert.Equal(0x1238, ix.State.WZ);
                Assert.Equal(hl.Memory.ReadByte(0x1238), ix.Memory.ReadByte(0x1238));
            }

            [Theory]
            [InlineData(Register16.IX, 0x40, 0x1237, 0x11)] // BIT 0, (IX+d)*
            [InlineData(Register16.IX, 0x41, 0x1237, 0x11)] // BIT 0, (IX+d)*
            [InlineData(Register16.IX, 0x42, 0x1237, 0x11)] // BIT 0, (IX+d)*
            [InlineData(Register16.IX, 0x43, 0x1237, 0x11)] // BIT 0, (IX+d)*
            [InlineData(Register16.IX, 0x44, 0x2833, 0x39)] // BIT 0, (IX+d)*
            [InlineData(Register16.IX, 0x45, 0x2833, 0x39)] // BIT 0, (IX+d)*
            [InlineData(Register16.IX, 0x46, 0x2833, 0x39)] // BIT 0, (IX+d)
            [InlineData(Register16.IX, 0x47, 0x2833, 0x39)] // BIT 0, (IX+d)*
            [InlineData(Register16.IY, 0x46, 0x1237, 0x11)] // BIT 0, (IY+d)
            [InlineData(Register16.IX, 0x48, 0x1237, 0x11)] // BIT 1, (IX+d)*
            [InlineData(Register16.IX, 0x49, 0x1237, 0x11)] // BIT 1, (IX+d)*
            [InlineData(Register16.IX, 0x4a, 0x1237, 0x11)] // BIT 1, (IX+d)*
            [InlineData(Register16.IX, 0x4b, 0x2833, 0x39)] // BIT 1, (IX+d)*
            [InlineData(Register16.IX, 0x4c, 0x2833, 0x39)] // BIT 1, (IX+d)*
            [InlineData(Register16.IX, 0x4d, 0x2833, 0x39)] // BIT 1, (IX+d)*
            [InlineData(Register16.IX, 0x4e, 0x2833, 0x39)] // BIT 1, (IX+d)
            [InlineData(Register16.IX, 0x4f, 0x1237, 0x11)] // BIT 1, (IX+d)*
            [InlineData(Register16.IY, 0x4e, 0x1237, 0x11)] // BIT 1, (IY+d)
            [InlineData(Register16.IX, 0x50, 0x1237, 0x55)] // BIT 2, (IX+d)*
            [InlineData(Register16.IX, 0x51, 0x1237, 0x55)] // BIT 2, (IX+d)*
            [InlineData(Register16.IX, 0x52, 0x1237, 0x55)] // BIT 2, (IX+d)*
            [InlineData(Register16.IX, 0x53, 0x1237, 0x55)] // BIT 2, (IX+d)*
            [InlineData(Register16.IX, 0x54, 0x2833, 0x7d)] // BIT 2, (IX+d)*
            [InlineData(Register16.IX, 0x55, 0x2833, 0x7d)] // BIT 2, (IX+d)*
            [InlineData(Register16.IX, 0x56, 0x2833, 0x7d)] // BIT 2, (IX+d)
            [InlineData(Register16.IX, 0x57, 0x2833, 0x7d)] // BIT 2, (IX+d)*
            [InlineData(Register16.IY, 0x56, 0x1237, 0x55)] // BIT 2, (IY+d)
            [InlineData(Register16.IX, 0x58, 0x1237, 0x11)] // BIT 3, (IX+d)*
            [InlineData(Register16.IX, 0x59, 0x1237, 0x11)] // BIT 3, (IX+d)*
            [InlineData(Register16.IX, 0x5a, 0x1237, 0x11)] // BIT 3, (IX+d)*
            [InlineData(Register16.IX, 0x5b, 0x1237, 0x11)] // BIT 3, (IX+d)*
            [InlineData(Register16.IX, 0x5c, 0x2833, 0x39)] // BIT 3, (IX+d)*
            [InlineData(Register16.IX, 0x5d, 0x2833, 0x39)] // BIT 3, (IX+d)*
            [InlineData(Register16.IX, 0x5e, 0x2833, 0x39)] // BIT 3, (IX+d)
            [InlineData(Register16.IX, 0x5f, 0x2833, 0x39)] // BIT 3, (IX+d)*
            [InlineData(Register16.IY, 0x5e, 0x1237, 0x11)] // BIT 3, (IY+d)
            [InlineData(Register16.IX, 0x60, 0x1237, 0x11)] // BIT 4, (IX+d)*
            [InlineData(Register16.IX, 0x61, 0x1237, 0x11)] // BIT 4, (IX+d)*
            [InlineData(Register16.IX, 0x62, 0x1237, 0x11)] // BIT 4, (IX+d)*
            [InlineData(Register16.IX, 0x63, 0x1237, 0x11)] // BIT 4, (IX+d)*
            [InlineData(Register16.IX, 0x64, 0x2833, 0x39)] // BIT 4, (IX+d)*
            [InlineData(Register16.IX, 0x65, 0x2833, 0x39)] // BIT 4, (IX+d)*
            [InlineData(Register16.IX, 0x66, 0x2833, 0x39)] // BIT 4, (IX+d)
            [InlineData(Register16.IX, 0x67, 0x2833, 0x39)] // BIT 4, (IX+d)*
            [InlineData(Register16.IY, 0x66, 0x1237, 0x11)] // BIT 4, (IY+d)
            [InlineData(Register16.IX, 0x68, 0x1237, 0x11)] // BIT 5, (IX+d)*
            [InlineData(Register16.IX, 0x69, 0x1237, 0x11)] // BIT 5, (IX+d)*
            [InlineData(Register16.IX, 0x6a, 0x1237, 0x11)] // BIT 5, (IX+d)*
            [InlineData(Register16.IX, 0x6b, 0x1237, 0x11)] // BIT 5, (IX+d)*
            [InlineData(Register16.IX, 0x6c, 0x2833, 0x39)] // BIT 5, (IX+d)*
            [InlineData(Register16.IX, 0x6d, 0x2833, 0x39)] // BIT 5, (IX+d)*
            [InlineData(Register16.IX, 0x6e, 0x2833, 0x39)] // BIT 5, (IX+d)
            [InlineData(Register16.IX, 0x6f, 0x2833, 0x39)] // BIT 5, (IX+d)*
            [InlineData(Register16.IY, 0x6e, 0x1237, 0x11)] // BIT 5, (IY+d)
            [InlineData(Register16.IX, 0x70, 0x1237, 0x55)] // BIT 6, (IX+d)*
            [InlineData(Register16.IX, 0x71, 0x1237, 0x55)] // BIT 6, (IX+d)*
            [InlineData(Register16.IX, 0x72, 0x1237, 0x55)] // BIT 6, (IX+d)*
            [InlineData(Register16.IX, 0x73, 0x1237, 0x55)] // BIT 6, (IX+d)*
            [InlineData(Register16.IX, 0x74, 0x2833, 0x7d)] // BIT 6, (IX+d)*
            [InlineData(Register16.IX, 0x75, 0x2833, 0x7d)] // BIT 6, (IX+d)*
            [InlineData(Register16.IX, 0x76, 0x2833, 0x7d)] // BIT 6, (IX+d)
            [InlineData(Register16.IX, 0x77, 0x2833, 0x7d)] // BIT 6, (IX+d)*
            [InlineData(Register16.IY, 0x76, 0x1237, 0x55)] // BIT 6, (IY+d)
            [InlineData(Register16.IX, 0x78, 0x1237, 0x91)] // BIT 7, (IX+d)*
            [InlineData(Register16.IX, 0x79, 0x1237, 0x91)] // BIT 7, (IX+d)*
            [InlineData(Register16.IX, 0x7a, 0x1237, 0x91)] // BIT 7, (IX+d)*
            [InlineData(Register16.IX, 0x7b, 0x1237, 0x91)] // BIT 7, (IX+d)*
            [InlineData(Register16.IX, 0x7c, 0x2833, 0xb9)] // BIT 7, (IX+d)*
            [InlineData(Register16.IX, 0x7d, 0x2833, 0xb9)] // BIT 7, (IX+d)*
            [InlineData(Register16.IX, 0x7e, 0x2833, 0xb9)] // BIT 7, (IX+d)
            [InlineData(Register16.IX, 0x7f, 0x2833, 0xb9)] // BIT 7, (IX+d)*
            [InlineData(Register16.IY, 0x7e, 0x1237, 0x91)] // BIT 7, (IY+d)
            public void CbTableBit_CompletesInTwentyTStates_AndAdvancesPcAndR(
                Register16 index,
                byte opCode,
                ushort address,
                byte expectedFlags
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var ix = (ushort?)(index == Register16.IX ? (ushort)(address - 4) : null);
                var iy = (ushort?)(index == Register16.IY ? (ushort)(address - 4) : null);

                var data = new byte[] { 0xaa, 0xbb, 0xcc };
                var cpu = TestHelper.CreateCpu([prefix, 0xcb, 0x05, opCode], address, data, c =>
                {
                    c.State.SetRegister(index, (ushort)(address - 4));
                });

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                TestHelper.AssertMemory(cpu, address, data);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                    TestHelper.AssertMemory(cpu, address, data);
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy);
                    TestHelper.AssertMemory(cpu, address, data);
                }

                // 11～15 Tステート目：変位dを取得し、PCが進んで次のMemoryReadへ遷移
                for (var t = 11; t <= 15; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 5, pc: 0x0103, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0xa505);
                    TestHelper.AssertMemory(cpu, address, data);
                }

                // 16～19 Tステート目：オペコードの取得とアドレス計算が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 16; t <= 19; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 16, 4, pc: 0x0104, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: (ushort)(address + 1));
                    TestHelper.AssertMemory(cpu, address, data);
                }

                // 20 Tステート目：メモリの読み込みと演算が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0104, r: 0x02);
                TestHelper.AssertRegister(cpu, f: expectedFlags, ix: ix, iy: iy, wz: (ushort)(address + 1));
                TestHelper.AssertMemory(cpu, address, data);
            }

            public static TheoryData<Register16, byte, byte, byte, byte> CbTableBitIndirectIndexCases()
            {
                var data = new TheoryData<Register16, byte, byte, byte, byte>();

                foreach (var index in new[] { Register16.IX, Register16.IY })
                {
                    foreach (var opBase in new byte[] { 0x40, 0x48, 0x50, 0x58, 0x60, 0x68, 0x70, 0x78 })
                    {
                        for (byte r = 0; r <= 7; r++)
                        {
                            var opCode = opBase | r;

                            foreach (var v in new byte[] { 0x00, 0x01, 0x0f, 0x10, 0x7f, 0x80, 0xff })
                            {
                                foreach (var flags in new byte[] { 0x00, 0xff })
                                {
                                    data.Add(index, (byte)(opBase | 0x06), (byte)opCode, v, flags);
                                }
                            }
                        }
                    }
                }

                return data;
            }

            [Theory]
            [MemberData(nameof(CbTableBitIndirectIndexCases))]
            public void CbTableBitIndirectIndex_MatchesIndirectHl(
                Register16 index,
                byte opCode,
                byte opCodeIndex,
                byte initialValue,
                byte initialFlags
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);

                var hl = TestHelper.CreateCpu([0xcb, opCode], 0x1238, [initialValue], c =>
                {
                    c.State.HL = 0x1238;
                    c.State.WZ = 0x1238; // IX版とXYフラグを揃えるために初期化が必要
                    c.State.F = initialFlags;
                });
                var hlTicks = TestHelper.RunInstruction(hl, endPc: 0x0102);

                var ix = TestHelper.CreateCpu([prefix, 0xcb, 0x05, opCodeIndex], 0x1238, [initialValue], c =>
                {
                    c.State.SetRegister(index, 0x1233);
                    c.State.F = initialFlags;
                });
                var ixTicks = TestHelper.RunInstruction(ix, endPc: 0x0104);

                Assert.Equal(hlTicks + 8, ixTicks);
                Assert.Equal(hl.State.F, ix.State.F);
                Assert.Equal(0x1238, ix.State.WZ);
                Assert.Equal(hl.Memory.ReadByte(0x1238), ix.Memory.ReadByte(0x1238));
            }

            [Theory]
            [InlineData(Register16.IX, Register8.B, 0x80, 0xba)] // RES 0, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x81, 0xba)] // RES 0, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x82, 0xba)] // RES 0, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x83, 0xba)] // RES 0, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x84, 0xba)] // RES 0, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x85, 0xba)] // RES 0, (IX+d), L*
            [InlineData(Register16.IX, null, 0x86, 0xba)] // RES 0, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x87, 0xba)] // RES 0, (IX+d), A*
            [InlineData(Register16.IY, null, 0x86, 0xba)] // RES 0, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0x88, 0xb9)] // RES 1, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x89, 0xb9)] // RES 1, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x8a, 0xb9)] // RES 1, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x8b, 0xb9)] // RES 1, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x8c, 0xb9)] // RES 1, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x8d, 0xb9)] // RES 1, (IX+d), L*
            [InlineData(Register16.IX, null, 0x8e, 0xb9)] // RES 1, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x8f, 0xb9)] // RES 1, (IX+d), A*
            [InlineData(Register16.IY, null, 0x8e, 0xb9)] // RES 1, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0x90, 0xbb)] // RES 2, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x91, 0xbb)] // RES 2, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x92, 0xbb)] // RES 2, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x93, 0xbb)] // RES 2, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x94, 0xbb)] // RES 2, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x95, 0xbb)] // RES 2, (IX+d), L*
            [InlineData(Register16.IX, null, 0x96, 0xbb)] // RES 2, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x97, 0xbb)] // RES 2, (IX+d), A*
            [InlineData(Register16.IY, null, 0x96, 0xbb)] // RES 2, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0x98, 0xb3)] // RES 3, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0x99, 0xb3)] // RES 3, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0x9a, 0xb3)] // RES 3, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0x9b, 0xb3)] // RES 3, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0x9c, 0xb3)] // RES 3, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0x9d, 0xb3)] // RES 3, (IX+d), L*
            [InlineData(Register16.IX, null, 0x9e, 0xb3)] // RES 2, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0x9f, 0xb3)] // RES 2, (IX+d), A*
            [InlineData(Register16.IY, null, 0x9e, 0xb3)] // RES 2, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xa0, 0xab)] // RES 4, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xa1, 0xab)] // RES 4, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xa2, 0xab)] // RES 4, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xa3, 0xab)] // RES 4, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xa4, 0xab)] // RES 4, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xa5, 0xab)] // RES 4, (IX+d), L*
            [InlineData(Register16.IX, null, 0xa6, 0xab)] // RES 4, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xa7, 0xab)] // RES 4, (IX+d), A*
            [InlineData(Register16.IY, null, 0xa6, 0xab)] // RES 4, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xa8, 0x9b)] // RES 5, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xa9, 0x9b)] // RES 5, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xaa, 0x9b)] // RES 5, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xab, 0x9b)] // RES 5, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xac, 0x9b)] // RES 5, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xad, 0x9b)] // RES 5, (IX+d), L*
            [InlineData(Register16.IX, null, 0xae, 0x9b)] // RES 5, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xaf, 0x9b)] // RES 5, (IX+d), A*
            [InlineData(Register16.IY, null, 0xae, 0x9b)] // RES 5, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xb0, 0xbb)] // RES 6, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xb1, 0xbb)] // RES 6, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xb2, 0xbb)] // RES 6, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xb3, 0xbb)] // RES 6, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xb4, 0xbb)] // RES 6, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xb5, 0xbb)] // RES 6, (IX+d), L*
            [InlineData(Register16.IX, null, 0xb6, 0xbb)] // RES 6, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xb7, 0xbb)] // RES 6, (IX+d), A*
            [InlineData(Register16.IY, null, 0xb6, 0xbb)] // RES 6, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xb8, 0x3b)] // RES 7, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xb9, 0x3b)] // RES 7, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xba, 0x3b)] // RES 7, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xbb, 0x3b)] // RES 7, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xbc, 0x3b)] // RES 7, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xbd, 0x3b)] // RES 7, (IX+d), L*
            [InlineData(Register16.IX, null, 0xbe, 0x3b)] // RES 7, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xbf, 0x3b)] // RES 7, (IX+d), A*
            [InlineData(Register16.IY, null, 0xbe, 0x3b)] // RES 7, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xc0, 0xbb)] // SET 0, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xc1, 0xbb)] // SET 0, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xc2, 0xbb)] // SET 0, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xc3, 0xbb)] // SET 0, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xc4, 0xbb)] // SET 0, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xc5, 0xbb)] // SET 0, (IX+d), L*
            [InlineData(Register16.IX, null, 0xc6, 0xbb)] // SET 0, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xc7, 0xbb)] // SET 0, (IX+d), A*
            [InlineData(Register16.IY, null, 0xc6, 0xbb)] // SET 0, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xc8, 0xbb)] // SET 1, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xc9, 0xbb)] // SET 1, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xca, 0xbb)] // SET 1, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xcb, 0xbb)] // SET 1, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xcc, 0xbb)] // SET 1, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xcd, 0xbb)] // SET 1, (IX+d), L*
            [InlineData(Register16.IX, null, 0xce, 0xbb)] // SET 1, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xcf, 0xbb)] // SET 1, (IX+d), A*
            [InlineData(Register16.IY, null, 0xce, 0xbb)] // SET 1, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xd0, 0xbf)] // SET 2, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xd1, 0xbf)] // SET 2, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xd2, 0xbf)] // SET 2, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xd3, 0xbf)] // SET 2, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xd4, 0xbf)] // SET 2, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xd5, 0xbf)] // SET 2, (IX+d), L*
            [InlineData(Register16.IX, null, 0xd6, 0xbf)] // SET 2, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xd7, 0xbf)] // SET 2, (IX+d), A*
            [InlineData(Register16.IY, null, 0xd6, 0xbf)] // SET 2, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xd8, 0xbb)] // SET 3, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xd9, 0xbb)] // SET 3, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xda, 0xbb)] // SET 3, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xdb, 0xbb)] // SET 3, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xdc, 0xbb)] // SET 3, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xdd, 0xbb)] // SET 3, (IX+d), L*
            [InlineData(Register16.IX, null, 0xde, 0xbb)] // SET 2, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xdf, 0xbb)] // SET 2, (IX+d), A*
            [InlineData(Register16.IY, null, 0xde, 0xbb)] // SET 2, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xe0, 0xbb)] // SET 4, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xe1, 0xbb)] // SET 4, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xe2, 0xbb)] // SET 4, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xe3, 0xbb)] // SET 4, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xe4, 0xbb)] // SET 4, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xe5, 0xbb)] // SET 4, (IX+d), L*
            [InlineData(Register16.IX, null, 0xe6, 0xbb)] // SET 4, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xe7, 0xbb)] // SET 4, (IX+d), A*
            [InlineData(Register16.IY, null, 0xe6, 0xbb)] // SET 4, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xe8, 0xbb)] // SET 5, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xe9, 0xbb)] // SET 5, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xea, 0xbb)] // SET 5, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xeb, 0xbb)] // SET 5, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xec, 0xbb)] // SET 5, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xed, 0xbb)] // SET 5, (IX+d), L*
            [InlineData(Register16.IX, null, 0xee, 0xbb)] // SET 5, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xef, 0xbb)] // SET 5, (IX+d), A*
            [InlineData(Register16.IY, null, 0xee, 0xbb)] // SET 5, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xf0, 0xfb)] // SET 6, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xf1, 0xfb)] // SET 6, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xf2, 0xfb)] // SET 6, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xf3, 0xfb)] // SET 6, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xf4, 0xfb)] // SET 6, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xf5, 0xfb)] // SET 6, (IX+d), L*
            [InlineData(Register16.IX, null, 0xf6, 0xfb)] // SET 6, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xf7, 0xfb)] // SET 6, (IX+d), A*
            [InlineData(Register16.IY, null, 0xf6, 0xfb)] // SET 6, (IY+d)
            [InlineData(Register16.IX, Register8.B, 0xf8, 0xbb)] // SET 7, (IX+d), B*
            [InlineData(Register16.IX, Register8.C, 0xf9, 0xbb)] // SET 7, (IX+d), C*
            [InlineData(Register16.IX, Register8.D, 0xfa, 0xbb)] // SET 7, (IX+d), D*
            [InlineData(Register16.IX, Register8.E, 0xfb, 0xbb)] // SET 7, (IX+d), E*
            [InlineData(Register16.IX, Register8.H, 0xfc, 0xbb)] // SET 7, (IX+d), H*
            [InlineData(Register16.IX, Register8.L, 0xfd, 0xbb)] // SET 7, (IX+d), L*
            [InlineData(Register16.IX, null, 0xfe, 0xbb)] // SET 7, (IX+d)
            [InlineData(Register16.IX, Register8.A, 0xff, 0xbb)] // SET 7, (IX+d), A*
            [InlineData(Register16.IY, null, 0xfe, 0xbb)] // SET 7, (IY+d)
            public void CbTableSetReset_CompletesInTwentyThreeTStates_AndAdvancesPcAndR(
                Register16 index,
                Register8? register,
                byte opCode,
                byte expectedValue
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);
                var ix = (ushort?)(index == Register16.IX ? 0x1233 : null);
                var iy = (ushort?)(index == Register16.IY ? 0x1233 : null);

                var data = new byte[] { 0xaa, 0xbb, 0xcc };
                var cpu = TestHelper.CreateCpu([prefix, 0xcb, 0x05, opCode], 0x1237, data, c =>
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

                // 16～19 Tステート目：オペコードの取得とアドレス計算が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 16; t <= 19; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 16, 4, pc: 0x0104, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0x1238);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 20～22 Tステート目：メモリの読み込みが完了し、MemoryWriteへ遷移
                for (var t = 20; t <= 22; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 20, 3, pc: 0x0104, r: 0x02);
                    TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0x1238);
                    TestHelper.AssertMemory(cpu, 0x1237, data);
                }

                // 23 Tステート目：演算とメモリ書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0104, r: 0x02);
                TestHelper.AssertRegister(cpu, ix: ix, iy: iy, wz: 0x1238,
                    assignList: register is { } r ? [(r, expectedValue)] : null);
                Assert.Equal(0xaa, cpu.Memory.ReadByte(0x1237));
                Assert.Equal(expectedValue, cpu.Memory.ReadByte(0x1238));
                Assert.Equal(0xcc, cpu.Memory.ReadByte(0x1239));
            }

            public static TheoryData<Register16, byte, byte, byte> CbTableSetResetIndirectIndexCases()
            {
                var data = new TheoryData<Register16, byte, byte, byte>();

                foreach (var index in new[] { Register16.IX, Register16.IY })
                {
                    foreach (var opBase in new byte[]
                    {
                        0x80, 0x88, 0x90, 0x98, 0xa0, 0xa8, 0xb0, 0xb8,
                        0xc0, 0xc8, 0xd0, 0xd8, 0xe0, 0xe8, 0xf0, 0xf8,
                    })
                    {
                        for (byte r = 0; r <= 7; r++)
                        {
                            var opCode = opBase | r;

                            foreach (var v in new byte[] { 0x00, 0x01, 0x0f, 0x10, 0x7f, 0x80, 0xff })
                            {
                                data.Add(index, (byte)(opBase | 0x06), (byte)opCode, v);
                            }
                        }
                    }
                }

                return data;
            }

            [Theory]
            [MemberData(nameof(CbTableSetResetIndirectIndexCases))]
            public void CbTableSetResetIndirectIndex_MatchesIndirectHl(
                Register16 index,
                byte opCode,
                byte opCodeIndex,
                byte initialValue
            )
            {
                var prefix = (byte)(index == Register16.IX ? 0xdd : 0xfd);

                var hl = TestHelper.CreateCpu([0xcb, opCode], 0x1238, [initialValue], c =>
                {
                    c.State.HL = 0x1238;
                });
                var hlTicks = TestHelper.RunInstruction(hl, endPc: 0x0102);

                var ix = TestHelper.CreateCpu([prefix, 0xcb, 0x05, opCodeIndex], 0x1238, [initialValue], c =>
                {
                    c.State.SetRegister(index, 0x1233);
                });
                var ixTicks = TestHelper.RunInstruction(ix, endPc: 0x0104);

                Assert.Equal(hlTicks + 8, ixTicks);
                Assert.Equal(0x1238, ix.State.WZ);
                Assert.Equal(hl.Memory.ReadByte(0x1238), ix.Memory.ReadByte(0x1238));
            }
        }
    }
}
