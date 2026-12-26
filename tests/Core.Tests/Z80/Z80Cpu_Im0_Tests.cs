using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Im0_Tests
        {
            [Theory]
            [InlineData(false)]
            [InlineData(true)]
            public void Im0_CompletesInThirteenTStates_AndAdvancesPcAndR(
                bool initialIff2
            )
            {
                var cpu = TestHelper.CreateCpu([], 0x1234, [0x00], c =>
                {
                    c.FetchInterruptVector = () => 0xcf;
                    c.State.PC = 0x1234;
                    c.State.IM = InterruptMode.IM0;
                    c.State.IFF1 = true;
                    c.State.IFF2 = initialIff2;
                });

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
                    TestHelper.AssertRegister(cpu);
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
                    TestHelper.AssertRegister(cpu);
                    TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x12]);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.False(cpu.State.IFF1);
                    Assert.False(cpu.State.IFF2);
                    Assert.False(cpu.State.Halted);
                }

                // 17 Tステート目：PCの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0008, r: 0x02);
                TestHelper.AssertRegister(cpu, wz: 0x0008);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x35, 0x12]);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.False(cpu.State.IFF1);
                Assert.False(cpu.State.IFF2);
                Assert.False(cpu.State.Halted);
            }

            [Theory]
            [InlineData(0x00)]
            [InlineData(0x08)]
            [InlineData(0x10)]
            [InlineData(0x18)]
            [InlineData(0x20)]
            [InlineData(0x28)]
            [InlineData(0x30)]
            [InlineData(0x38)]
            public void Im0_JumpToRestartAddress(
                byte jumpAddress
            )
            {
                var opCode = (byte)(0xc7 | jumpAddress);
                var cpu = TestHelper.CreateCpu([0x00], init: c =>
                {
                    c.FetchInterruptVector = () => opCode;
                    c.State.IM = InterruptMode.IM0;
                    c.State.IFF1 = true;
                });

                TestHelper.AdvanceTicks(cpu, 3); // NOP実行中に割り込みを発生させる
                cpu.IntLine = true;
                TestHelper.AdvanceTicks(cpu, 13);

                // 13Tステート経過で指定のアドレスへジャンプする
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: jumpAddress, r: 0x02);
                TestHelper.AssertRegister(cpu, wz: jumpAddress);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x01, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);
            }

            [Fact]
            public void Im0_WhenUndefinedFetchInterruptVector_JumpTo0x0038()
            {
                var cpu = TestHelper.CreateCpu([0x00], init: c =>
                {
                    c.FetchInterruptVector = null;
                    c.State.IM = InterruptMode.IM0;
                    c.State.IFF1 = true;
                });

                TestHelper.AdvanceTicks(cpu, 3); // NOP実行中に割り込みを発生させる
                cpu.IntLine = true;
                TestHelper.AdvanceTicks(cpu, 13);

                // 13Tステート経過で 0x0038 へジャンプする
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0038, r: 0x02);
                TestHelper.AssertRegister(cpu, wz: 0x0038);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x01, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);
            }

            [Fact]
            public void Im0_WhenUnsupportedOpCode_ThrowException()
            {
                var cpu = TestHelper.CreateCpu([0x00], init: c =>
                {
                    c.FetchInterruptVector = () => 0x00;
                    c.State.IM = InterruptMode.IM0;
                    c.State.IFF1 = true;
                });

                TestHelper.AdvanceTicks(cpu, 3); // NOP実行中に割り込みを発生させる
                cpu.IntLine = true;
                TestHelper.AdvanceTicks(cpu, 1);

                // 7Tステート経過時点で NotSupportedException がスローされる
                Assert.Throws<NotSupportedException>(() => TestHelper.AdvanceTicks(cpu, 7));
                Assert.True(cpu.State.IFF1);
            }

            [Theory]
            [InlineData(false)]
            [InlineData(true)]
            public void Im0_WhenIff1IsFalse_DoesNotOccur(
                bool initialIff2
            )
            {
                var cpu = TestHelper.CreateCpu([0x00], init: c =>
                {
                    c.State.IM = InterruptMode.IM0;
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

            [Theory]
            [InlineData(false)]
            [InlineData(true)]
            public void Im0_WakesFromHalt_AndPushesAddressAfterHalt(
                bool initialIff2
            )
            {
                var cpu = TestHelper.CreateCpu([0x76], init: c =>
                {
                    c.State.IM = InterruptMode.IM0;
                    c.State.IFF1 = true;
                    c.State.IFF2 = initialIff2;
                });

                TestHelper.AdvanceTicks(cpu, 4); // HALT実行
                TestHelper.AdvanceTicks(cpu, 7); // HALT状態を回す
                cpu.IntLine = true; // INT(IM0)割り込み発生
                TestHelper.AdvanceTicks(cpu, 1); // HALT＋2回回したのでR=0x03

                // 割り込み開始時にHALT状態解除
                Assert.False(cpu.State.Halted);

                TestHelper.AdvanceTicks(cpu, 12);

                // 13Tステート経過で通常の割り込みと同じ状態になる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0038, r: 0x04);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x01, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.False(cpu.State.IFF1);
                Assert.False(cpu.State.IFF2);
                Assert.False(cpu.State.Halted);
            }

            [Fact]
            public void Im0_ImmediatelyAfterReset_JumpTo0x0038()
            {
                var cpu = TestHelper.CreateCpu([0x00], init: c =>
                {
                    c.State.IFF1 = true;
                });

                TestHelper.AdvanceTicks(cpu, 3); // NOP実行中に割り込みを発生させる
                cpu.IntLine = true;
                TestHelper.AdvanceTicks(cpu, 13);

                // コールバック未定義でオペコードが0xffのため、13Tステート経過で 0x0038 へジャンプする
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0038, r: 0x02);
                TestHelper.AssertRegister(cpu, wz: 0x0038);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x01, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);
            }
        }
    }
}
