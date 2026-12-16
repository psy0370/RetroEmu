namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterArithmetic8(OpcodeEntry[] table)
            {
                foreach (var register in Enum.GetValues<Register8>())
                {
                    // INC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x04 | (byte)register << 3), 4, [], c =>
                            c._state.SetRegister(register, c.ApplyInc8(c._state.GetRegister(register)))
                        )
                    );

                    // DEC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x05 | (byte)register << 3), 4, [], c =>
                            c._state.SetRegister(register, c.ApplyDec8(c._state.GetRegister(register)))
                        )
                    );
                }

                // ADD A, r
                // ADD A, n
                // ADD A, (HL)
                RegisterAlu(table, 0, static (c, v) => c.ApplyAddA(v));

                // ADC A, r
                // ADC A, n
                // ADC A, (HL)
                RegisterAlu(table, 1, static (c, v) => c.ApplyAdcA(v));

                // SUB r
                // SUB n
                // SUB (HL)
                RegisterAlu(table, 2, static (c, v) => c.ApplySubA(v));

                // SBC A, r
                // SBC A, n
                // SBC A, (HL)
                RegisterAlu(table, 3, static (c, v) => c.ApplySbcA(v));

                // AND r
                // AND n
                // AND (HL)
                RegisterAlu(table, 4, static (c, v) => c.ApplyAndA(v));

                // OR r
                // OR n
                // OR (HL)
                RegisterAlu(table, 6, static (c, v) => c.ApplyOrA(v));

                // XOR r
                // XOR n
                // XOR (HL)
                RegisterAlu(table, 5, static (c, v) => c.ApplyXorA(v));

                // CP r
                // CP n
                // CP (HL)
                RegisterAlu(table, 7, static (c, v) => c.ApplyCpA(v));

                // INC (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0x34,
                        4,
                        [
                            Read(static c => c._state.HL),
                            Internal(1, c => c._data = c.ApplyInc8(c._data)),
                            Write(static c => c._state.HL),
                        ]
                    )
                );

                // DEC (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0x35,
                        4,
                        [
                            Read(static c => c._state.HL),
                            Internal(1, c => c._data = c.ApplyDec8(c._data)),
                            Write(static c => c._state.HL),
                        ]
                    )
                );
            }
        }
    }
}
