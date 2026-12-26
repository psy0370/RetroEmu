using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Im2_Tests
        {
            [Theory]
            [InlineData(false)]
            [InlineData(true)]
            public void Im2_CompletesInTwentyThreeTStates_AndAdvancesPcAndR(
                bool initialIff2
            )
            {
                var cpu = TestHelper.CreateCpu([], 0x1234, [0x00], c =>
                {
                    c.State.PC = 0x1234;
                    c.State.I = 0x80;
                    c.State.IM = InterruptMode.IM2;
                    c.State.IFF1 = true;
                    c.State.IFF2 = initialIff2;
                });
                cpu.Memory.WriteByte(0x80ff, 0x76);
                cpu.Memory.WriteByte(0x8100, 0x98);

                TestHelper.AdvanceTicks(cpu, 3); // NOP実行中に割り込みを発生させる
                cpu.IntLine = true;
                TestHelper.AdvanceTicks(cpu, 1);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.InterruptAcknowledge, 1, 7, pc: 0x1235, r: 0x01);
                TestHelper.AssertRegister(cpu);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x00]);
                Assert.Equal(0x0000, cpu.State.SP);
                Assert.True(cpu.State.IFF1);
                Assert.Equal(initialIff2, cpu.State.IFF2);
                Assert.False(cpu.State.Halted);

                // 6〜10 Tステート目：Rが進む
                for (var t = 6; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.InterruptAcknowledge, t - 4, 7, pc: 0x1235, r: 0x02);
                    TestHelper.AssertRegister(cpu);
                    TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x00]);
                    Assert.Equal(0x0000, cpu.State.SP);
                    Assert.True(cpu.State.IFF1);
                    Assert.Equal(initialIff2, cpu.State.IFF2);
                    Assert.False(cpu.State.Halted);
                }

                // 11～13 Tステート目：マスク可能割り込みの有効状態と退避フラグの更新が完了し、MemoryWriteへ遷移
                for (var t = 11; t <= 13; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 11, 3, pc: 0x1235, r: 0x02);
                    TestHelper.AssertRegister(cpu, wz: 0x80ff);
                    TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x00]);
                    Assert.Equal(0xffff, cpu.State.SP);
                    Assert.False(cpu.State.IFF1);
                    Assert.False(cpu.State.IFF2);
                    Assert.False(cpu.State.Halted);
                }

                // 14～16 Tステート目：次のMemoryWriteへ遷移
                for (var t = 14; t <= 16; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 14, 3, pc: 0x1235, r: 0x02);
                    TestHelper.AssertRegister(cpu, wz: 0x80ff);
                    TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x12]);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.False(cpu.State.IFF1);
                    Assert.False(cpu.State.IFF2);
                    Assert.False(cpu.State.Halted);
                }

                // 17～19 Tステート目：MemoryReadへ遷移
                for (var t = 17; t <= 19; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 17, 3, pc: 0x1235, r: 0x02);
                    TestHelper.AssertRegister(cpu, wz: 0x80ff);
                    TestHelper.AssertMemory(cpu, 0xfffe, [0x35, 0x12]);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.False(cpu.State.IFF1);
                    Assert.False(cpu.State.IFF2);
                    Assert.False(cpu.State.Halted);
                }

                // 20～22 Tステート目：次のMemoryReadへ遷移
                for (var t = 20; t <= 22; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 20, 3, pc: 0x1235, r: 0x02);
                    TestHelper.AssertRegister(cpu, wz: 0x80ff);
                    TestHelper.AssertMemory(cpu, 0xfffe, [0x35, 0x12]);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.False(cpu.State.IFF1);
                    Assert.False(cpu.State.IFF2);
                    Assert.False(cpu.State.Halted);
                }

                // 23 Tステート目：PCの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x9876, r: 0x02);
                TestHelper.AssertRegister(cpu, wz: 0x9876);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x35, 0x12]);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.False(cpu.State.IFF1);
                Assert.False(cpu.State.IFF2);
                Assert.False(cpu.State.Halted);
            }

            [Theory]
            [InlineData(false)]
            [InlineData(true)]
            public void Im2_WhenIff1IsFalse_DoesNotOccur(
                bool initialIff2
            )
            {
                var cpu = TestHelper.CreateCpu([0x00], init: c =>
                {
                    c.State.IM = InterruptMode.IM2;
                    c.State.IFF1 = false;
                    c.State.IFF2 = initialIff2;
                });

                TestHelper.AdvanceTicks(cpu, 3); // NOP実行中に割り込みを発生させる
                cpu.IntLine = true;

                // 割り込みが発生せず次のアドレスのフェッチが始まる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0101, r: 0x01);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x00]);
                Assert.Equal(0x0000, cpu.State.SP);
                Assert.False(cpu.State.IFF1);
                Assert.Equal(initialIff2, cpu.State.IFF2);

                TestHelper.AdvanceTicks(cpu, 4);
                Assert.Equal(0x0102, cpu.State.PC);
                Assert.Equal(0x0000, cpu.State.SP);
            }

            [Fact]
            public void Im2_WhenDefinedFetchInterruptVector_GetsVectorFromCallback()
            {
                var cpu = TestHelper.CreateCpu([0x00], init: c =>
                {
                    c.FetchInterruptVector = () => 0xc3;
                    c.State.I = 0x54;
                    c.State.IM = InterruptMode.IM2;
                    c.State.IFF1 = true;
                });

                TestHelper.AdvanceTicks(cpu, 3); // NOP実行中に割り込みを発生させる
                cpu.IntLine = true;

                TestHelper.AdvanceTicks(cpu, 7);

                // WZの下位バイトに、コールバックから取得した値がセットされる
                TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, 0, 3, pc: 0x0101, r: 0x02);
                TestHelper.AssertRegister(cpu, wz: 0x54c3);
            }

            [Fact]
            public void Im2_WhenUndefinedFetchInterruptVector_Vector0xFF()
            {
                var cpu = TestHelper.CreateCpu([0x00], init: c =>
                {
                    c.FetchInterruptVector = null;
                    c.State.I = 0x54;
                    c.State.IM = InterruptMode.IM2;
                    c.State.IFF1 = true;
                });

                TestHelper.AdvanceTicks(cpu, 3); // NOP実行中に割り込みを発生させる
                cpu.IntLine = true;

                TestHelper.AdvanceTicks(cpu, 7);

                // 未設定のときは 0xff が使われる
                TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, 0, 3, pc: 0x0101, r: 0x02);
                TestHelper.AssertRegister(cpu, wz: 0x54ff);
            }

            [Fact]
            public void Im2_VectorAddressWrapAround()
            {
                var cpu = TestHelper.CreateCpu([0x00], init: c =>
                {
                    c.State.SP = 0x8000;
                    c.State.I = 0xff;
                    c.State.IM = InterruptMode.IM2;
                    c.State.IFF1 = true;
                });
                cpu.Memory.WriteByte(0xffff, 0x76);
                cpu.Memory.WriteByte(0x0000, 0x98);

                TestHelper.AdvanceTicks(cpu, 3); // NOP実行中に割り込みを発生させる
                cpu.IntLine = true;

                TestHelper.AdvanceTicks(cpu, 19);

                // 0xffff、0x0000から取得した値がそれぞれ下位バイト、上位バイトにセットされる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x9876, r: 0x02);
                TestHelper.AssertRegister(cpu, wz: 0x9876);
            }

            [Theory]
            [InlineData(false)]
            [InlineData(true)]
            public void Im2_WakesFromHalt_AndPushesAddressAfterHalt(
                bool initialIff2
            )
            {
                var cpu = TestHelper.CreateCpu([0x76], init: c =>
                {
                    c.State.I = 0x80;
                    c.State.IM = InterruptMode.IM2;
                    c.State.IFF1 = true;
                    c.State.IFF2 = initialIff2;
                });
                cpu.Memory.WriteByte(0x80ff, 0x76);
                cpu.Memory.WriteByte(0x8100, 0x98);

                TestHelper.AdvanceTicks(cpu, 4); // HALT実行
                TestHelper.AdvanceTicks(cpu, 7); // HALT状態を回す
                cpu.IntLine = true; // INT(IM2)割り込み発生
                TestHelper.AdvanceTicks(cpu, 1); // HALT＋2回回したのでR=0x03

                // 割り込み開始時にHALT状態解除
                Assert.False(cpu.State.Halted);

                TestHelper.AdvanceTicks(cpu, 18);

                // 19Tステート経過で通常の割り込みと同じ状態になる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x9876, r: 0x04);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x01, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.False(cpu.State.IFF1);
                Assert.False(cpu.State.IFF2);
                Assert.False(cpu.State.Halted);
            }
        }
    }
}
