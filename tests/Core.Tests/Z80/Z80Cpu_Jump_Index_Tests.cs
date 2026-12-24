using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_Jump_Index_Tests
        {
            [Theory]
            [InlineData(0xdd, Register16.IX, 0x4321)] // JP (IX)
            [InlineData(0xfd, Register16.IY, 0xffff)] // JP (IY)
            public void JumpIndex_CompletesInFourTStates_AndLoadsPcFromIndex(
                byte prefix,
                Register16 register,
                ushort address
            )
            {
                var ixValue = (ushort)(register == Register16.IX ? address : 0x5678);
                var iyValue = (ushort)(register == Register16.IY ? address : 0x9abc);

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
