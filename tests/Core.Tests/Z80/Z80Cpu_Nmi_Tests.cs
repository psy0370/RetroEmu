using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Nmi_Tests
        {
            [Theory]
            [InlineData(false, false)]
            [InlineData(false, true)]
            [InlineData(true, false)]
            [InlineData(true, true)]
            public void Nmi_CompletesInElevenTStates_AndAdvancesPcAndR(
                bool initialIff1,
                bool initialIff2
            )
            {
                var cpu = TestHelper.CreateCpu([], 0x1234, [0x00], c =>
                {
                    c.State.PC = 0x1234;
                    c.State.IFF1 = initialIff1;
                    c.State.IFF2 = initialIff2;
                });

                TestHelper.AdvanceTicks(cpu, 3); // NOP実行中に割り込みを発生させる
                cpu.RequestNmi();
                TestHelper.AdvanceTicks(cpu, 1);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.InterruptAcknowledge, 1, 5, pc: 0x1235, r: 0x01);
                TestHelper.AssertRegister(cpu);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x00]);
                Assert.Equal(0x0000, cpu.State.SP);
                Assert.Equal(initialIff1, cpu.State.IFF1);
                Assert.Equal(initialIff2, cpu.State.IFF2);
                Assert.False(cpu.State.Halted);

                // 6〜8 Tステート目：Rが進む
                for (var t = 6; t <= 8; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.InterruptAcknowledge, t - 4, 5, pc: 0x1235, r: 0x02);
                    TestHelper.AssertRegister(cpu);
                    TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x00]);
                    Assert.Equal(0x0000, cpu.State.SP);
                    Assert.Equal(initialIff1, cpu.State.IFF1);
                    Assert.Equal(initialIff2, cpu.State.IFF2);
                    Assert.False(cpu.State.Halted);
                }

                // 9～11 Tステート目：マスク可能割り込みの有効状態と退避フラグの更新が完了し、MemoryWriteへ遷移
                for (var t = 9; t <= 11; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 9, 3, pc: 0x1235, r: 0x02);
                    TestHelper.AssertRegister(cpu);
                    TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x00]);
                    Assert.Equal(0xffff, cpu.State.SP);
                    Assert.False(cpu.State.IFF1);
                    Assert.Equal(initialIff1, cpu.State.IFF2);
                    Assert.False(cpu.State.Halted);
                }

                // 12～14 Tステート目：次のMemoryWriteへ遷移
                for (var t = 12; t <= 14; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 12, 3, pc: 0x1235, r: 0x02);
                    TestHelper.AssertRegister(cpu);
                    TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x12]);
                    Assert.Equal(0xfffe, cpu.State.SP);
                    Assert.False(cpu.State.IFF1);
                    Assert.Equal(initialIff1, cpu.State.IFF2);
                    Assert.False(cpu.State.Halted);
                }

                // 15 Tステート目：PCの代入が完了し、PCが進んで次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0066, r: 0x02);
                TestHelper.AssertRegister(cpu, wz: 0x0066);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x35, 0x12]);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.False(cpu.State.IFF1);
                Assert.Equal(initialIff1, cpu.State.IFF2);
                Assert.False(cpu.State.Halted);
            }

            [Theory]
            [InlineData(false, false)]
            [InlineData(false, true)]
            [InlineData(true, false)]
            [InlineData(true, true)]
            public void Nmi_WakesFromHalt_AndPushesAddressAfterHalt(
                bool initialIff1,
                bool initialIff2
            )
            {
                var cpu = TestHelper.CreateCpu([0x76], init: c =>
                {
                    c.State.IFF1 = initialIff1;
                    c.State.IFF2 = initialIff2;
                });

                TestHelper.AdvanceTicks(cpu, 4); // HALT実行
                TestHelper.AdvanceTicks(cpu, 7); // HALT状態を回す
                cpu.RequestNmi(); // NMI割り込み発生
                TestHelper.AdvanceTicks(cpu, 1); // HALT＋2回回したのでR=0x03

                // 割り込み開始時にHALT状態解除
                Assert.False(cpu.State.Halted);

                TestHelper.AdvanceTicks(cpu, 10);

                // 11Tステート経過で通常のNMI割り込み終了時点と同じ状態になる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0066, r: 0x04);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x01, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);
                Assert.False(cpu.State.IFF1);
                Assert.Equal(initialIff1, cpu.State.IFF2);
                Assert.False(cpu.State.Halted);
            }

            [Fact]
            public void Nmi_EntersInterruptHandlingAfterInstructionCompletesWithPrefix()
            {
                var cpu = TestHelper.CreateCpu([0xdd, 0x09]);

                TestHelper.AdvanceTicks(cpu, 4); // プレフィクス読み込み
                cpu.RequestNmi(); // NMI割り込み発生
                TestHelper.AdvanceTicks(cpu, 11); // 命令の残りをスキップ

                TestHelper.AdvanceTicks(cpu, 10);

                // 11Tステート経過で通常のNMI割り込み終了時点と同じ状態になる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0066, r: 0x03);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x02, 0x01]);
            }

            [Fact]
            public void Nmi_RequestedTwice_IsAcceptedOnce()
            {
                var cpu = TestHelper.CreateCpu([0x00]);

                TestHelper.AdvanceTicks(cpu, 2);
                cpu.RequestNmi(); // NMI割り込み発生
                TestHelper.AdvanceTicks(cpu, 1);
                cpu.RequestNmi(); // 2回目のNMI割り込み発生
                TestHelper.AdvanceTicks(cpu, 1);

                TestHelper.AdvanceTicks(cpu, 10);

                // 11Tステート経過でNMI割り込みが1回の場合と同じ状態になる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0066, r: 0x02);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x01, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);

                TestHelper.AdvanceTicks(cpu, 4);
                Assert.Equal(0x0067, cpu.State.PC);
                Assert.Equal(0xfffe, cpu.State.SP);
            }

            [Fact]
            public void Reset_DiscardsPendingNmi()
            {
                var cpu = TestHelper.CreateCpu([0x00]);

                TestHelper.AdvanceTicks(cpu, 2);
                cpu.RequestNmi(); // NMI割り込み発生
                TestHelper.AdvanceTicks(cpu, 1);
                cpu.Reset(); // 判定（4 tick 目）の前に Reset する

                TestHelper.AdvanceTicks(cpu, 3);

                // CPUリセット後に4Tステート経過で、次のアドレスのフェッチが始まる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0001, r: 0x01);
                Assert.Equal(0x0000, cpu.State.SP);
            }

            [Fact]
            public void Nmi_ImmediatelyAfterEi_OccursWithoutDelay()
            {
                var cpu = TestHelper.CreateCpu([0xfb, 0x00]);

                TestHelper.AdvanceTicks(cpu, 2);
                cpu.RequestNmi(); // NMI割り込み発生
                TestHelper.AdvanceTicks(cpu, 2);

                // 割り込みが遅延せず処理が開始される
                TestHelper.AssertCycle(cpu, MachineCycleKind.InterruptAcknowledge, 1, 5, pc: 0x0101, r: 0x01);
                TestHelper.AdvanceTicks(cpu, 9);

                // 11Tステート経過で通常のNMI割り込み終了時点と同じ状態になる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0066, r: 0x02);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x01, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);
            }

            [Fact]
            public void NmiAndInt_WhenTriggeredSimultaneously_NmiTakesPriority()
            {
                var cpu = TestHelper.CreateCpu([0x00], init: c =>
                {
                    c.State.IM = InterruptMode.IM1;
                    c.State.IFF1 = true;
                });

                TestHelper.AdvanceTicks(cpu, 2);
                cpu.RequestNmi(); // NMI割り込み発生
                cpu.IntLine = true; // INT(IM1)発生
                TestHelper.AdvanceTicks(cpu, 2);

                // NMI割り込みが優先的に開始される
                TestHelper.AssertCycle(cpu, MachineCycleKind.InterruptAcknowledge, 1, 5, pc: 0x0101, r: 0x01);
                TestHelper.AdvanceTicks(cpu, 9);

                // 11Tステート経過で通常のNMI割り込み終了時点と同じ状態になる
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0066, r: 0x02);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x01, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);
            }
        }
    }
}
