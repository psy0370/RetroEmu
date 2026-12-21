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
                            (byte)(0x40 | ((byte)register << 3)),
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
                            (byte)(0x41 | ((byte)register << 3)),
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
                RegisterBlockIn(
                    table,
                    0xa2,
                    static c => c._state.HL++,
                    static c => c._state.WZ = (ushort)(c._state.BC + 1),
                    static c => c._data + ((c._state.C + 1) & 0xff)
                );

                // INIR
                RegisterBlockIn(
                    table,
                    0xb2,
                    static c => c._state.HL++,
                    static c => c._state.WZ = (ushort)(c._state.BC + 1),
                    static c => c._data + ((c._state.C + 1) & 0xff),
                    repeat: true
                );

                // IND
                RegisterBlockIn(
                    table,
                    0xaa,
                    static c => c._state.HL--,
                    static c => c._state.WZ = (ushort)(c._state.BC - 1),
                    static c => c._data + ((c._state.C - 1) & 0xff)
                );

                // INDR
                RegisterBlockIn(
                    table,
                    0xba,
                    static c => c._state.HL--,
                    static c => c._state.WZ = (ushort)(c._state.BC - 1),
                    static c => c._data + ((c._state.C - 1) & 0xff),
                    repeat: true
                );

                // OUTI
                RegisterBlockOut(
                    table,
                    0xa3,
                    static c => c._state.HL++,
                    static c => c._state.WZ = (ushort)(c._state.BC + 1),
                    static c => c._data + c._state.L
                );

                // OTIR
                RegisterBlockOut(
                    table,
                    0xb3,
                    static c => c._state.HL++,
                    static c => c._state.WZ = (ushort)(c._state.BC + 1),
                    static c => c._data + c._state.L,
                    repeat: true
                );

                // OUTD
                RegisterBlockOut(
                    table,
                    0xab,
                    static c => c._state.HL--,
                    static c => c._state.WZ = (ushort)(c._state.BC - 1),
                    static c => c._data + c._state.L
                );

                // OTDR
                RegisterBlockOut(
                    table,
                    0xbb,
                    static c => c._state.HL--,
                    static c => c._state.WZ = (ushort)(c._state.BC - 1),
                    static c => c._data + c._state.L,
                    repeat: true
                );
            }

            private static void AddBlockInOutMachineCycleForRepeat(List<MicroCycle> mc)
            {
                mc.Add(
                    Internal(5, c =>
                    {
                        c._state.PC -= 2;
                        c._state.WZ = (ushort)(c._state.PC + 1);
                        c.ApplyBlockInOutRepeatFlags();
                    })
                );
            }

            private static void RegisterBlockIn(
                OpcodeEntry[] table,
                byte opCode,
                Action<Z80Cpu> setNextHl,
                Action<Z80Cpu> setNextWz,
                Func<Z80Cpu, int> calcK,
                bool repeat = false
            )
            {
                var mc = new List<MicroCycle>
                {
                    In(static c => c._state.BC),
                    Write(
                        static c => c._state.HL,
                        done: c =>
                        {
                            setNextWz(c);
                            setNextHl(c);
                            c._state.B--;
                            c.ApplyBlockInOutFlags(calcK(c));
                            if (repeat && c._state.B == 0)
                            {
                                c.FinishInstruction();
                            }
                        }
                    ),
                };
                if (repeat)
                {
                    AddBlockInOutMachineCycleForRepeat(mc);
                }

                Register(table, new OpcodeEntry(opCode, 5, [.. mc]));
            }

            private static void RegisterBlockOut(
                OpcodeEntry[] table,
                byte opCode,
                Action<Z80Cpu> setNextHl,
                Action<Z80Cpu> setNextWz,
                Func<Z80Cpu, int> calcK,
                bool repeat = false
            )
            {
                var mc = new List<MicroCycle>
                {
                    Read(static c => c._state.HL, static c => c._state.B--),
                    Out(
                        static c => c._state.BC,
                        done: c =>
                        {
                            setNextWz(c);
                            setNextHl(c);
                            c.ApplyBlockInOutFlags(calcK(c));
                            if (repeat && c._state.B == 0)
                            {
                                c.FinishInstruction();
                            }
                        }
                    ),
                };
                if (repeat)
                {
                    AddBlockInOutMachineCycleForRepeat(mc);
                }

                Register(table, new OpcodeEntry(opCode, 5, [.. mc]));
            }
        }
    }
}
