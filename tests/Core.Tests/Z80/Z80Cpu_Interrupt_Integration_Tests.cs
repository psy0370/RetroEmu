using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Interrupt_Integration_Tests
        {
            [Theory]
            [InlineData(false, false)]
            [InlineData(false, true)]
            [InlineData(true, false)]
            [InlineData(true, true)]
            public void NmiAndRetn_RestoresIff1AndReturnsToNextPc(
                bool initialIff1,
                bool initialIff2
            )
            {
                var cpu = TestHelper.CreateCpu([0x00], 0x0066, [0xed, 0x45], c =>
                {
                    c.State.IFF1 = initialIff1;
                    c.State.IFF2 = initialIff2;
                });

                TestHelper.AdvanceTicks(cpu, 3);
                cpu.RequestNmi(); // NOP実行中に割り込みを発生させる
                TestHelper.AdvanceTicks(cpu, 11);

                // 割り込み処理で 0x0066 にジャンプする
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0066, r: 0x02);
                Assert.False(cpu.State.IFF1);
                Assert.Equal(initialIff1, cpu.State.IFF2);

                TestHelper.AdvanceTicks(cpu, 13);

                // RETNで割り込み発生時のアドレスへ復帰する
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0101, r: 0x04);
                Assert.Equal(initialIff1, cpu.State.IFF1);
                Assert.Equal(initialIff1, cpu.State.IFF2);
            }

            [Theory]
            [InlineData(false, false)]
            [InlineData(false, true)]
            [InlineData(true, false)]
            [InlineData(true, true)]
            public void NmiAndRetn_EiOverwritesIffTrue(
                bool initialIff1,
                bool initialIff2
            )
            {
                var cpu = TestHelper.CreateCpu([0x00], 0x0066, [0xfb, 0xed, 0x45], c =>
                {
                    c.State.IFF1 = initialIff1;
                    c.State.IFF2 = initialIff2;
                });

                TestHelper.AdvanceTicks(cpu, 3);
                cpu.RequestNmi(); // NOP実行中に割り込みを発生させる
                TestHelper.AdvanceTicks(cpu, 11);

                // 割り込み処理で 0x0066 にジャンプする
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0066, r: 0x02);
                Assert.False(cpu.State.IFF1);
                Assert.Equal(initialIff1, cpu.State.IFF2);

                TestHelper.AdvanceTicks(cpu, 17); // スキップ中にEIを実行

                // RETNで割り込み発生時のアドレスへ復帰する
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0101, r: 0x05);
                Assert.True(cpu.State.IFF1); // EIにより上書きされる
                Assert.True(cpu.State.IFF2);
            }

            [Fact]
            public void Im1AndReti_WithEiInHandler_EnablesIff1AndReturnsToNextPc()
            {
                var notifyCount = 0;

                var cpu = TestHelper.CreateCpu([0x00], 0x0038, [0xfb, 0xed, 0x4d], c =>
                {
                    c.OnReti += () => notifyCount++;
                    c.State.IM = InterruptMode.IM1;
                    c.State.IFF1 = true;
                    c.State.IFF2 = true;
                });

                TestHelper.AdvanceTicks(cpu, 3);
                cpu.IntLine = true; // NOP実行中に割り込みを発生させる
                TestHelper.AdvanceTicks(cpu, 13);

                // 割り込み処理で 0x0038 にジャンプする
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0038, r: 0x02);
                Assert.False(cpu.State.IFF1);
                Assert.False(cpu.State.IFF2);
                cpu.IntLine = false; // 割り込み信号を下す

                // EI実行でIFFが更新
                TestHelper.AdvanceTicks(cpu, 4);
                Assert.True(cpu.State.IFF1);
                Assert.True(cpu.State.IFF2);

                // RETIで割り込み発生時のアドレスへ復帰する
                TestHelper.AdvanceTicks(cpu, 13);
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0101, r: 0x05);
                Assert.True(cpu.State.IFF1);
                Assert.True(cpu.State.IFF2);
                Assert.Equal(1, notifyCount);
            }

            [Fact]
            public void Im1AndReti_AfterEiWithActiveIntLine_DelaysNextInterruptByOneInstruction()
            {
                var cpu = TestHelper.CreateCpu([0x00], 0x0038, [0xfb, 0xed, 0x4d], c =>
                {
                    c.State.IM = InterruptMode.IM1;
                    c.State.IFF1 = true;
                    c.State.IFF2 = true;
                });

                TestHelper.AdvanceTicks(cpu, 3);
                cpu.IntLine = true; // NOP実行中に割り込みを発生させる
                TestHelper.AdvanceTicks(cpu, 13);

                // 割り込み処理で 0x0038 にジャンプする
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0038, r: 0x02);
                Assert.False(cpu.State.IFF1);
                Assert.False(cpu.State.IFF2);

                // EI実行でIFFが更新
                TestHelper.AdvanceTicks(cpu, 4);
                Assert.True(cpu.State.IFF1);
                Assert.True(cpu.State.IFF2);

                // 割り込み信号がおろされてないので、割り込み処理に再突入する
                TestHelper.AdvanceTicks(cpu, 13);
                TestHelper.AssertCycle(cpu, MachineCycleKind.InterruptAcknowledge, 0, 7, pc: 0x0101, r: 0x05);
                Assert.True(cpu.State.IFF1);
                Assert.True(cpu.State.IFF2);

                // ハンドラに入ったときに再度同じ戻り先が詰まれる
                TestHelper.AdvanceTicks(cpu, 12);
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0038, r: 0x06);
                TestHelper.AssertMemory(cpu, 0xfffe, [0x01, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);
            }

            [Fact]
            public void Im1AndLdir_InterruptDuringRepeat_PushesCurrentPcAndTransfersOneByte()
            {
                var cpu = TestHelper.CreateCpu([0xed, 0xb0], 0x0038, [0xed, 0x4d], c =>
                {
                    c.State.BC = 0x0003;
                    c.State.DE = 0x1000;
                    c.State.HL = 0x2000;
                    c.State.IM = InterruptMode.IM1;
                    c.State.IFF1 = true;
                });
                cpu.Memory.WriteByte(0x2000, 0x11);
                cpu.Memory.WriteByte(0x2001, 0x22);
                cpu.Memory.WriteByte(0x2002, 0x33);

                TestHelper.AdvanceTicks(cpu, 2);
                cpu.IntLine = true; // LDIRの一回目のプレフィクスフェッチ中に割り込みを発生させる
                TestHelper.AdvanceTicks(cpu, 18);

                // 割り込み処理で 0x0038 にジャンプする
                TestHelper.AdvanceTicks(cpu, 13);
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0038, r: 0x03);
                cpu.IntLine = false;

                // LDIRのアドレスが詰まれる
                TestHelper.AssertMemory(cpu, 0xfffe, [0x00, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);

                // LDIRが1回実行された状態になっている
                TestHelper.AssertMemory(cpu, 0x1000, [0x11, 0x00, 0x00]);
                Assert.Equal(0x0002, cpu.State.BC);
                Assert.Equal(0x1001, cpu.State.DE);
                Assert.Equal(0x2001, cpu.State.HL);

                // RETIで戻った後にLDIRが再開する
                TestHelper.AdvanceTicks(cpu, 13);
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0100, r: 0x05);

                // 残り2回分の処理を回して転送が完了すること
                TestHelper.AdvanceTicks(cpu, 37);
                TestHelper.AssertMemory(cpu, 0x1000, [0x11, 0x22, 0x33]);
                Assert.Equal(0x0000, cpu.State.BC);
                Assert.Equal(0x1003, cpu.State.DE);
                Assert.Equal(0x2003, cpu.State.HL);
            }

            [Fact]
            public void Im1AndLdir_InterruptOnFinalIteration_PushesNextPc()
            {
                var cpu = TestHelper.CreateCpu([0xed, 0xb0], 0x0038, [0xed, 0x4d], c =>
                {
                    c.State.BC = 0x0003;
                    c.State.DE = 0x1000;
                    c.State.HL = 0x2000;
                    c.State.IM = InterruptMode.IM1;
                    c.State.IFF1 = true;
                });
                cpu.Memory.WriteByte(0x2000, 0x11);
                cpu.Memory.WriteByte(0x2001, 0x22);
                cpu.Memory.WriteByte(0x2002, 0x33);

                TestHelper.AdvanceTicks(cpu, 44);
                cpu.IntLine = true; // LDIRの最後のプレフィクスフェッチ中に割り込みを発生させる
                TestHelper.AdvanceTicks(cpu, 13);

                // 割り込み処理で 0x0038 にジャンプする
                TestHelper.AdvanceTicks(cpu, 13);
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0038, r: 0x07);

                // LDIRの次のアドレスが詰まれる
                TestHelper.AssertMemory(cpu, 0xfffe, [0x02, 0x01]);
                Assert.Equal(0xfffe, cpu.State.SP);

                // 転送が最後まで終わった状態になっている
                TestHelper.AssertMemory(cpu, 0x1000, [0x11, 0x22, 0x33]);
                Assert.Equal(0x0000, cpu.State.BC);
                Assert.Equal(0x1003, cpu.State.DE);
                Assert.Equal(0x2003, cpu.State.HL);
            }

            [Theory]
            [InlineData(0x57)]
            [InlineData(0x5f)]
            public void Im1AndLdAIR_FollowedImmediatelyByInterrupt_ResetsPVFlag(byte code)
            {
                var cpu = TestHelper.CreateCpu([0xed, code], init: c =>
                {
                    c.State.IM = InterruptMode.IM1;
                    c.State.IFF1 = true;
                    c.State.IFF2 = true;
                });

                TestHelper.AdvanceTicks(cpu, 8);
                cpu.IntLine = true; // LD A, I / LD A, R の最後の1Tステートで割り込みを発生させる
                TestHelper.AdvanceTicks(cpu, 1);

                // 割り込み処理移行時にPVフラグがリセット
                Assert.Equal(!Z80Cpu.IsNmos, cpu.State.ParityOverflow);
            }

            [Theory]
            [InlineData(0x57)]
            [InlineData(0x5f)]
            public void Im1AndLdAIR_FollowedByNopThenInterrupt_PreservesPVFlag(byte code)
            {
                var cpu = TestHelper.CreateCpu([0xed, code, 0x00], init: c =>
                {
                    c.State.IM = InterruptMode.IM1;
                    c.State.IFF1 = true;
                    c.State.IFF2 = true;
                });

                TestHelper.AdvanceTicks(cpu, 12);
                cpu.IntLine = true; // LD A, I の次の NOP の最後の1Tステートで割り込みを発生させる
                TestHelper.AdvanceTicks(cpu, 1);

                // 割り込み処理移行時にPVフラグがリセットされない
                Assert.True(cpu.State.ParityOverflow);
            }

            [Theory]
            [InlineData(0x57)]
            [InlineData(0x5f)]
            public void NmiAndLdAIR_PreservesPVFlag(byte code)
            {
                var cpu = TestHelper.CreateCpu([0xed, code], init: c =>
                {
                    c.State.IFF2 = true;
                });

                TestHelper.AdvanceTicks(cpu, 8);
                cpu.RequestNmi(); // LD A, I の最後の1Tステートで割り込みを発生させる
                TestHelper.AdvanceTicks(cpu, 1);

                Assert.True(cpu.State.ParityOverflow);
            }
        }
    }
}
