namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterCallReturn(OpcodeEntry[] table)
            {
                foreach (var condition in Enum.GetValues<Condition>())
                {
                    // CALL cc, nn
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc4 | ((byte)condition << 3)),
                            4,
                            [
                                ReadImmediate(static c => c._state.Z = c._data),
                                ReadImmediate(c =>
                                {
                                    c._state.W = c._data;
                                    c.FinishUnless(condition);
                                }),
                                Internal(1),
                                .. Push(
                                    static c => c._state.PCH,
                                    static c => c._state.PCL,
                                    static c => c._state.PC = c._state.WZ
                                ),
                            ]
                        )
                    );

                    // RET cc
                    RegisterReturn(table, (byte)(0xc0 | ((byte)condition << 3)), c => c.FinishUnless(condition), 5);
                }

                for (var t = 0; t <= 7; t++)
                {
                    var p = t << 3;

                    // RST p
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc7 | p),
                            5,
                            [
                                .. Push(
                                    static c => c._state.PCH,
                                    static c => c._state.PCL,
                                    c =>
                                    {
                                        c._state.WZ = (ushort)p;
                                        c._state.PC = c._state.WZ;
                                    }
                                ),
                            ]
                        )
                    );
                }

                // CALL nn
                Register(
                    table,
                    new OpcodeEntry(
                        0xcd,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(static c => c._state.W = c._data, 4),
                            .. Push(
                                static c => c._state.PCH,
                                static c => c._state.PCL,
                                static c => c._state.PC = c._state.WZ
                            ),
                        ]
                    )
                );

                // RET
                RegisterReturn(table, 0xc9);
            }

            private static void RegisterEdPrefixCallReturn(OpcodeEntry[] table)
            {
                // RETI
                RegisterReturn(table, 0x4d, static c =>
                    {
                        c.OnReti?.Invoke();
                        c._state.IFF1 = c._state.IFF2;
                    }
                );

                byte[] retnOpCodes = [0x45, 0x55, 0x5d, 0x65, 0x6d, 0x75, 0x7d];
                foreach (var opCode in retnOpCodes)
                {
                    RegisterReturn(table, opCode, static c => c._state.IFF1 = c._state.IFF2);
                }
            }

            private static void RegisterReturn(
                OpcodeEntry[] table,
                byte opCode,
                Action<Z80Cpu>? action = null,
                int fetchTStates = 4
            )
            {
                Register(
                    table,
                    new OpcodeEntry(
                        opCode,
                        fetchTStates,
                        [
                            .. Pop(
                                static c => c._state.Z = c._data,
                                static c =>
                                {
                                    c._state.W = c._data;
                                    c._state.PC = c._state.WZ;
                                }
                            ),
                        ],
                        action
                    )
                );
            }
        }
    }
}
