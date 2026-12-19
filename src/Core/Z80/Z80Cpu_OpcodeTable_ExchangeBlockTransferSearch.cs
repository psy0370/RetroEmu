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

                // LDD
                RegisterBlockTransfer(table, 0xa8, static c => c._state.HL--, static c => c._state.DE--);
            }

            private static void RegisterBlockTransfer(
                OpcodeEntry[] table,
                byte opCode,
                Action<Z80Cpu> setNextHl,
                Action<Z80Cpu> setNextDe
            )
            {
                Register(
                    table,
                    new OpcodeEntry(
                        opCode,
                        4,
                        [
                            Read(static c => c._state.HL, setNextHl),
                            Write(
                                static c => c._state.DE,
                                done: c =>
                                {
                                    setNextDe(c);
                                    c._state.BC--;
                                    c.ApplyBlockTransferFlags();
                                },
                                t: 5
                            ),
                        ]
                    )
                );
            }
        }
    }
}
