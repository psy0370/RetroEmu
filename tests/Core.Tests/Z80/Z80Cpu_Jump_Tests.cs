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

            [Theory]
            [InlineData(0xc2, 0x1234, 0x00, 0x1234)] // JP NZ, nn
            [InlineData(0xc2, 0x1234, 0x40, 0x0003)]
            [InlineData(0xc3, 0x1234, 0x00, 0x1234)] // JP nn
            [InlineData(0xc3, 0x1234, 0xff, 0x1234)]
            [InlineData(0xca, 0x1234, 0x00, 0x0003)] // JP Z, nn
            [InlineData(0xca, 0x1234, 0x40, 0x1234)]
            [InlineData(0xd2, 0x1234, 0x00, 0x1234)] // JP NC, nn
            [InlineData(0xd2, 0x1234, 0x01, 0x0003)]
            [InlineData(0xda, 0x1234, 0x00, 0x0003)] // JP C, nn
            [InlineData(0xda, 0x1234, 0x01, 0x1234)]
            [InlineData(0xe2, 0x1234, 0x00, 0x1234)] // JP PO, nn
            [InlineData(0xe2, 0x1234, 0x04, 0x0003)]
            [InlineData(0xea, 0x1234, 0x00, 0x0003)] // JP PE, nn
            [InlineData(0xea, 0x1234, 0x04, 0x1234)]
            [InlineData(0xf2, 0x1234, 0x00, 0x1234)] // JP P, nn
            [InlineData(0xf2, 0x1234, 0x80, 0x0003)]
            [InlineData(0xfa, 0x1234, 0x00, 0x0003)] // JP N, nn
            [InlineData(0xfa, 0x1234, 0x80, 0x1234)]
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
                cpu.Reset();
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 7～9 Tステート目：下位レジスタの取得が完了し、PCが進んで次のMemoryReadへ遷移
                for (var t = 7; t <= 9; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 7, 3, pc: 0x0002, r: 0x01);
                    Assert.Equal(0xa5, cpu.State.W);
                    Assert.Equal((byte)jumpAddress, cpu.State.Z);
                }

                // 10 Tステート目：上位レジスタの取得とPCの代入が完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: expectedAddress, r: 0x01);
                Assert.Equal(jumpAddress, cpu.State.WZ);
            }

            [Theory]
            [InlineData(0x18, 0x7f, 0x00, 0x0081, JumpKind.Always)] // JR e
            [InlineData(0x18, 0x80, 0x00, 0xff82, JumpKind.Always)]
            [InlineData(0x18, 0x7f, 0xff, 0x0081, JumpKind.Always)]
            [InlineData(0x18, 0x80, 0xff, 0xff82, JumpKind.Always)]
            [InlineData(0x20, 0x7f, 0x00, 0x0081, JumpKind.Taken)] // JR NZ, e
            [InlineData(0x20, 0x80, 0x00, 0xff82, JumpKind.Taken)]
            [InlineData(0x20, 0x7f, 0x40, 0x0002, JumpKind.NotTaken)]
            [InlineData(0x20, 0x80, 0x40, 0x0002, JumpKind.NotTaken)]
            [InlineData(0x28, 0x7f, 0x00, 0x0002, JumpKind.NotTaken)] // JR Z, e
            [InlineData(0x28, 0x80, 0x00, 0x0002, JumpKind.NotTaken)]
            [InlineData(0x28, 0x7f, 0x40, 0x0081, JumpKind.Taken)]
            [InlineData(0x28, 0x80, 0x40, 0xff82, JumpKind.Taken)]
            [InlineData(0x30, 0x7f, 0x00, 0x0081, JumpKind.Taken)] // JR NC, e
            [InlineData(0x30, 0x80, 0x00, 0xff82, JumpKind.Taken)]
            [InlineData(0x30, 0x7f, 0x01, 0x0002, JumpKind.NotTaken)]
            [InlineData(0x30, 0x80, 0x01, 0x0002, JumpKind.NotTaken)]
            [InlineData(0x38, 0x7f, 0x00, 0x0002, JumpKind.NotTaken)] // JR C, e
            [InlineData(0x38, 0x80, 0x00, 0x0002, JumpKind.NotTaken)]
            [InlineData(0x38, 0x7f, 0x01, 0x0081, JumpKind.Taken)]
            [InlineData(0x38, 0x80, 0x01, 0xff82, JumpKind.Taken)]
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
                cpu.Reset();
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4～6 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 4; t <= 6; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 4, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                if (jumpKind == JumpKind.NotTaken)
                {
                    // 7 Tステート目：条件不成立でInternalをスキップし、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x01);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }
                else
                {
                    // 7～11 Tステート目：相対移動量の取得が完了し、PCが進んでInternalへ遷移
                    for (var t = 7; t <= 11; t++)
                    {
                        TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 7, 5, pc: 0x0002, r: 0x01);
                        Assert.Equal(0xa5a5, cpu.State.WZ);
                    }

                    // 12 Tステート目：PCの演算が完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: expectedAddress, r: 0x01);
                    Assert.Equal(expectedAddress, cpu.State.WZ);
                }
            }

            [Theory]
            [InlineData(0x01, 0x7f, 0x00, 0x00, 0x0002, JumpKind.NotTaken)]
            [InlineData(0x01, 0x80, 0xff, 0x00, 0x0002, JumpKind.NotTaken)]
            [InlineData(0x02, 0x7f, 0x00, 0x01, 0x0081, JumpKind.Taken)]
            [InlineData(0x02, 0x80, 0xff, 0x01, 0xff82, JumpKind.Taken)]
            [InlineData(0x00, 0x7f, 0x00, 0xff, 0x0081, JumpKind.Taken)]
            [InlineData(0x00, 0x80, 0xff, 0xff, 0xff82, JumpKind.Taken)]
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
                cpu.Reset();
                cpu.State.B = b;
                cpu.State.F = flags;
                cpu.State.WZ = 0xa5a5;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(b, cpu.State.B);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(b, cpu.State.B);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                // 4 Tステート目：PCが進んで必要Tステート数が延長される
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 4, 5, pc: 0x0001, r: 0x01);
                Assert.Equal(b, cpu.State.B);
                Assert.Equal(0xa5a5, cpu.State.WZ);

                // 5〜7 Tステート目：Bが減算され、MemoryReadへ遷移
                for (var t = 5; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 5, 3, pc: 0x0001, r: 0x01);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }

                if (jumpKind == JumpKind.NotTaken)
                {
                    // 8 Tステート目：条件不成立でInternalをスキップし、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0002, r: 0x01);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal(0xa5a5, cpu.State.WZ);
                }
                else
                {
                    // 8〜12 Tステート目：相対移動量の取得が完了し、PCが進んでInternalへ遷移
                    for (var t = 8; t <= 12; t++)
                    {
                        TestHelper.AssertCycle(cpu, MachineCycleKind.Internal, t - 8, 5, pc: 0x0002, r: 0x01);
                        Assert.Equal(expectedB, cpu.State.B);
                        Assert.Equal(0xa5a5, cpu.State.WZ);
                    }

                    // 13 Tステート目：PCの演算が完了し、次のOpCodeFetchへ遷移
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: expectedAddress, r: 0x01);
                    Assert.Equal(expectedB, cpu.State.B);
                    Assert.Equal(expectedAddress, cpu.State.WZ);
                }
            }

            [Theory]
            [InlineData(0x1234)]
            [InlineData(0xffff)]
            public void JumpHl_CompletesInFourTStates_AndLoadsPcFromHl(ushort hl)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0xe9); // JP (HL)

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = hl;

                // 1 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0000, r: 0x00);
                Assert.Equal(hl, cpu.State.HL);

                // 2〜3 Tステート目：Rが進む
                for (var t = 2; t <= 3; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t, 4, pc: 0x0000, r: 0x01);
                    Assert.Equal(hl, cpu.State.HL);
                }

                // 4 Tステート目：PCの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: hl, r: 0x01);
                Assert.Equal(hl, cpu.State.HL);
            }

            [Theory]
            [InlineData(0xdd, IndexRegister.IX, 0x4321)] // JP (IX)
            [InlineData(0xfd, IndexRegister.IY, 0xffff)] // JP (IY)
            public void JumpIndex_CompletesInFourTStates_AndLoadsPcFromIndex(
                byte prefix,
                IndexRegister register,
                ushort address
            )
            {
                var ixValue = (ushort)(register == IndexRegister.IX ? address : 0x5678);
                var iyValue = (ushort)(register == IndexRegister.IY ? address : 0x9abc);

                var bus = new TestBus();
                bus.LoadAt(0x0000, prefix, 0xe9);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0x1234;
                cpu.State.IX = ixValue;
                cpu.State.IY = iyValue;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(ixValue, cpu.State.IX);
                Assert.Equal(iyValue, cpu.State.IY);

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0001, r: 0x02);
                    Assert.Equal(0x1234, cpu.State.HL);
                    Assert.Equal(ixValue, cpu.State.IX);
                    Assert.Equal(iyValue, cpu.State.IY);
                }

                // 8 Tステート目：PCの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: address, r: 0x02);
                Assert.Equal(0x1234, cpu.State.HL);
                Assert.Equal(ixValue, cpu.State.IX);
                Assert.Equal(iyValue, cpu.State.IY);
            }
        }
    }
}
