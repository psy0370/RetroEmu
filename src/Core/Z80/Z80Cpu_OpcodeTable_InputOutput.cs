namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterInputOutput(OpcodeEntry[] table)
            {
                // IN A, (n)
                Register(
                    table,
                    new OpcodeEntry(
                        0xdb,
                        4,
                        [
                            ReadImmediate(static c =>
                            {
                                c._state.Z = c._data;
                                c._state.W = c._state.A;
                            }),
                            In(
                                static c => c._state.WZ,
                                static c =>
                                {
                                    c._state.A = c._data;
                                    c._state.WZ++;
                                }
                            ),
                        ]
                    )
                );

                // OUT (n), A
                Register(
                    table,
                    new OpcodeEntry(
                        0xd3,
                        4,
                        [
                            ReadImmediate(static c =>
                            {
                                c._state.Z = c._data;
                                c._state.W = c._state.A;
                            }),
                            Out(
                                static c => c._state.WZ,
                                static c => c._state.A,
                                static c => c._state.Z = (byte)(c._state.Z + 1)
                            ),
                        ]
                    )
                );
            }

            private static void RegisterEdPrefixInputOutput(OpcodeEntry[] table)
            {
                foreach (var register in Enum.GetValues<Register8>())
                {
                    // IN r, (C)
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x40 | (byte)register << 3),
                            4,
                            [
                                In(
                                    static c => c._state.BC,
                                    c =>
                                    {
                                        c._state.WZ = (ushort)(c._state.BC + 1);
                                        c._state.SetRegister(register, c._data);
                                        c.ApplyInFlags(c._data);
                                    }
                                ),
                            ]
                        )
                    );

                    // OUT (C), r
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x41 | (byte)register << 3),
                            4,
                            [
                                Out(
                                    static c => c._state.BC,
                                    c => c._state.GetRegister(register),
                                    static c => c._state.WZ = (ushort)(c._state.BC + 1)
                                ),
                            ]
                        )
                    );
                }

                // IN F, (C)* / IN (C)*
                Register(
                    table,
                    new OpcodeEntry(
                        0x70,
                        4,
                        [
                            In(
                                static c => c._state.BC,
                                static c =>
                                {
                                    c._state.WZ = (ushort)(c._state.BC + 1);
                                    c.ApplyInFlags(c._data);
                                }
                            ),
                        ]
                    )
                );

                // OUT (C),0*
                Register(
                    table,
                    new OpcodeEntry(
                        0x71,
                        4,
                        [
                            Out(
                                static c => c._state.BC,
                                static c => ED71OutValue,
                                static c => c._state.WZ = (ushort)(c._state.BC + 1)
                            ),
                        ]
                    )
                );

                // INI
                Register(
                    table,
                    new OpcodeEntry(
                        0xa2,
                        5,
                        [
                            In(static c => c._state.BC),
                            Write(
                                static c => c._state.HL,
                                done: static c =>
                                {
                                    c._state.WZ = (ushort)(c._state.BC + 1);
                                    c._state.B--;
                                    c._state.HL++;
                                    c.ApplyIniFlags(c._data + ((c._state.C + 1) & 0xff));
                                }
                            ),
                        ]
                    )
                );
            }
        }
    }
}
