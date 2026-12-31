using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class TestHelper
        {
            public static void AssertCycle(
                Z80Cpu cpu,
                MachineCycleKind machineCycle,
                int elapsed,
                int required,
                ushort? pc = null,
                byte? r = null
            )
            {
                cpu.Tick();

                Assert.Equal(machineCycle, cpu.State.MachineCycle);
                Assert.Equal(elapsed, cpu.State.ElapsedTStates);
                Assert.Equal(required, cpu.State.RequiredTStates);
                AssertEqualIfNotNull(pc, cpu.State.PC);
                AssertEqualIfNotNull(r, cpu.State.R);
            }

            public static void AdvanceTicks(Z80Cpu cpu, int tickCount)
            {
                for (var i = 0; i < tickCount; i++)
                {
                    cpu.Tick();
                }
            }

            public static byte CalcR(byte r, int d)
            {
                return (byte)((r & 0x80) | (((r & 0x7f) + d) & 0x7f));
            }

            public static int RunInstruction(Z80Cpu cpu, ushort endPc)
            {
                var ticks = 0;
                do
                {
                    cpu.Tick();
                    ticks++;
                    Assert.True(ticks <= 30, "命令が終わらない");
                }
                while (!(cpu.State.PC == endPc
                    && cpu.State.MachineCycle == MachineCycleKind.OpCodeFetch
                    && cpu.State.ElapsedTStates == 0));

                return ticks;
            }

            public static Z80Cpu CreateCpu(
                byte[] code,
                ushort? address = null,
                byte[]? data = null,
                Action<Z80Cpu>? init = null,
                Action<Z80Cpu>? pre = null
           )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0100, code);
                if (address is { } a && data is { } d)
                {
                    bus.LoadAt(a, d);
                }

                var cpu = new Z80Cpu(bus, bus);
                pre?.Invoke(cpu);
                cpu.Reset();
                cpu.State.B = 0x11;
                cpu.State.C = 0x22;
                cpu.State.D = 0x33;
                cpu.State.E = 0x44;
                cpu.State.H = 0x55;
                cpu.State.L = 0x66;
                cpu.State.A = 0x77;
                cpu.State.F = 0xa5;
                cpu.State.IX = 0x8899;
                cpu.State.IY = 0xaabb;
                cpu.State.WZ = 0xa5a5;
                cpu.State.PC = 0x0100;
                init?.Invoke(cpu);

                return cpu;
            }

            public static void AssertRegister(
                Z80Cpu cpu,
                byte? b = null,
                byte? c = null,
                byte? d = null,
                byte? e = null,
                byte? h = null,
                byte? l = null,
                byte? a = null,
                byte? f = null,
                byte? ixh = null,
                byte? ixl = null,
                byte? iyh = null,
                byte? iyl = null,
                byte? w = null,
                byte? z = null,
                ushort? bc = null,
                ushort? de = null,
                ushort? hl = null,
                ushort? af = null,
                ushort? ix = null,
                ushort? iy = null,
                ushort? wz = null,
                IEnumerable<(Register8 Register, byte Value)>? assignList = null
            )
            {
                var map = assignList?.ToDictionary(x => x.Register, x => x.Value) ?? [];

                if (
                    (bc is not null && (b is not null || c is not null)) ||
                    (de is not null && (d is not null || e is not null)) ||
                    (hl is not null && (h is not null || l is not null)) ||
                    (af is not null && (a is not null || f is not null)) ||
                    (ix is not null && (ixh is not null || ixl is not null)) ||
                    (iy is not null && (iyh is not null || iyl is not null)) ||
                    (wz is not null && (w is not null || z is not null)) ||
                    (assignList?.DistinctBy(x => x.Register).Count() is { } count && count != assignList.Count()) ||
                    (map.ContainsKey(Register8.B) && (b is not null || bc is not null)) ||
                    (map.ContainsKey(Register8.C) && (c is not null || bc is not null)) ||
                    (map.ContainsKey(Register8.D) && (d is not null || de is not null)) ||
                    (map.ContainsKey(Register8.E) && (e is not null || de is not null)) ||
                    (map.ContainsKey(Register8.H) && (h is not null || hl is not null)) ||
                    (map.ContainsKey(Register8.L) && (l is not null || hl is not null)) ||
                    (map.ContainsKey(Register8.A) && (a is not null || af is not null)) ||
                    (map.ContainsKey(Register8.IXH) && (ixh is not null || ix is not null)) ||
                    (map.ContainsKey(Register8.IXL) && (ixl is not null || ix is not null)) ||
                    (map.ContainsKey(Register8.IYH) && (iyh is not null || iy is not null)) ||
                    (map.ContainsKey(Register8.IYL) && (iyl is not null || iy is not null))
                )
                {
                    throw new ArgumentException("両立しないパラメータが指定されました。");
                }

                if (bc is not null)
                {
                    Assert.Equal(bc, cpu.State.BC);
                }
                else
                {
                    Assert.Equal(
                        map.TryGetValue(Register8.B, out var assignedB) ? assignedB : (b ?? 0x11),
                        cpu.State.B
                    );
                    Assert.Equal(
                        map.TryGetValue(Register8.C, out var assignedC) ? assignedC : (c ?? 0x22),
                        cpu.State.C
                    );
                }
                if (de is not null)
                {
                    Assert.Equal(de, cpu.State.DE);
                }
                else
                {
                    Assert.Equal(
                        map.TryGetValue(Register8.D, out var assignedD) ? assignedD : (d ?? 0x33),
                        cpu.State.D
                    );
                    Assert.Equal(
                        map.TryGetValue(Register8.E, out var assignedE) ? assignedE : (e ?? 0x44),
                        cpu.State.E
                    );
                }
                if (hl is not null)
                {
                    Assert.Equal(hl, cpu.State.HL);
                }
                else
                {
                    Assert.Equal(
                        map.TryGetValue(Register8.H, out var assignedH) ? assignedH : (h ?? 0x55),
                        cpu.State.H
                    );
                    Assert.Equal(
                        map.TryGetValue(Register8.L, out var assignedL) ? assignedL : (l ?? 0x66),
                        cpu.State.L
                    );
                }
                if (af is not null)
                {
                    Assert.Equal(af, cpu.State.AF);
                }
                else
                {
                    Assert.Equal(
                        map.TryGetValue(Register8.A, out var assignedA) ? assignedA : (a ?? 0x77),
                        cpu.State.A
                    );
                    Assert.Equal(f ?? 0xa5, cpu.State.F);
                }
                if (ix is not null)
                {
                    Assert.Equal(ix, cpu.State.IX);
                }
                else
                {
                    Assert.Equal(
                        map.TryGetValue(Register8.IXH, out var assignedIxh) ? assignedIxh : (ixh ?? 0x88),
                        cpu.State.IXH
                    );
                    Assert.Equal(
                        map.TryGetValue(Register8.IXL, out var assignedIxl) ? assignedIxl : (ixl ?? 0x99),
                        cpu.State.IXL
                    );
                }
                if (iy is not null)
                {
                    Assert.Equal(iy, cpu.State.IY);
                }
                else
                {
                    Assert.Equal(
                        map.TryGetValue(Register8.IYH, out var assignedIyh) ? assignedIyh : (iyh ?? 0xaa),
                        cpu.State.IYH
                    );
                    Assert.Equal(
                        map.TryGetValue(Register8.IYL, out var assignedIyl) ? assignedIyl : (iyl ?? 0xbb),
                        cpu.State.IYL
                    );
                }
                if (wz is not null)
                {
                    Assert.Equal(wz, cpu.State.WZ);
                }
                else
                {
                    Assert.Equal(w ?? 0xa5, cpu.State.W);
                    Assert.Equal(z ?? 0xa5, cpu.State.Z);
                }
            }

            public static void AssertMemory(Z80Cpu cpu, ushort address, byte[] data)
            {
                var memory = new List<byte>();
                for (var i = 0; i < data.Length; i++)
                {
                    memory.Add(cpu.Memory.ReadByte((ushort)(address + i)));
                }
                Assert.Equal(data, memory);
            }

            private static void AssertEqualIfNotNull<T>(T? expected, T? actual)
            {
                if (expected is not null)
                {
                    Assert.Equal(expected, actual);
                }
            }
        }
    }
}
