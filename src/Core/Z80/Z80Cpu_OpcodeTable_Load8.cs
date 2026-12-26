namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterLoad8(OpcodeEntry[] table)
            {
                foreach (var (code, r) in Z80State.GetRegister8List(RegisterGroup.Default))
                {
                    // LD r, r'
                    foreach (var (code2, rr) in Z80State.GetRegister8List(RegisterGroup.Default))
                    {
                        Register(
                            table,
                            new OpcodeEntry((byte)(0x40 | (code << 3) | code2), 4, [], c =>
                                c._state.SetRegister(r, c._state.GetRegister(rr))
                            )
                        );
                    }

                    // LD r, n
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x06 | (code << 3)),
                            4,
                            [ReadImmediate(c => c._state.SetRegister(r, c._data))]
                        )
                    );

                    // LD r, (HL)
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x46 | (code << 3)),
                            4,
                            [Read(static c => c._state.HL, c => c._state.SetRegister(r, c._data))]
                        )
                    );

                    // LD (HL), r
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x70 | code),
                            4,
                            [Write(static c => c._state.HL, c => c._state.GetRegister(r))]
                        )
                    );
                }

                foreach (var (ss, r) in Z80State.GetRegister16List(RegisterGroup.Default))
                {
                    if (ss <= 0x01)
                    {
                        // LD A, (BC)
                        // LD A, (DE)
                        Register(
                            table,
                            new OpcodeEntry(
                                (byte)(0x0a | (ss << 4)),
                                4,
                                [
                                    Read(
                                        c => c._state.GetRegister(r),
                                        c =>
                                        {
                                            c._state.WZ = (ushort)(c._state.GetRegister(r) + 1);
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
                                (byte)(0x02 | (ss << 4)),
                                4,
                                [
                                    Write(
                                        c => c._state.GetRegister(r),
                                        static c => c._state.A,
                                        c =>
                                        {
                                            c._state.Z = (byte)(c._state.GetRegister(r) + 1);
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

            private static void RegisterIndexRegisterLoad8(OpcodeEntry[] table, Register16 register)
            {
                foreach (var (code, r) in Z80State.GetRegister8List(register))
                {
                    // LD p, p' / LD q, q'
                    foreach (var (code2, rr) in Z80State.GetRegister8List(register))
                    {
                        if (Z80State.IsPartIndexRegister(r) || Z80State.IsPartIndexRegister(rr))
                        {
                            Register(
                                table,
                                new OpcodeEntry((byte)(0x40 | (code << 3) | code2), 4, [], c =>
                                    c._state.SetRegister(r, c._state.GetRegister(rr))
                                )
                            );
                        }
                    }

                    if (Z80State.IsPartIndexRegister(r))
                    {
                        // LD p, n / LD q, n
                        Register(
                            table,
                            new OpcodeEntry(
                                (byte)(0x06 | (code << 3)),
                                4,
                                [ReadImmediate(c => c._state.SetRegister(r, c._data))]
                            )
                        );
                    }
                }

                foreach (var (code, r) in Z80State.GetRegister8List(RegisterGroup.Default))
                {
                    // LD r, (IX+d)
                    // LD r, (IY+d)
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x46 | (code << 3)),
                            4,
                            [
                                .. CalcIndexAddress(register),
                                Read(static c => c._state.WZ, c => c._state.SetRegister(r, c._data)),
                            ]
                        )
                    );

                    // LD (IX+d), r
                    // LD (IY+d), r
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x70 | code),
                            4,
                            [
                                .. CalcIndexAddress(register),
                                Write(static c => c._state.WZ, c => c._state.GetRegister(r)),
                            ]
                        )
                    );
                }

                // LD (IX+d), n
                // LD (IY+d), n
                Register(
                    table,
                    new OpcodeEntry(
                        0x36,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(
                                c =>
                                {
                                    c._state.WZ = (ushort)(c._state.GetRegister(register) + (sbyte)c._state.Z);
                                },
                                t: 5
                            ),
                            Write(static c => c._state.WZ),
                        ]
                    )
                );
            }
        }
    }
}
