namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterJump(OpcodeEntry[] table)
            {
                foreach (var condition in Enum.GetValues<Condition>())
                {
                    // JP cc, nn
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc2 | ((byte)condition << 3)),
                            4,
                            [
                                ReadImmediate(static c => c._state.Z = c._data),
                                ReadImmediate(c => c.ApplyJump(condition)),
                            ]
                        )
                    );

                    // JR cc, e
                    if (condition <= Condition.Carry)
                    {
                        Register(
                            table,
                            new OpcodeEntry(
                                (byte)(0x20 | ((byte)condition << 3)),
                                4,
                                [
                                    ReadImmediate(c => c.FinishUnless(condition)),
                                    Internal(5, static c => c.ApplyJumpRelative()),
                                ]
                            )
                        );
                    }
                }

                // JP nn
                Register(
                    table,
                    new OpcodeEntry(
                        0xc3,
                        4,
                        [ReadImmediate(static c => c._state.Z = c._data), ReadImmediate(static c => c.ApplyJump())]
                    )
                );

                // JR e
                Register(
                    table,
                    new OpcodeEntry(0x18, 4, [ReadImmediate(), Internal(5, static c => c.ApplyJumpRelative())])
                );

                // JP (HL)
                Register(table, new OpcodeEntry(0xe9, 4, [], static c => c._state.PC = c._state.HL));

                // DJNZ e
                Register(
                    table,
                    new OpcodeEntry(
                        0x10,
                        5,
                        [
                            ReadImmediate(static c =>
                            {
                                if (c._state.B == 0)
                                {
                                    c.FinishInstruction();
                                }
                            }),
                            Internal(5, static c => c.ApplyJumpRelative()),
                        ],
                        static c => c._state.B--
                    )
                );
            }

            private static void RegisterIndexRegisterJump(OpcodeEntry[] table, IndexRegister indexRegister)
            {
                // JP (IX)
                // JP (IY)
                Register(table, new OpcodeEntry(0xe9, 4, [], c => c._state.PC = c._state.GetIndex(indexRegister)));
            }
        }
    }
}
