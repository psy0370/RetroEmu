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
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc0 | ((byte)condition << 3)),
                            5,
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
                            c => c.FinishUnless(condition)
                        )
                    );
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
                Register(
                    table,
                    new OpcodeEntry(
                        0xc9,
                        4,
                        [
                            .. Pop(
                                static c => c._state.Z = c._data,
                                static c =>
                                {
                                    c._state.W = c._data;
                                    c._state.PC = c._state.WZ;
                                }
                            ),
                        ]
                    )
                );
            }
        }
    }
}
