namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterExchangeBlockTransferSearch(OpcodeEntry[] table)
            {
                // EX DE, HL
                Register(
                    table,
                    new OpcodeEntry(0xeb, 4, [], static c => (c._state.DE, c._state.HL) = (c._state.HL, c._state.DE))
                );

                // EX AF, AF'
                Register(
                    table,
                    new OpcodeEntry(0x08, 4, [], static c =>
                        (c._state.AF, c._state.AltAF) = (c._state.AltAF, c._state.AF)
                    )
                );

                // EXX
                Register(table, new OpcodeEntry(0xd9, 4, [], static c =>
                    {
                        (c._state.BC, c._state.AltBC) = (c._state.AltBC, c._state.BC);
                        (c._state.DE, c._state.AltDE) = (c._state.AltDE, c._state.DE);
                        (c._state.HL, c._state.AltHL) = (c._state.AltHL, c._state.HL);
                    }));

                // EX (SP), HL
                Register(
                    table,
                    new OpcodeEntry(
                        0xe3,
                        4,
                        [
                            Read(static c => c._state.SP, static c => c._state.Z = c._data),
                            Read(static c => (ushort)(c._state.SP + 1), static c => c._state.W = c._data, 4),
                            Write(static c => (ushort)(c._state.SP + 1), static c => c._state.H),
                            Write(
                                static c => c._state.SP,
                                static c => c._state.L,
                                static c => c._state.HL = c._state.WZ,
                                5
                            ),
                        ]
                    )
                );
            }

            private static void RegisterEdPrefixExchangeBlockTransferSearch(OpcodeEntry[] table)
            {
                // LDI
                RegisterBlockTransfer(table, 0xa0, static c => c._state.HL++, static c => c._state.DE++);

                // LDIR
                RegisterBlockTransfer(table, 0xb0, static c => c._state.HL++, static c => c._state.DE++, repeat: true);

                // LDD
                RegisterBlockTransfer(table, 0xa8, static c => c._state.HL--, static c => c._state.DE--);

                // LDDR
                RegisterBlockTransfer(table, 0xb8, static c => c._state.HL--, static c => c._state.DE--, repeat: true);

                // CPI
                RegisterSearch(table, 0xa1, static c => c._state.HL++, static c => c._state.WZ++);

                // CPIR
                RegisterSearch(table, 0xb1, static c => c._state.HL++, static c => c._state.WZ++, repeat: true);

                // CPD
                RegisterSearch(table, 0xa9, static c => c._state.HL--, static c => c._state.WZ--);

                // CPDR
                RegisterSearch(table, 0xb9, static c => c._state.HL--, static c => c._state.WZ--, repeat: true);
            }

            private static void RegisterIndexRegisterExchangeBlockTransferSearch(
                OpcodeEntry[] table,
                Register16 register
            )
            {
                // EX (SP), IX
                // EX (SP), IY
                Register(
                    table,
                    new OpcodeEntry(
                        0xe3,
                        4,
                        [
                            Read(static c => c._state.SP, static c => c._state.Z = c._data),
                            Read(static c => (ushort)(c._state.SP + 1), static c => c._state.W = c._data, 4),
                            Write(static c => (ushort)(c._state.SP + 1), c => c._state.GetRegisterHigh(register)),
                            Write(
                                static c => c._state.SP,
                                c => c._state.GetRegisterLow(register),
                                c => c._state.SetRegister(register, c._state.WZ),
                                5
                            ),
                        ]
                    )
                );
            }

            private static void AddMachineCycleForRepeat(List<MicroCycle> mc)
            {
                mc.Add(
                    Internal(5, c =>
                    {
                        c._state.PC -= 2;
                        c._state.WZ = (ushort)(c._state.PC + 1);
                        c.ApplyXyFlags(c._state.W); // PC+1の上位バイト
                    })
                );
            }

            private static void RegisterBlockTransfer(
                OpcodeEntry[] table,
                byte opCode,
                Action<Z80Cpu> setNextHl,
                Action<Z80Cpu> setNextDe,
                bool repeat = false
            )
            {
                var mc = new List<MicroCycle>
                {
                    Read(static c => c._state.HL, setNextHl),
                    Write(
                        static c => c._state.DE,
                        done: c =>
                        {
                            setNextDe(c);
                            c._state.BC--;
                            c.ApplyBlockTransferFlags();
                            if (repeat && c._state.BC == 0)
                            {
                                c.FinishInstruction();
                            }
                        },
                        t: 5
                    ),
                };
                if (repeat)
                {
                    AddMachineCycleForRepeat(mc);
                }

                Register(table, new OpcodeEntry(opCode, 4, [.. mc]));
            }

            private static void RegisterSearch(
                OpcodeEntry[] table,
                byte opCode,
                Action<Z80Cpu> setNextHl,
                Action<Z80Cpu> setNextWz,
                bool repeat = false
            )
            {
                var mc = new List<MicroCycle>
                {
                    Read(static c => c._state.HL, setNextHl),
                    Internal(5, c =>
                    {
                        setNextWz(c);
                        c._state.BC--;
                        c.ApplySearchFlags();
                        if (repeat && (c._state.BC == 0 || c._state.A == c._data))
                        {
                            c.FinishInstruction();
                        }
                    }),
                };
                if (repeat)
                {
                    AddMachineCycleForRepeat(mc);
                }

                Register(table, new OpcodeEntry(opCode, 4, [.. mc]));
            }
        }
    }
}
