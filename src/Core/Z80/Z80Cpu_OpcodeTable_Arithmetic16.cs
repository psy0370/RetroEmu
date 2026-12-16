namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterArithmetic16(OpcodeEntry[] table)
            {
                foreach (var register in Enum.GetValues<Register16>())
                {
                    // ADD HL, ss
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x09 | (byte)register << 4),
                            4,
                            [Internal(4, c => c.ApplyAddHlLow(register)), Internal(3, c => c.ApplyAddHlHigh(register))]
                        )
                    );

                    // INC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x03 | (byte)register << 4), 6, [], c =>
                            c._state.SetRegister(register, Increment16(c._state.GetRegister(register)))
                        )
                    );

                    // DEC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x0b | (byte)register << 4), 6, [], c =>
                            c._state.SetRegister(register, Decrement16(c._state.GetRegister(register)))
                        )
                    );
                }
            }
        }
    }
}
