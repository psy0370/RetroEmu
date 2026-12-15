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

            public static TheoryData<byte, byte, CallKind> CallCases =>
                new()
                {
                    { 0xcd, 0x00, CallKind.Always }, // CALL nn
                    { 0xcd, 0xff, CallKind.Always },
                    { 0xc4, 0x00, CallKind.Taken }, // CALL NZ, nn
                    { 0xc4, 0x40, CallKind.NotTaken },
                    { 0xcc, 0x00, CallKind.NotTaken }, // CALL Z, nn
                    { 0xcc, 0x40, CallKind.Taken },
                    { 0xd4, 0x00, CallKind.Taken }, // CALL NC, nn
                    { 0xd4, 0x01, CallKind.NotTaken },
                    { 0xdc, 0x00, CallKind.NotTaken }, // CALL C, nn
                    { 0xdc, 0x01, CallKind.Taken },
                    { 0xe4, 0x00, CallKind.Taken }, // CALL PO, nn
                    { 0xe4, 0x04, CallKind.NotTaken },
                    { 0xec, 0x00, CallKind.NotTaken }, // CALL PE, nn
                    { 0xec, 0x04, CallKind.Taken },
                    { 0xf4, 0x00, CallKind.Taken }, // CALL P, nn
                    { 0xf4, 0x80, CallKind.NotTaken },
                    { 0xfc, 0x00, CallKind.NotTaken }, // CALL N, nn
                    { 0xfc, 0x80, CallKind.Taken },
                };

            [Theory]
            [MemberData(nameof(CallCases))]
            public void Call_CompletesInTenOrSeventeenTStates_AndAdvancesPcAndR(
                byte opCode,
                byte flags,
                CallKind callKind
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x12fe, opCode, 0x34, 0x12);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.F = flags;
                cpu.State.SP = 0xfffe;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();
                cpu.State.PC = 0x12fe;

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x12fe, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x12fe, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - t, cpu.State.RemainingTStates);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x12ff, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                    Assert.Equal(t - 4, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 4), cpu.State.RemainingTStates);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                if (callKind == CallKind.Always)
                {
                    // 7～10 Tステート目：下位レジスタの取得が完了し、PCが進んで次のMemoryReadへ遷移
                    for (var t = 7; t <= 10; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x1300, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                        Assert.Equal(t - 7, cpu.State.ElapsedTStates);
                        Assert.Equal(4, cpu.State.RequiredTStates);
                        Assert.Equal(4 - (t - 7), cpu.State.RemainingTStates);
                        Assert.Equal(flags, cpu.State.F);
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
                        cpu.Tick();

                        Assert.Equal(0x1300, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                        Assert.Equal(t - 7, cpu.State.ElapsedTStates);
                        Assert.Equal(3, cpu.State.RequiredTStates);
                        Assert.Equal(3 - (t - 7), cpu.State.RemainingTStates);
                        Assert.Equal(flags, cpu.State.F);
                        Assert.Equal(0xfffe, cpu.State.SP);
                        Assert.Equal(0xa5, cpu.State.W);
                        Assert.Equal(0x34, cpu.State.Z);
                    }

                    if (callKind == CallKind.Taken)
                    {
                        // 10 Tステート目：PCが進んでInternalへ遷移
                        cpu.Tick();

                        Assert.Equal(0x1301, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.Internal, cpu.State.MachineCycle);
                        Assert.Equal(0, cpu.State.ElapsedTStates);
                        Assert.Equal(1, cpu.State.RequiredTStates);
                        Assert.Equal(1, cpu.State.RemainingTStates);
                        Assert.Equal(flags, cpu.State.F);
                        Assert.Equal(0xfffe, cpu.State.SP);
                        Assert.Equal(0x1234, cpu.State.WZ);
                    }
                    else
                    {
                        // 10 Tステート目：条件不成立で、PCが進んで次のOpCodeFetchへ遷移
                        cpu.Tick();

                        Assert.Equal(0x1301, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                        Assert.Equal(0, cpu.State.ElapsedTStates);
                        Assert.Equal(4, cpu.State.RequiredTStates);
                        Assert.Equal(4, cpu.State.RemainingTStates);
                        Assert.Equal(flags, cpu.State.F);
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
                        cpu.Tick();

                        Assert.Equal(0x1301, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.MemoryWrite, cpu.State.MachineCycle);
                        Assert.Equal(t - 11, cpu.State.ElapsedTStates);
                        Assert.Equal(3, cpu.State.RequiredTStates);
                        Assert.Equal(3 - (t - 11), cpu.State.RemainingTStates);
                        Assert.Equal(flags, cpu.State.F);
                        Assert.Equal(0xfffd, cpu.State.SP);
                        Assert.Equal(0x1234, cpu.State.WZ);
                    }

                    // 14～16 Tステート目：上位レジスタのメモリ書き込みとSPのデクリメントが完了し、次のMemoryWriteへ遷移
                    for (var t = 14; t <= 16; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x1301, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.MemoryWrite, cpu.State.MachineCycle);
                        Assert.Equal(t - 14, cpu.State.ElapsedTStates);
                        Assert.Equal(3, cpu.State.RequiredTStates);
                        Assert.Equal(3 - (t - 14), cpu.State.RemainingTStates);
                        Assert.Equal(flags, cpu.State.F);
                        Assert.Equal(0xfffc, cpu.State.SP);
                        Assert.Equal(0x1234, cpu.State.WZ);
                        Assert.Equal(0x13, bus.ReadByte(0xfffd));
                    }

                    // 17 Tステート目：下位レジスタのメモリ書き込みとPCの代入が完了し、次のOpCodeFetchへ遷移
                    cpu.Tick();

                    Assert.Equal(0x1234, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(0, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4, cpu.State.RemainingTStates);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xfffc, cpu.State.SP);
                    Assert.Equal(0x1234, cpu.State.WZ);
                    Assert.Equal(0x13, bus.ReadByte(0xfffd));
                    Assert.Equal(0x01, bus.ReadByte(0xfffc));
                }
            }

            public static TheoryData<byte, byte, CallKind> ReturnCases =>
                new()
                {
                    { 0xc9, 0x00, CallKind.Always }, // RET
                    { 0xc9, 0xff, CallKind.Always },
                    { 0xc0, 0x00, CallKind.Taken }, // RET NZ
                    { 0xc0, 0x40, CallKind.NotTaken },
                    { 0xc8, 0x00, CallKind.NotTaken }, // RET Z
                    { 0xc8, 0x40, CallKind.Taken },
                    { 0xd0, 0x00, CallKind.Taken }, // RET NC
                    { 0xd0, 0x01, CallKind.NotTaken },
                    { 0xd8, 0x00, CallKind.NotTaken }, // RET C
                    { 0xd8, 0x01, CallKind.Taken },
                    { 0xe0, 0x00, CallKind.Taken }, // RET PO
                    { 0xe0, 0x04, CallKind.NotTaken },
                    { 0xe8, 0x00, CallKind.NotTaken }, // RET PE
                    { 0xe8, 0x04, CallKind.Taken },
                    { 0xf0, 0x00, CallKind.Taken }, // RET P
                    { 0xf0, 0x80, CallKind.NotTaken },
                    { 0xf8, 0x00, CallKind.NotTaken }, // RET N
                    { 0xf8, 0x80, CallKind.Taken },
                };

            [Theory]
            [MemberData(nameof(ReturnCases))]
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
                cpu.State.F = flags;
                cpu.State.SP = 0xfffc;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();
                cpu.State.PC = 0x12fe;

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x12fe, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xfffc, cpu.State.SP);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x12fe, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - t, cpu.State.RemainingTStates);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xfffc, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }
                if (callKind == CallKind.Always)
                {
                    // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                    for (var t = 4; t <= 6; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x12ff, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                        Assert.Equal(t - 4, cpu.State.ElapsedTStates);
                        Assert.Equal(3, cpu.State.RequiredTStates);
                        Assert.Equal(3 - (t - 4), cpu.State.RemainingTStates);
                        Assert.Equal(flags, cpu.State.F);
                        Assert.Equal(0xfffc, cpu.State.SP);
                        Assert.Equal(0xa5a5, cpu.State.WZ);
                    }

                    // 7～9 Tステート目：下位レジスタの代入とSPのインクリメントが完了し、次のMemoryReadへ遷移
                    for (var t = 7; t <= 9; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x12ff, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                        Assert.Equal(t - 7, cpu.State.ElapsedTStates);
                        Assert.Equal(3, cpu.State.RequiredTStates);
                        Assert.Equal(3 - (t - 7), cpu.State.RemainingTStates);
                        Assert.Equal(flags, cpu.State.F);
                        Assert.Equal(0xfffd, cpu.State.SP);
                        Assert.Equal(0xa5, cpu.State.W);
                        Assert.Equal(0x76, cpu.State.Z);
                    }

                    // 10 Tステート目：上位レジスタの代入とSPのインクリメントとPCの代入が完了し、次のOpCodeFetchへ遷移
                    cpu.Tick();

                    Assert.Equal(0x9876, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(0, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4, cpu.State.RemainingTStates);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.Equal(0x9876, cpu.State.WZ);
                }
                else
                {
                    // 4 Tステート目：PCが進んで必要Tステート数が延長される
                    cpu.Tick();

                    Assert.Equal(0x12ff, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(4, cpu.State.ElapsedTStates);
                    Assert.Equal(5, cpu.State.RequiredTStates);
                    Assert.Equal(1, cpu.State.RemainingTStates);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xfffc, cpu.State.SP);
                    Assert.Equal(0xa5a5, cpu.State.WZ);

                    if (callKind == CallKind.Taken)
                    {
                        // 5～7 Tステート目：PCが進んでMemoryReadへ遷移
                        for (var t = 5; t <= 7; t++)
                        {
                            cpu.Tick();

                            Assert.Equal(0x12ff, cpu.State.PC);
                            Assert.Equal(0x01, cpu.State.R);
                            Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                            Assert.Equal(t - 5, cpu.State.ElapsedTStates);
                            Assert.Equal(3, cpu.State.RequiredTStates);
                            Assert.Equal(3 - (t - 5), cpu.State.RemainingTStates);
                            Assert.Equal(flags, cpu.State.F);
                            Assert.Equal(0xfffc, cpu.State.SP);
                            Assert.Equal(0xa5a5, cpu.State.WZ);
                        }

                        // 8～10 Tステート目：下位レジスタの代入とSPのインクリメントが完了し、次のMemoryReadへ遷移
                        for (var t = 8; t <= 10; t++)
                        {
                            cpu.Tick();

                            Assert.Equal(0x12ff, cpu.State.PC);
                            Assert.Equal(0x01, cpu.State.R);
                            Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                            Assert.Equal(t - 8, cpu.State.ElapsedTStates);
                            Assert.Equal(3, cpu.State.RequiredTStates);
                            Assert.Equal(3 - (t - 8), cpu.State.RemainingTStates);
                            Assert.Equal(flags, cpu.State.F);
                            Assert.Equal(0xfffd, cpu.State.SP);
                            Assert.Equal(0xa5, cpu.State.W);
                            Assert.Equal(0x76, cpu.State.Z);
                        }

                        // 11 Tステート目：上位レジスタの代入とSPのインクリメントとPCの代入が完了し、次のOpCodeFetchへ遷移
                        cpu.Tick();

                        Assert.Equal(0x9876, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                        Assert.Equal(0, cpu.State.ElapsedTStates);
                        Assert.Equal(4, cpu.State.RequiredTStates);
                        Assert.Equal(4, cpu.State.RemainingTStates);
                        Assert.Equal(flags, cpu.State.F);
                        Assert.Equal(0xfffe, cpu.State.SP);
                        Assert.Equal(0x9876, cpu.State.WZ);
                    }
                    else
                    {
                        // 5 Tステート目：条件不成立で、次のOpCodeFetchへ遷移
                        cpu.Tick();

                        Assert.Equal(0x12ff, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                        Assert.Equal(0, cpu.State.ElapsedTStates);
                        Assert.Equal(4, cpu.State.RequiredTStates);
                        Assert.Equal(4, cpu.State.RemainingTStates);
                        Assert.Equal(flags, cpu.State.F);
                        Assert.Equal(0xfffc, cpu.State.SP);
                        Assert.Equal(0xa5a5, cpu.State.WZ);
                    }
                }
            }

            public static TheoryData<byte, ushort> RestartCases =>
                new()
                {
                    { 0xc7, 0x0000 }, // RST 00H
                    { 0xcf, 0x0008 }, // RST 08H
                    { 0xd7, 0x0010 }, // RST 10H
                    { 0xdf, 0x0018 }, // RST 18H
                    { 0xe7, 0x0020 }, // RST 20H
                    { 0xef, 0x0028 }, // RST 28H
                    { 0xf7, 0x0030 }, // RST 30H
                    { 0xff, 0x0038 }, // RST 38H
                };

            [Theory]
            [MemberData(nameof(RestartCases))]
            public void Restart_CompletesInElevenTStates_AndAdvancesPcAndR(
                byte opCode,
                ushort address
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x12fe, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.SP = 0xfffe;
                cpu.Reset();
                cpu.State.PC = 0x12fe;

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x12fe, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.Equal(0x00, bus.ReadByte(0xfffd));
                Assert.Equal(0x00, bus.ReadByte(0xfffc));

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x12fe, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - t, cpu.State.RemainingTStates);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.Equal(0x00, bus.ReadByte(0xfffd));
                    Assert.Equal(0x00, bus.ReadByte(0xfffc));
                }

                // 4 Tステート目：PCが進んで必要Tステート数が延長される
                cpu.Tick();

                Assert.Equal(0x12ff, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(4, cpu.State.ElapsedTStates);
                Assert.Equal(5, cpu.State.RequiredTStates);
                Assert.Equal(1, cpu.State.RemainingTStates);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.Equal(0x00, bus.ReadByte(0xfffd));
                Assert.Equal(0x00, bus.ReadByte(0xfffc));

                // 5～7 Tステート目：SPのデクリメントが完了し、MemoryWriteへ遷移
                for (var t = 5; t <= 7; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x12ff, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryWrite, cpu.State.MachineCycle);
                    Assert.Equal(t - 5, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 5), cpu.State.RemainingTStates);
                    Assert.Equal(0xfffd, cpu.State.SP);
                    Assert.Equal(0x00, bus.ReadByte(0xfffd));
                    Assert.Equal(0x00, bus.ReadByte(0xfffc));
                }

                // 8～10 Tステート目：上位レジスタのメモリ書き込みとSPのデクリメントが完了し、次のMemoryWriteへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x12ff, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryWrite, cpu.State.MachineCycle);
                    Assert.Equal(t - 8, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 8), cpu.State.RemainingTStates);
                    Assert.Equal(0xfffc, cpu.State.SP);
                    Assert.Equal(0x12, bus.ReadByte(0xfffd));
                    Assert.Equal(0x00, bus.ReadByte(0xfffc));
                }

                // 11 Tステート目：下位レジスタのメモリ書き込みが完了し、次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(address, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(0xfffc, cpu.State.SP);
                Assert.Equal(0x12, bus.ReadByte(0xfffd));
                Assert.Equal(0xff, bus.ReadByte(0xfffc));
            }
        }
    }
}
