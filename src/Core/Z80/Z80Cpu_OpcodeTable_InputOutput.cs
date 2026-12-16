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
        }
    }
}
