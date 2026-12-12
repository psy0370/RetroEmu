using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_IncIndirectHL_Tests
        {
            [Fact]
            public void IncIndirectHl_CompletesInElevenTStates_AndAdvancesPcAndR()
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x34); // INC (HL)
                bus.LoadAt(0x1233, 0xaa, 0xbb, 0xcc);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x12;
                cpu.State.L = 0x34;
                cpu.State.A = 0x77;
                cpu.State.F = 0xff;
                cpu.Reset();

                // 1 Tステート目：完了しない
                cpu.Tick();

                Assert.Equal(0x0000, cpu.State.PC);
                Assert.Equal(0x00, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(1, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(3, cpu.State.RemainingTStates);
                Assert.Equal(0xff, cpu.State.F);
                Assert.Equal(0xbb, bus.ReadByte(0x1234));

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
                    Assert.Equal(0xff, cpu.State.F);
                    Assert.Equal(0xbb, bus.ReadByte(0x1234));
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
                    Assert.Equal(0xff, cpu.State.F);
                    Assert.Equal(0xbb, bus.ReadByte(0x1234));
                }

                // 7 Tステート目：Internalへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.Internal, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(1, cpu.State.RequiredTStates);
                Assert.Equal(1, cpu.State.RemainingTStates);
                Assert.Equal(0xff, cpu.State.F);
                Assert.Equal(0xbb, bus.ReadByte(0x1234));

                // 8～10 Tステート目：フラグレジスタの更新が完了し、MemoryWriteへ遷移
                for (var t = 8; t <= 10; t++)
                {
                    cpu.Tick();

                    Assert.Equal(0x0001, cpu.State.PC);
                    Assert.Equal(0x01, cpu.State.R);
                    Assert.Equal(MachineCycleKind.MemoryWrite, cpu.State.MachineCycle);
                    Assert.Equal(t - 8, cpu.State.ElapsedTStates);
                    Assert.Equal(3, cpu.State.RequiredTStates);
                    Assert.Equal(3 - (t - 8), cpu.State.RemainingTStates);
                    Assert.Equal(0xa9, cpu.State.F);
                    Assert.Equal(0xbb, bus.ReadByte(0x1234));
                }

                // 11 Tステート目：メモリの書き込みが完了し、次のOpCodeFetchへ遷移
                cpu.Tick();

                Assert.Equal(0x0001, cpu.State.PC);
                Assert.Equal(0x01, cpu.State.R);
                Assert.Equal(MachineCycleKind.OpCodeFetch, cpu.State.MachineCycle);
                Assert.Equal(0, cpu.State.ElapsedTStates);
                Assert.Equal(4, cpu.State.RequiredTStates);
                Assert.Equal(4, cpu.State.RemainingTStates);
                Assert.Equal(0x11, cpu.State.B);
                Assert.Equal(0x22, cpu.State.C);
                Assert.Equal(0x33, cpu.State.D);
                Assert.Equal(0x44, cpu.State.E);
                Assert.Equal(0x12, cpu.State.H);
                Assert.Equal(0x34, cpu.State.L);
                Assert.Equal(0x77, cpu.State.A);
                Assert.Equal(0xa9, cpu.State.F);
                Assert.Equal(0xaa, bus.ReadByte(0x1233));
                Assert.Equal(0xbc, bus.ReadByte(0x1234));
                Assert.Equal(0xcc, bus.ReadByte(0x1235));
            }

            public static TheoryData<byte, byte, byte> IncIndirectHlFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00 },
                    { 0x00, 0xff, 0x01 },
                    { 0x07, 0x00, 0x08 },
                    { 0x0e, 0xff, 0x09 },
                    { 0x0f, 0x00, 0x10 },
                    { 0x0f, 0xff, 0x11 },
                    { 0x1f, 0x00, 0x30 },
                    { 0x27, 0xff, 0x29 },
                    { 0x3f, 0x00, 0x10 },
                    { 0x7e, 0xff, 0x29 },
                    { 0x7f, 0x00, 0x94 },
                    { 0x7f, 0xff, 0x95 },
                    { 0x80, 0x00, 0x80 },
                    { 0xfe, 0xff, 0xa9 },
                    { 0xff, 0x00, 0x50 },
                    { 0xff, 0xff, 0x51 },
                };

            [Theory]
            [MemberData(nameof(IncIndirectHlFlagsCases))]
            public void IncIndirectHl_SetsFlags(byte value, byte flags, byte expected)
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, 0x34); // INC (HL)
                bus.LoadAt(0x1234, value);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.HL = 0x1234;
                cpu.State.F = flags;
                cpu.Reset();

                for (var i = 0; i < 11; i++)
                {
                    cpu.Tick();
                }

                Assert.Equal(expected, cpu.State.F);
            }
        }
    }
}
