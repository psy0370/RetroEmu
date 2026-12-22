namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterArithmetic16(OpcodeEntry[] table)
            {
                foreach (var register in Enum.GetValues<Register16>())
                {
                    // ADD HL, ss
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x09 | ((byte)register << 4)),
                            4,
                            [Internal(4, c => c.ApplyAddHlLow(register)), Internal(3, c => c.ApplyAddHlHigh(register))]
                        )
                    );

                    // INC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x03 | ((byte)register << 4)), 6, [], c =>
                            c._state.SetRegister(register, Increment16(c._state.GetRegister(register)))
                        )
                    );

                    // DEC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x0b | ((byte)register << 4)), 6, [], c =>
                            c._state.SetRegister(register, Decrement16(c._state.GetRegister(register)))
                        )
                    );
                }
            }

            private static void RegisterEdPrefixArithmetic16(OpcodeEntry[] table)
            {
                foreach (var register in Enum.GetValues<Register16>())
                {
                    // ADC HL, ss
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x4a | ((byte)register << 4)),
                            4,
                            [
                                Internal(4, c => c.ApplyAddHlLow(register, withCarry: true)),
                                Internal(3, c =>
                                {
                                    c.ApplyAddHlHigh(register, withOverflow: true);
                                    c.SetValueBasedFlags(c._state.HL);
                                }),
                            ]
                        )
                    );

                    // SBC HL, ss
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x42 | ((byte)register << 4)),
                            4,
                            [
                                Internal(4, c => c.ApplySbcHlLow(register, withCarry: true)),
                                Internal(3, c =>
                                {
                                    c.ApplySbcHlHigh(register);
                                    c.SetValueBasedFlags(c._state.HL);
                                }),
                            ]
                        )
                    );
                }
            }

            private static void RegisterIndexRegisterArithmetic16(OpcodeEntry[] table, IndexRegister indexRegister)
            {
                // INC IX
                // INC IY
                Register(
                    table,
                    new OpcodeEntry(0x23, 6, [], c =>
                        c._state.SetIndex(indexRegister, Increment16(c._state.GetIndex(indexRegister)))
                    )
                );

                // DEC IX
                // DEC IY
                Register(
                    table,
                    new OpcodeEntry(0x2b, 6, [], c =>
                        c._state.SetIndex(indexRegister, Decrement16(c._state.GetIndex(indexRegister)))
                    )
                );
            }
        }
    }
}
