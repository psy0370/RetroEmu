using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_ExchangeBlockTransferSearch_Index_Tests
        {
            [Theory]
            [InlineData(Register16.IX, 0x1234)] // EX (SP), IX
            [InlineData(Register16.IX, 0xffff)]
            [InlineData(Register16.IY, 0x1234)] // EX (SP), IY
            [InlineData(Register16.IY, 0xffff)]
            public void ExchangeIndirectSpIndex_CompletesInTwentyThreeTStates_AndAdvancesPcAndR(
                Register16 register,
                ushort address
            )
            {
                var prefix = (byte)(register == Register16.IX ? 0xdd : 0xfd);

                var bus = new TestBus();
                bus.LoadAt(0x0100, prefix, 0xe3);
                bus.LoadAt(address, 0xff, 0xee);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.HL = 0xfedc;
                cpu.State.IX = 0xba98;
                cpu.State.IY = 0x7654;
                cpu.State.PC = 0x0100;
                cpu.State.SP = address;
                cpu.State.WZ = 0x5a5a;

                // DD/FDプレフィクスをスキップ
                TestHelper.AdvanceTicks(cpu, 4);

                // 5 Tステート目：完了しない
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 1, 4, pc: 0x0101, r: 0x01);
                Assert.Equal(0xfedc, cpu.State.HL);
                Assert.Equal(0xba98, cpu.State.IX);
                Assert.Equal(0x7654, cpu.State.IY);
                Assert.Equal(address, cpu.State.SP);
                Assert.Equal(0x5a5a, cpu.State.WZ);
                Assert.Equal(0xff, bus.ReadByte(address));
                Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));

                // 6〜7 Tステート目：Rが進む
                for (var t = 6; t <= 7; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, t - 4, 4, pc: 0x0101, r: 0x02);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(0xba98, cpu.State.IX);
                    Assert.Equal(0x7654, cpu.State.IY);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 8～10 Tステート目：PCが進んでMemoryReadへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 8, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(0xba98, cpu.State.IX);
                    Assert.Equal(0x7654, cpu.State.IY);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0x5a5a, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 11～14 Tステート目：スタックから下位アドレスの取得が完了し、次のMemoryReadへ遷移
                for (var t = 11; t <= 14; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryRead, t - 11, 4, pc: 0x0102, r: 0x02);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(0xba98, cpu.State.IX);
                    Assert.Equal(0x7654, cpu.State.IY);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0x5aff, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 15～17 Tステート目：スタックから上位アドレスの取得が完了し、MemoryWriteへ遷移
                for (var t = 15; t <= 17; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 15, 3, pc: 0x0102, r: 0x02);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(0xba98, cpu.State.IX);
                    Assert.Equal(0x7654, cpu.State.IY);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0xeeff, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(0xee, bus.ReadByte((ushort)(address + 1)));
                }

                // 18～22 Tステート目：スタックに上位アドレスの書き込みが完了し、次のMemoryWriteへ遷移
                for (var t = 18; t <= 22; t++)
                {
                    TestHelper.AssertCycle(cpu, MachineCycleKind.MemoryWrite, t - 18, 5, pc: 0x0102, r: 0x02);
                    Assert.Equal(0xfedc, cpu.State.HL);
                    Assert.Equal(0xba98, cpu.State.IX);
                    Assert.Equal(0x7654, cpu.State.IY);
                    Assert.Equal(address, cpu.State.SP);
                    Assert.Equal(0xeeff, cpu.State.WZ);
                    Assert.Equal(0xff, bus.ReadByte(address));
                    Assert.Equal(register == Register16.IX ? 0xba : 0x76, bus.ReadByte((ushort)(address + 1)));
                }

                // 23 Tステート目：スタックに下位データの書き込みが完了し、次のOpCodeFetchへ遷移
                TestHelper.AssertCycle(cpu, MachineCycleKind.OpCodeFetch, 0, 4, pc: 0x0102, r: 0x02);
                Assert.Equal(0xfedc, cpu.State.HL);
                Assert.Equal(register == Register16.IX ? 0xeeff : 0xba98, cpu.State.IX);
                Assert.Equal(register == Register16.IY ? 0xeeff : 0x7654, cpu.State.IY);
                Assert.Equal(address, cpu.State.SP);
                Assert.Equal(0xeeff, cpu.State.WZ);
                Assert.Equal(register == Register16.IX ? 0x98 : 0x54, bus.ReadByte(address));
                Assert.Equal(register == Register16.IX ? 0xba : 0x76, bus.ReadByte((ushort)(address + 1)));
            }
        }
    }
}
