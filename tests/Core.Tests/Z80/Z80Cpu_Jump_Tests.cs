using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Jump_Tests
        {
            public enum JumpKind
            {
                Always,
                Taken,
                NotTaken,
            }

            public static TheoryData<byte, ushort, byte, ushort> JumpCases =>
                new()
                {
                    { 0xc3, 0x1234, 0x00, 0x1234 }, // JP nn
                    { 0xc3, 0x1234, 0xff, 0x1234 },
                    { 0xc2, 0x1234, 0x00, 0x1234 }, // JP NZ, nn
                    { 0xc2, 0x1234, 0x40, 0x0003 },
                    { 0xca, 0x1234, 0x00, 0x0003 }, // JP Z, nn
                    { 0xca, 0x1234, 0x40, 0x1234 },
                    { 0xd2, 0x1234, 0x00, 0x1234 }, // JP NC, nn
                    { 0xd2, 0x1234, 0x01, 0x0003 },
                    { 0xda, 0x1234, 0x00, 0x0003 }, // JP C, nn
                    { 0xda, 0x1234, 0x01, 0x1234 },
                    { 0xe2, 0x1234, 0x00, 0x1234 }, // JP PO, nn
                    { 0xe2, 0x1234, 0x04, 0x0003 },
                    { 0xea, 0x1234, 0x00, 0x0003 }, // JP PE, nn
                    { 0xea, 0x1234, 0x04, 0x1234 },
                    { 0xf2, 0x1234, 0x00, 0x1234 }, // JP P, nn
                    { 0xf2, 0x1234, 0x80, 0x0003 },
                    { 0xfa, 0x1234, 0x00, 0x0003 }, // JP N, nn
                    { 0xfa, 0x1234, 0x80, 0x1234 },
                };

            [Theory]
            [MemberData(nameof(JumpCases))]
            public void Jump_CompletesInTenTStates_AndAdvancesPcAndR(
                byte opCode,
                ushort jumpAddress,
                byte flags,
                ushort expectedAddress
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode, (byte)jumpAddress, (byte)(jumpAddress >> 8));

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0000, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - t, cpu.State.RemainingTStates);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                    Assert.Equal(t - 4, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 4), cpu.State.RemainingTStates);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 7～9 Tステート目：下位レジスタの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0002, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                    Assert.Equal(t - 7, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 7), cpu.State.RemainingTStates);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal((byte)jumpAddress, cpu.State.Z);
                }

                // 10 Tステート目：上位レジスタの取得とPCの代入が完了し、次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(expectedAddress, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(jumpAddress, cpu.State.WZ);
            }

            public static TheoryData<byte, byte, byte, ushort, JumpKind> JumpRelativeCases =>
                new()
                {
                    { 0x18, 0x7f, 0x00, 0x0081, JumpKind.Always }, // JR e
                    { 0x18, 0x80, 0x00, 0xff82, JumpKind.Always },
                    { 0x18, 0x7f, 0xff, 0x0081, JumpKind.Always },
                    { 0x18, 0x80, 0xff, 0xff82, JumpKind.Always },
                    { 0x20, 0x7f, 0x00, 0x0081, JumpKind.Taken }, // JR NZ, e
                    { 0x20, 0x80, 0x00, 0xff82, JumpKind.Taken },
                    { 0x20, 0x7f, 0x40, 0x0002, JumpKind.NotTaken },
                    { 0x20, 0x80, 0x40, 0x0002, JumpKind.NotTaken },
                    { 0x28, 0x7f, 0x00, 0x0002, JumpKind.NotTaken }, // JR Z, e
                    { 0x28, 0x80, 0x00, 0x0002, JumpKind.NotTaken },
                    { 0x28, 0x7f, 0x40, 0x0081, JumpKind.Taken },
                    { 0x28, 0x80, 0x40, 0xff82, JumpKind.Taken },
                    { 0x30, 0x7f, 0x00, 0x0081, JumpKind.Taken }, // JR NC, e
                    { 0x30, 0x80, 0x00, 0xff82, JumpKind.Taken },
                    { 0x30, 0x7f, 0x01, 0x0002, JumpKind.NotTaken },
                    { 0x30, 0x80, 0x01, 0x0002, JumpKind.NotTaken },
                    { 0x38, 0x7f, 0x00, 0x0002, JumpKind.NotTaken }, // JR C, e
                    { 0x38, 0x80, 0x00, 0x0002, JumpKind.NotTaken },
                    { 0x38, 0x7f, 0x01, 0x0081, JumpKind.Taken },
                    { 0x38, 0x80, 0x01, 0xff82, JumpKind.Taken },
                };

            [Theory]
            [MemberData(nameof(JumpRelativeCases))]
            public void JumpRelative_CompletesInSevenOrTwelveTStates_AndAdvancesPcAndR(
                byte opCode,
                byte displacement,
                byte flags,
                ushort expectedAddress,
                JumpKind jumpKind
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode, displacement);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0000, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - t, cpu.State.RemainingTStates);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                    Assert.Equal(t - 4, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 4), cpu.State.RemainingTStates);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                if (jumpKind == JumpKind.NotTaken)
                {
                    // 7 Tステート目：条件不成立でInternalをスキップし、次のOpCodeFetchへ遷移
                    cpu.Tick();

                    Assert.Equal(0x0002, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(0, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4, cpu.State.RemainingTStates);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }
                else
                {
                    // 7～11 Tステート目：相対移動量の取得が完了し、PCが進んでInternalへ遷移
                    for (var t = 7; t <= 11; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x0002, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.Internal, cpu.State.MachineCycle);
                        Assert.Equal(t - 7, cpu.State.ElapsedTStates);
                        Assert.Equal(5, cpu.State.RequiredTStates);
                        Assert.Equal(5 - (t - 7), cpu.State.RemainingTStates);
                        Assert.Equal(0xa5a5, cpu.State.WZ);
                    }

                    // 12 Tステート目：PCの演算が完了し、次のOpCodeFetchへ遷移
                    cpu.Tick();

                    Assert.Equal(expectedAddress, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(0, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4, cpu.State.RemainingTStates);
                    Assert.Equal(expectedAddress, cpu.State.WZ);
                }
            }

            public static TheoryData<byte, byte, byte, byte, ushort, JumpKind> DjnzCases =>
                new()
                {
                    { 0x01, 0x7f, 0x00, 0x00, 0x0002, JumpKind.NotTaken },
                    { 0x01, 0x80, 0xff, 0x00, 0x0002, JumpKind.NotTaken },
                    { 0x02, 0x7f, 0x00, 0x01, 0x0081, JumpKind.Taken },
                    { 0x02, 0x80, 0xff, 0x01, 0xff82, JumpKind.Taken },
                    { 0x00, 0x7f, 0x00, 0xff, 0x0081, JumpKind.Taken },
                    { 0x00, 0x80, 0xff, 0xff, 0xff82, JumpKind.Taken },
                };

            [Theory]
            [MemberData(nameof(DjnzCases))]
            public void Djnz_CompletesInEightOrThirteenTStates_DecrementsB_WithoutAffectingFlags(
                byte b,
                byte displacement,
                byte flags,
                byte expectedB,
                ushort expectedAddress,
                JumpKind jumpKind
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x10, displacement); // DJNZ e

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = b;
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(b, cpu.State.B);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0000, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - t, cpu.State.RemainingTStates);
                    Assert.Equal(b, cpu.State.B);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4 Tステート目：PCが進んで必要Tステート数が延長される
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(4, cpu.State.ElapsedTStates);
                Assert.Equal(5, cpu.State.RequiredTStates);
                Assert.Equal(1, cpu.State.RemainingTStates);
                Assert.Equal(b, cpu.State.B);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 5〜7 Tステート目：Bが減算され、MemoryReadへ遷移
                for (var t = 5; t <= 7; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryRead, cpu.State.MachineCycle);
                    Assert.Equal(t - 5, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 5), cpu.State.RemainingTStates);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                if (jumpKind == JumpKind.NotTaken)
                {
                    // 8 Tステート目：条件不成立でInternalをスキップし、次のOpCodeFetchへ遷移
                    cpu.Tick();

                    Assert.Equal(0x0002, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(0, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4, cpu.State.RemainingTStates);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }
                else
                {
                    // 8〜12 Tステート目：相対移動量の取得が完了し、PCが進んでInternalへ遷移
                    for (var t = 8; t <= 12; t++)
                    {
                        cpu.Tick();

                        Assert.Equal(0x0002, cpu.State.PC);
                        Assert.Equal(0x01, cpu.State.R);
                        Assert.Equal(MachineCycleKind.Internal, cpu.State.MachineCycle);
                        Assert.Equal(t - 8, cpu.State.ElapsedTStates);
                        Assert.Equal(5, cpu.State.RequiredTStates);
                        Assert.Equal(5 - (t - 8), cpu.State.RemainingTStates);
                        Assert.Equal(expectedB, cpu.State.B);
                        Assert.Equal(flags, cpu.State.F);
                        Assert.Equal(0xa5a5, cpu.State.WZ);
                    }

                    // 13 Tステート目：PCの演算が完了し、次のOpCodeFetchへ遷移
                    cpu.Tick();

                    Assert.Equal(expectedAddress, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                    Assert.Equal(0, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4, cpu.State.RemainingTStates);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(expectedAddress, cpu.State.WZ);
                }
            }

            public static TheoryData<ushort, byte> JumpHlCases =>
                new() { { 0x1234, 0x00 }, { 0xffff, 0xff } };

            [Theory]
            [MemberData(nameof(JumpHlCases))]
            public void JumpHl_CompletesInFourTStates_AndLoadsPcFromHl_WithoutAffectingFlagsOrWz(
                ushort hl,
                byte flags
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xe9); // JP (HL)

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.HL = hl;
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;
                cpu.Reset();

                // 1 Tステート目：完了しない
                cpu.Tick();
                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    cpu.Tick();
                    Assert.Equal(0x0000, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(t, cpu.State.ElapsedTStates);
                    Assert.Equal(4, cpu.State.RequiredTStates);
                    Assert.Equal(4 - t, cpu.State.RemainingTStates);
                    Assert.Equal(hl, cpu.State.HL);
                    Assert.Equal(flags, cpu.State.F);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4 Tステート目：PCの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                cpu.Tick();
                Assert.Equal(hl, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(hl, cpu.State.HL);
                Assert.Equal(flags, cpu.State.F);
                Assert.Equal(0xa5a5, cpu.State.WZ);
            }
        }
    }
}
