using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_CallReturn_Tests
        {
            public enum CallKind
            {
                Always,
                Taken,
                NotTaken,
            }

            [Theory]
            [InlineData(0xc4, 0x00, CallKind.Taken)] // CALL NZ, nn
            [InlineData(0xc4, 0x40, CallKind.NotTaken)]
            [InlineData(0xcc, 0x00, CallKind.NotTaken)] // CALL Z, nn
            [InlineData(0xcc, 0x40, CallKind.Taken)]
            [InlineData(0xcd, 0x00, CallKind.Always)] // CALL nn
            [InlineData(0xcd, 0xff, CallKind.Always)]
            [InlineData(0xd4, 0x00, CallKind.Taken)] // CALL NC, nn
            [InlineData(0xd4, 0x01, CallKind.NotTaken)]
            [InlineData(0xdc, 0x00, CallKind.NotTaken)] // CALL C, nn
            [InlineData(0xdc, 0x01, CallKind.Taken)]
            [InlineData(0xe4, 0x00, CallKind.Taken)] // CALL PO, nn
            [InlineData(0xe4, 0x04, CallKind.NotTaken)]
            [InlineData(0xec, 0x00, CallKind.NotTaken)] // CALL PE, nn
            [InlineData(0xec, 0x04, CallKind.Taken)]
            [InlineData(0xf4, 0x00, CallKind.Taken)] // CALL P, nn
            [InlineData(0xf4, 0x80, CallKind.NotTaken)]
            [InlineData(0xfc, 0x00, CallKind.NotTaken)] // CALL N, nn
            [InlineData(0xfc, 0x80, CallKind.Taken)]
            public void Call_CompletesInTenOrSeventeenTStates_AndAdvancesPcAndR(
                byte opCode,
                byte flags,
                CallKind callKind
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x12fe, opCode, 0x34, 0x12);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.F = flags;
                cpu.State.SP = 0xfffe;
                cpu.State.WZ = 0xa5a5;
                cpu.State.PC = 0x12fe;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x12fe, r: 0x00);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x12fe, r: 0x01);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x12ff, r: 0x01);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                if (callKind == CallKind.Always)
                {
                    // 7～10 Tステート目：下位レジスタの取得が完了し、PCが進んで次のMemoryReadへ遷移
                    for (var t = 7; t <= 10; t++)
                    {
                        TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 4, pc: 0x1300, r: 0x01);
                        Assert.Equal(0xfffe, cpu.State.SP);
                        Assert.Equal(0xa5, cpu.State.W);
                        Assert.Equal(0x34, cpu.State.Z);
                    }
                }
                else
                {
                    // 7～9 Tステート目：下位レジスタの取得が完了し、PCが進んで次のMemoryReadへ遷移
                    for (var t = 7; t <= 9; t++)
                    {
                        TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 3, pc: 0x1300, r: 0x01);
                        Assert.Equal(0xfffe, cpu.State.SP);
                        Assert.Equal(0xa5, cpu.State.W);
                        Assert.Equal(0x34, cpu.State.Z);
                    }

                    if (callKind == CallKind.Taken)
                    {
                        // 10 Tステート目：PCが進んでInternalへ遷移
                        TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, 0, 1, pc: 0x1301, r: 0x01);
                        Assert.Equal(0xfffe, cpu.State.SP);
                        Assert.Equal(0x1234, cpu.State.WZ);
                    }
                    else
                    {
                        // 10 Tステート目：条件不成立で、PCが進んで次のOpCodeFetchへ遷移
                        TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x1301, r: 0x01);
                        Assert.Equal(0xfffe, cpu.State.SP);
                        Assert.Equal(0x1234, cpu.State.WZ);
                        Assert.Equal(0x00, bus.ReadByte(0xfffd));
                        Assert.Equal(0x00, bus.ReadByte(0xfffc));
                    }
                }

                if (callKind != CallKind.NotTaken)
                {
                    // 11～13 Tステート目：上位レジスタの取得とSPのデクリメントが完了し、PCが進んでMemoryWriteへ遷移
                    for (var t = 11; t <= 13; t++)
                    {
                        TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 11, 3, pc: 0x1301, r: 0x01);
                        Assert.Equal(0xfffd, cpu.State.SP);
                        Assert.Equal(0x1234, cpu.State.WZ);
                    }

                    // 14～16 Tステート目：上位レジスタのメモリ書き込みとSPのデクリメントが完了し、次のMemoryWriteへ遷移
                    for (var t = 14; t <= 16; t++)
                    {
                        TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 14, 3, pc: 0x1301, r: 0x01);
                        Assert.Equal(0xfffc, cpu.State.SP);
                        Assert.Equal(0x1234, cpu.State.WZ);
                        Assert.Equal(0x13, bus.ReadByte(0xfffd));
                    }

                    // 17 Tステート目：下位レジスタのメモリ書き込みとPCの代入が完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x1234, r: 0x01);
                    Assert.Equal(0xfffc, cpu.State.SP);
                    Assert.Equal(0x1234, cpu.State.WZ);
                    Assert.Equal(0x13, bus.ReadByte(0xfffd));
                    Assert.Equal(0x01, bus.ReadByte(0xfffc));
                }
            }

            [Theory]
            [InlineData(0xc0, 0x00, CallKind.Taken)] // RET NZ
            [InlineData(0xc0, 0x40, CallKind.NotTaken)]
            [InlineData(0xc8, 0x00, CallKind.NotTaken)] // RET Z
            [InlineData(0xc8, 0x40, CallKind.Taken)]
            [InlineData(0xc9, 0x00, CallKind.Always)] // RET
            [InlineData(0xc9, 0xff, CallKind.Always)]
            [InlineData(0xd0, 0x00, CallKind.Taken)] // RET NC
            [InlineData(0xd0, 0x01, CallKind.NotTaken)]
            [InlineData(0xd8, 0x00, CallKind.NotTaken)] // RET C
            [InlineData(0xd8, 0x01, CallKind.Taken)]
            [InlineData(0xe0, 0x00, CallKind.Taken)] // RET PO
            [InlineData(0xe0, 0x04, CallKind.NotTaken)]
            [InlineData(0xe8, 0x00, CallKind.NotTaken)] // RET PE
            [InlineData(0xe8, 0x04, CallKind.Taken)]
            [InlineData(0xf0, 0x00, CallKind.Taken)] // RET P
            [InlineData(0xf0, 0x80, CallKind.NotTaken)]
            [InlineData(0xf8, 0x00, CallKind.NotTaken)] // RET N
            [InlineData(0xf8, 0x80, CallKind.Taken)]
            public void Return_CompletesInFiveOrTenOrElevenTStates_AndAdvancesPcAndR(
                byte opCode,
                byte flags,
                CallKind callKind
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x12fe, opCode);
                bus.LoadAt(0xfffc, 0x76, 0x98);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.F = flags;
                cpu.State.PC = 0x12fe;
                cpu.State.SP = 0xfffc;
                cpu.State.WZ = 0xa5a5;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x12fe, r: 0x00);
                Assert.Equal(0xfffc, cpu.State.SP);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x12fe, r: 0x01);
                    Assert.Equal(0xfffc, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }
                if (callKind == CallKind.Always)
                {
                    // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                    for (var t = 4; t <= 6; t++)
                    {
                        TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x12ff, r: 0x01);
                        Assert.Equal(0xfffc, cpu.State.SP);
                        Assert.Equal(0xa5a5, cpu.State.WZ);
                    }

                    // 7～9 Tステート目：下位レジスタの代入とSPのインクリメントが完了し、次のMemoryReadへ遷移
                    for (var t = 7; t <= 9; t++)
                    {
                        TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 3, pc: 0x12ff, r: 0x01);
                        Assert.Equal(0xfffd, cpu.State.SP);
                        Assert.Equal(0xa5, cpu.State.W);
                        Assert.Equal(0x76, cpu.State.Z);
                    }

                    // 10 Tステート目：上位レジスタの代入とSPのインクリメントとPCの代入が完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x9876, r: 0x01);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.Equal(0x9876, cpu.State.WZ);
                }
                else
                {
                    // 4 Tステート目：PCが進んで必要Tステート数が延長される
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x12ff, r: 0x01);
                    Assert.Equal(0xfffc, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);

                    if (callKind == CallKind.Taken)
                    {
                        // 5～7 Tステート目：PCが進んでMemoryReadへ遷移
                        for (var t = 5; t <= 7; t++)
                        {
                            TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 5, 3, pc: 0x12ff, r: 0x01);
                            Assert.Equal(0xfffc, cpu.State.SP);
                            Assert.Equal(0xa5a5, cpu.State.WZ);
                        }

                        // 8～10 Tステート目：下位レジスタの代入とSPのインクリメントが完了し、次のMemoryReadへ遷移
                        for (var t = 8; t <= 10; t++)
                        {
                            TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x12ff, r: 0x01);
                            Assert.Equal(0xfffd, cpu.State.SP);
                            Assert.Equal(0xa5, cpu.State.W);
                            Assert.Equal(0x76, cpu.State.Z);
                        }

                        // 11 Tステート目：上位レジスタの代入とSPのインクリメントとPCの代入が完了し、次のOpCodeFetchへ遷移
                        TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x9876, r: 0x01);
                        Assert.Equal(0xfffe, cpu.State.SP);
                        Assert.Equal(0x9876, cpu.State.WZ);
                    }
                    else
                    {
                        // 5 Tステート目：条件不成立で、次のOpCodeFetchへ遷移
                        TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x12ff, r: 0x01);
                        Assert.Equal(0xfffc, cpu.State.SP);
                        Assert.Equal(0xa5a5, cpu.State.WZ);
                    }
                }
            }

            [Theory]
            [InlineData(0xc7, 0x0000)] // RST 00H
            [InlineData(0xcf, 0x0008)] // RST 08H
            [InlineData(0xd7, 0x0010)] // RST 10H
            [InlineData(0xdf, 0x0018)] // RST 18H
            [InlineData(0xe7, 0x0020)] // RST 20H
            [InlineData(0xef, 0x0028)] // RST 28H
            [InlineData(0xf7, 0x0030)] // RST 30H
            [InlineData(0xff, 0x0038)] // RST 38H
            public void Restart_CompletesInElevenTStates_AndAdvancesPcAndR(byte opCode, ushort address)
            {
                var bus = new TestBus();
                bus.LoadAt(0x12fe, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.PC = 0x12fe;
                cpu.State.SP = 0xfffe;
                cpu.State.WZ = 0xa5a5;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x12fe, r: 0x00);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.Equal(0xa5a5, cpu.State.WZ);
                Assert.Equal(0x00, bus.ReadByte(0xfffd));
                Assert.Equal(0x00, bus.ReadByte(0xfffc));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x12fe, r: 0x01);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0x00, bus.ReadByte(0xfffd));
                    Assert.Equal(0x00, bus.ReadByte(0xfffc));
                }

                // 4 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x12ff, r: 0x01);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.Equal(0xa5a5, cpu.State.WZ);
                Assert.Equal(0x00, bus.ReadByte(0xfffd));
                Assert.Equal(0x00, bus.ReadByte(0xfffc));

                // 5～7 Tステート目：SPのデクリメントが完了し、MemoryWriteへ遷移
                for (var t = 5; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 5, 3, pc: 0x12ff, r: 0x01);
                    Assert.Equal(0xfffd, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0x00, bus.ReadByte(0xfffd));
                    Assert.Equal(0x00, bus.ReadByte(0xfffc));
                }

                // 8～10 Tステート目：上位レジスタのメモリ書き込みとSPのデクリメントが完了し、次のMemoryWriteへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 8, 3, pc: 0x12ff, r: 0x01);
                    Assert.Equal(0xfffc, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(0x12, bus.ReadByte(0xfffd));
                    Assert.Equal(0x00, bus.ReadByte(0xfffc));
                }

                // 11 Tステート目：下位レジスタのメモリ書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: address, r: 0x01);
                Assert.Equal(0xfffc, cpu.State.SP);
                Assert.Equal(address, cpu.State.WZ);
                Assert.Equal(0x12, bus.ReadByte(0xfffd));
                Assert.Equal(0xff, bus.ReadByte(0xfffc));
            }

            [Theory]
            [InlineData(0x4d, false, false, true)] // RETI
            [InlineData(0x4d, false, true, true)] // RETI
            [InlineData(0x4d, true, false, true)] // RETI
            [InlineData(0x4d, true, true, true)] // RETI
            [InlineData(0x45, false, false, false)] // RETN
            [InlineData(0x45, false, true, false)] // RETN
            [InlineData(0x45, true, false, false)] // RETN
            [InlineData(0x45, true, true, false)] // RETN
            [InlineData(0x55, true, true, false)] // RETN*
            [InlineData(0x5d, true, true, false)] // RETN*
            [InlineData(0x65, true, true, false)] // RETN*
            [InlineData(0x6d, true, true, false)] // RETN*
            [InlineData(0x75, true, true, false)] // RETN*
            [InlineData(0x7d, true, true, false)] // RETN*
            public void ReturnInterrupt_CompletesInFourteenTStates_AndAdvancesPcAndR(
                byte opCode,
                bool iff1,
                bool iff2,
                bool shouldNotify
            )
            {
                var notifyCount = 0;

                var bus = new TestBus();
                bus.LoadAt(0x12fe, 0xed, opCode);
                bus.LoadAt(0xfffc, 0x76, 0x98);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.OnReti += () => notifyCount++;
                cpu.State.PC = 0x12fe;
                cpu.State.SP = 0xfffc;
                cpu.State.WZ = 0xa5a5;
                cpu.State.IFF1 = iff1;
                cpu.State.IFF2 = iff2;

                // EDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x12ff, r: 0x01);
                Assert.Equal(0xfffc, cpu.State.SP);
                Assert.Equal(0xa5a5, cpu.State.WZ);
                Assert.Equal(iff1, cpu.State.IFF1);
                Assert.Equal(iff2, cpu.State.IFF2);
                Assert.Equal(0, notifyCount);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x12ff, r: 0x02);
                    Assert.Equal(0xfffc, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(iff1, cpu.State.IFF1);
                    Assert.Equal(iff2, cpu.State.IFF2);
                    Assert.Equal(0, notifyCount);
                }

                // 8～10 Tステート目：OnRetiが発火し、PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x1300, r: 0x02);
                    Assert.Equal(0xfffc, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                    Assert.Equal(iff2, cpu.State.IFF1);
                    Assert.Equal(iff2, cpu.State.IFF2);
                    Assert.Equal(shouldNotify ? 1 : 0, notifyCount);
                }

                // 11～13 Tステート目：下位レジスタの代入とSPのインクリメントが完了し、次のMemoryReadへ遷移
                for (var t = 11; t <= 13; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 3, pc: 0x1300, r: 0x02);
                    Assert.Equal(0xfffd, cpu.State.SP);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal(0x76, cpu.State.Z);
                    Assert.Equal(iff2, cpu.State.IFF1);
                    Assert.Equal(iff2, cpu.State.IFF2);
                    Assert.Equal(shouldNotify ? 1 : 0, notifyCount);
                }

                // 14 Tステート目：上位レジスタの代入とSPのインクリメントとPCの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x9876, r: 0x02);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.Equal(0x9876, cpu.State.WZ);
                Assert.Equal(iff2, cpu.State.IFF1);
                Assert.Equal(iff2, cpu.State.IFF2);
                Assert.Equal(shouldNotify ? 1 : 0, notifyCount);
            }
        }
    }
}
