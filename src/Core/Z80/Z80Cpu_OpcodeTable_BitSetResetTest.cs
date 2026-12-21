namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterBitSetResetTest(OpcodeEntry[] table)
            {
                // BIT b, r
                // BIT b, (HL)
                RegisterBit(table, 0x40, static (c, b, v, u) => c.ApplyBit(b, v, u));

                // SET b, r
                // SET b, (HL)
                RegisterSetReset(table, 0xc0, static (c, b, v) => ApplySet(b, v));

                // RES b, r
                // RES b, (HL)
                RegisterSetReset(table, 0x80, static (c, b, v) => ApplyReset(b, v));
            }

            private static void RegisterBit(OpcodeEntry[] table, byte opBase, Action<Z80Cpu, int, byte, byte> apply)
            {
                for (var bit = 0; bit <= 7; bit++)
                {
                    var b = bit;

                    foreach (var register in Enum.GetValues<Register8>())
                    {
                        Register(
                            table,
                            new OpcodeEntry((byte)(opBase | ((byte)b << 3) | (byte)register), 4, [], c =>
                                apply(c, b, c._state.GetRegister(register), c._state.GetRegister(register))
                            )
                        );
                    }

                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(opBase | ((byte)b << 3) | 6),
                            4,
                            [Read(static c => c._state.HL, c => apply(c, b, c._data, c._state.W), t: 4)]
                        )
                    );
                }
            }

            private static void RegisterSetReset(OpcodeEntry[] table, byte opBase, Func<Z80Cpu, int, byte, byte> apply)
            {
                for (var bit = 0; bit <= 7; bit++)
                {
                    var b = bit;

                    RegisterModify8(table, (byte)(opBase | (b << 3)), (c, v) => apply(c, b, v));
                }
            }
        }
    }
}
