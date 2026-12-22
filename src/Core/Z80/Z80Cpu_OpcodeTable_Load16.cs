namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterLoad16(OpcodeEntry[] table)
            {
                foreach (var register in Enum.GetValues<Register16>())
                {
                    // LD dd, nn
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x01 | ((byte)register << 4)),
                            4,
                            [
                                ReadImmediate(c => c._state.SetRegisterLow(register, c._data)),
                                ReadImmediate(c => c._state.SetRegisterHigh(register, c._data)),
                            ]
                        )
                    );
                }

                foreach (var register in Enum.GetValues<StackRegister16>())
                {
                    // PUSH qq
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc5 | ((byte)register << 4)),
                            5,
                            [.. Push(c => c._state.GetRegisterHigh(register), c => c._state.GetRegisterLow(register))]
                        )
                    );

                    // POP qq
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc1 | ((byte)register << 4)),
                            4,
                            [
                                .. Pop(
                                    c => c._state.SetRegisterLow(register, c._data),
                                    c => c._state.SetRegisterHigh(register, c._data)
                                ),
                            ]
                        )
                    );
                }

                // LD HL, (nn)
                Register(
                    table,
                    new OpcodeEntry(
                        0x2a,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(static c => c._state.W = c._data),
                            Read(
                                static c => c._state.WZ,
                                static c =>
                                {
                                    c._state.L = c._data;
                                    c._state.WZ++;
                                }
                            ),
                            Read(static c => c._state.WZ, static c => c._state.H = c._data),
                        ]
                    )
                );

                // LD (nn), HL
                Register(
                    table,
                    new OpcodeEntry(
                        0x22,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(static c => c._state.W = c._data),
                            Write(static c => c._state.WZ, static c => c._state.L, static c => c._state.WZ++),
                            Write(static c => c._state.WZ, static c => c._state.H),
                        ]
                    )
                );

                // LD SP, HL
                Register(table, new OpcodeEntry(0xf9, 6, [], static c => c._state.SP = c._state.HL));
            }

            private static void RegisterEdPrefixLoad16(OpcodeEntry[] table)
            {
                foreach (var register in Enum.GetValues<Register16>())
                {
                    // LD dd, (nn)
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x4b | ((byte)register << 4)),
                            4,
                            [
                                ReadImmediate(static c => c._state.Z = c._data),
                                ReadImmediate(static c => c._state.W = c._data),
                                Read(
                                    static c => c._state.WZ,
                                    c =>
                                    {
                                        c._state.SetRegisterLow(register, c._data);
                                        c._state.WZ++;
                                    }
                                ),
                                Read(static c => c._state.WZ, c => c._state.SetRegisterHigh(register, c._data)),
                            ]
                        )
                    );

                    // LD (nn), dd
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x43 | ((byte)register << 4)),
                            4,
                            [
                                ReadImmediate(static c => c._state.Z = c._data),
                                ReadImmediate(static c => c._state.W = c._data),
                                Write(
                                    static c => c._state.WZ,
                                    c => c._state.GetRegisterLow(register),
                                    static c => c._state.WZ++
                                ),
                                Write(static c => c._state.WZ, c => c._state.GetRegisterHigh(register)),
                            ]
                        )
                    );
                }
            }

            private static void RegisterIndexRegisterLoad16(OpcodeEntry[] table, IndexRegister indexRegister)
            {
                // LD IX, nn
                // LD IY, nn
                Register(
                    table,
                    new OpcodeEntry(
                        0x21,
                        4,
                        [
                            ReadImmediate(c => c._state.SetIndexLow(indexRegister, c._data)),
                            ReadImmediate(c => c._state.SetIndexHigh(indexRegister, c._data)),
                        ]
                    )
                );

                // LD SP, IX
                // LD SP, IY
                Register(table, new OpcodeEntry(0xf9, 6, [], c => c._state.SP = c._state.GetIndex(indexRegister)));

                // POP IX
                // POP IY
                Register(
                    table,
                    new OpcodeEntry(
                        0xe1,
                        4,
                        [
                        .. Pop(
                            c => c._state.SetIndexLow(indexRegister, c._data),
                            c => c._state.SetIndexHigh(indexRegister, c._data)
                        ),
                        ]
                    )
                 );

                // PUSH IX
                // PUSH IY
                Register(
                    table,
                    new OpcodeEntry(
                        0xe5,
                        5,
                        [
                            .. Push(
                                c => c._state.GetIndexHigh(indexRegister),
                                c => c._state.GetIndexLow(indexRegister)
                            ),
                        ]
                    )
                );
            }
        }
    }
}
