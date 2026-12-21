namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterLoad8(OpcodeEntry[] table)
            {
                foreach (var dstReg in Enum.GetValues<Register8>())
                {
                    // LD r, r'
                    foreach (var srcReg in Enum.GetValues<Register8>())
                    {
                        Register(
                            table,
                            new OpcodeEntry((byte)(0x40 | ((byte)dstReg << 3) | (byte)srcReg), 4, [], c =>
                                c._state.SetRegister(dstReg, c._state.GetRegister(srcReg))
                            )
                        );
                    }
                }

                foreach (var register in Enum.GetValues<Register8>())
                {
                    // LD r, n
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x06 | ((byte)register << 3)),
                            4,
                            [ReadImmediate(c => c._state.SetRegister(register, c._data))]
                        )
                    );

                    // LD r, (HL)
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x46 | ((byte)register << 3)),
                            4,
                            [Read(static c => c._state.HL, c => c._state.SetRegister(register, c._data))]
                        )
                    );

                    // LD (HL), r
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x70 | (byte)register),
                            4,
                            [Write(static c => c._state.HL, c => c._state.GetRegister(register))]
                        )
                    );
                }

                foreach (var register in Enum.GetValues<Register16>())
                {
                    if (register <= Register16.DE)
                    {
                        // LD A, (BC)
                        // LD A, (DE)
                        Register(
                            table,
                            new OpcodeEntry(
                                (byte)(0x0a | ((byte)register << 4)),
                                4,
                                [
                                    Read(
                                        c => c._state.GetRegister(register),
                                        c =>
                                        {
                                            c._state.WZ = (ushort)(c._state.GetRegister(register) + 1);
                                            c._state.A = c._data;
                                        }
                                    ),
                                ]
                            )
                        );

                        // LD (BC), A
                        // LD (DE), A
                        Register(
                            table,
                            new OpcodeEntry(
                                (byte)(0x02 | ((byte)register << 4)),
                                4,
                                [
                                    Write(
                                        c => c._state.GetRegister(register),
                                        static c => c._state.A,
                                        c =>
                                        {
                                            c._state.Z = (byte)(c._state.GetRegister(register) + 1);
                                            c._state.W = c._state.A;
                                        }
                                    ),
                                ]
                            )
                        );
                    }
                }

                // LD (HL), n
                Register(table, new OpcodeEntry(0x36, 4, [ReadImmediate(), Write(static c => c._state.HL)]));

                // LD A, (nn)
                Register(
                    table,
                    new OpcodeEntry(
                        0x3a,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(static c => c._state.W = c._data),
                            Read(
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

                // LD (nn), A
                Register(
                    table,
                    new OpcodeEntry(
                        0x32,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(static c => c._state.W = c._data),
                            Write(
                                static c => c._state.WZ,
                                static c => c._state.A,
                                static c =>
                                {
                                    c._state.Z = (byte)(c._state.WZ + 1);
                                    c._state.W = c._state.A;
                                }
                            ),
                        ]
                    )
                );
            }

            private static void RegisterEdPrefixLoad8(OpcodeEntry[] table)
            {
                // LD A, I
                Register(table, new OpcodeEntry(0x57, 5, [], static c => c.ApplyLdAIR(c._state.I)));

                // LD A, R
                Register(table, new OpcodeEntry(0x5f, 5, [], static c => c.ApplyLdAIR(c._state.R)));

                // LD I, A
                Register(table, new OpcodeEntry(0x47, 5, [], static c => c._state.I = c._state.A));

                // LD R, A
                Register(table, new OpcodeEntry(0x4f, 5, [], static c => c._state.R = c._state.A));
            }
        }
    }
}
