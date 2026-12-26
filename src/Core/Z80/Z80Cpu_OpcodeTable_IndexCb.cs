namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static readonly MicroCycle[][] IndexCbTailTable = BuildIndexCbTailTable();

            private static MicroCycle[][] BuildIndexCbTailTable()
            {
                var table = new MicroCycle[256][];

                // RLC (IX+d) / RLC (IX+d), B~A*
                // RLC (IY+d) / RLC (IY+d), B~A*
                CbModify8(table, 0x00, static (c, v) => c.ApplyRlc(v));

                // RRC (IX+d) / RRC (IX+d), B~A*
                // RRC (IY+d) / RRC (IY+d), B~A*
                CbModify8(table, 0x08, static (c, v) => c.ApplyRrc(v));

                // RL (IX+d) / RL (IX+d), B~A*
                // RL (IY+d) / RL (IY+d), B~A*
                CbModify8(table, 0x10, static (c, v) => c.ApplyRl(v));

                // RR (IX+d) / RR (IX+d), B~A*
                // RR (IY+d) / RR (IY+d), B~A*
                CbModify8(table, 0x18, static (c, v) => c.ApplyRr(v));

                // SLA (IX+d) / SLA (IX+d), B~A*
                // SLA (IY+d) / SLA (IY+d), B~A*
                CbModify8(table, 0x20, static (c, v) => c.ApplySla(v));

                // SRA (IX+d) / SRA (IX+d), B~A*
                // SRA (IY+d) / SRA (IY+d), B~A*
                CbModify8(table, 0x28, static (c, v) => c.ApplySra(v));

                // SLL (IX+d) / SLL (IX+d), B~A*
                // SLL (IY+d) / SLL (IY+d), B~A*
                CbModify8(table, 0x30, static (c, v) => c.ApplySll(v));

                // SRL (IX+d) / SRL (IX+d), B~A*
                // SRL (IY+d) / SRL (IY+d), B~A*
                CbModify8(table, 0x38, static (c, v) => c.ApplySrl(v));

                // BIT b, (IX+d) / BIT b, (IX+d)*
                // BIT b, (IY+d) / BIT b, (IY+d)*
                CbBit(table, 0x40, static (c, b, v, u) => c.ApplyBit(b, v, u));

                for (var bit = 0; bit <= 7; bit++)
                {
                    var b = bit;

                    // RES b, (IX+d) / RES b, (IX+d), B~A*
                    // RES b, (IY+d) / RES b, (IY+d), B~A*
                    CbModify8(table, (byte)(0x80 | (b << 3)), (c, v) => ApplyReset(b, v));

                    // SET b, (IX+d) / SET b, (IX+d), B~A*
                    // SET b, (IY+d) / SET b, (IY+d), B~A*
                    CbModify8(table, (byte)(0xc0 | (b << 3)), (c, v) => ApplySet(b, v));
                }

                return table;
            }

            private static void CbModify8(MicroCycle[][] table, byte opBase, Func<Z80Cpu, byte, byte> apply)
            {
                foreach (var (code, r) in Z80State.GetRegister8List(RegisterGroup.Default))
                {
                    table[opBase | code] = [
                        Read(static c => c._state.WZ, t: 4),
                        Write(static c => c._state.WZ, c => apply(c, c._data), c => c._state.SetRegister(r, c._data)),
                    ];
                }

                table[opBase | 0x06] = [
                    Read(static c => c._state.WZ, t: 4),
                    Write(c => c._state.WZ, c => apply(c, c._data)),
                ];
            }

            private static void CbBit(MicroCycle[][] table, byte opBase, Action<Z80Cpu, int, byte, byte> apply)
            {
                for (var bit = 0; bit <= 7; bit++)
                {
                    var b = bit;

                    for (var r = 0; r <= 7; r++)
                    {
                        table[opBase | (b << 3) | r] = [
                            Read(
                                static c => c._state.WZ,
                                c => apply(c, b, c._data, c._state.W),
                                t: 4),
                        ];
                    }
                }
            }
        }
    }
}
