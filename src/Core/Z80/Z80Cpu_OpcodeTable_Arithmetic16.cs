namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterArithmetic16(OpcodeEntry[] table)
            {
                foreach (var (ss, r) in Z80State.GetRegister16List(Register16Group.Default))
                {
                    // ADD HL, ss
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x09 | (ss << 4)),
                            4,
                            [
                                Internal(4, c => c.ApplyAdd16Low(Register16.HL, c._state.GetRegisterLow(r))),
                                Internal(3, c => c.ApplyAdd16High(Register16.HL, c._state.GetRegisterHigh(r))),
                            ]
                        )
                    );

                    // INC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x03 | (ss << 4)), 6, [], c =>
                            c._state.SetRegister(r, Increment16(c._state.GetRegister(r)))
                        )
                    );

                    // DEC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x0b | (ss << 4)), 6, [], c =>
                            c._state.SetRegister(r, Decrement16(c._state.GetRegister(r)))
                        )
                    );
                }
            }

            private static void RegisterEdPrefixArithmetic16(OpcodeEntry[] table)
            {
                foreach (var (ss, r) in Z80State.GetRegister16List(Register16Group.Default))
                {
                    // ADC HL, ss
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x4a | (ss << 4)),
                            4,
                            [
                                Internal(4, c =>
                                {
                                    c.ApplyAdd16Low(Register16.HL, c._state.GetRegisterLow(r), withCarry: true);
                                }),
                                Internal(3, c =>
                                {
                                    c.ApplyAdd16High(Register16.HL, c._state.GetRegisterHigh(r), withOverflow: true);
                                    c.SetValueBasedFlags(c._state.HL);
                                }),
                            ]
                        )
                    );

                    // SBC HL, ss
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x42 | (ss << 4)),
                            4,
                            [
                                Internal(4, c => c.ApplySbcHlLow(r, withCarry: true)),
                                Internal(3, c =>
                                {
                                    c.ApplySbcHlHigh(r);
                                    c.SetValueBasedFlags(c._state.HL);
                                }),
                            ]
                        )
                    );
                }
            }

            private static void RegisterIndexRegisterArithmetic16(OpcodeEntry[] table, Register16 register)
            {
                foreach (var (pq, r) in Z80State.GetRegister16List(register))
                {
                    // ADD IX, pp
                    // ADD IY, qq
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x09 | (pq << 4)),
                            4,
                            [
                                Internal(4, c => c.ApplyAdd16Low(register, c._state.GetRegisterLow(r))),
                                Internal(3, c => c.ApplyAdd16High(register, c._state.GetRegisterHigh(r))),
                            ]
                        )
                    );
                }

                // INC IX
                // INC IY
                Register(
                    table,
                    new OpcodeEntry(0x23, 6, [], c =>
                        c._state.SetRegister(register, Increment16(c._state.GetRegister(register)))
                    )
                );

                // DEC IX
                // DEC IY
                Register(
                    table,
                    new OpcodeEntry(0x2b, 6, [], c =>
                        c._state.SetRegister(register, Decrement16(c._state.GetRegister(register)))
                    )
                );
            }
        }
    }
}
