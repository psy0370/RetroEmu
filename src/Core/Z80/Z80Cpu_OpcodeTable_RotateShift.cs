namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterRotateShift(OpcodeEntry[] table)
            {
                // RLCA
                Register(table, new OpcodeEntry(0x07, 4, [], static c => c.ApplyRlcA()));

                // RRCA
                Register(table, new OpcodeEntry(0x0f, 4, [], static c => c.ApplyRrcA()));

                // RLA
                Register(table, new OpcodeEntry(0x17, 4, [], static c => c.ApplyRlA()));

                // RRA
                Register(table, new OpcodeEntry(0x1f, 4, [], static c => c.ApplyRrA()));
            }

            private static void RegisterCbPrefixRotateShift(OpcodeEntry[] table)
            {
                foreach (var register in Enum.GetValues<Register8>())
                {
                    // RLC r
                    RegisterRotateShiftRegister8(table, 0x00, register, static (c, v) => c.ApplyRlc(v));

                    // RRC r
                    RegisterRotateShiftRegister8(table, 0x08, register, static (c, v) => c.ApplyRrc(v));

                    // RL r
                    RegisterRotateShiftRegister8(table, 0x10, register, static (c, v) => c.ApplyRl(v));

                    // RR r
                    RegisterRotateShiftRegister8(table, 0x18, register, static (c, v) => c.ApplyRr(v));

                    // SLA r
                    RegisterRotateShiftRegister8(table, 0x20, register, static (c, v) => c.ApplySla(v));

                    // SRA r
                    RegisterRotateShiftRegister8(table, 0x28, register, static (c, v) => c.ApplySra(v));

                    // SLL r
                    RegisterRotateShiftRegister8(table, 0x30, register, static (c, v) => c.ApplySll(v));

                    // SRL r
                    RegisterRotateShiftRegister8(table, 0x38, register, static (c, v) => c.ApplySrl(v));
                }
            }

            private static void RegisterRotateShiftRegister8(
                OpcodeEntry[] table,
                byte opBase,
                Register8 register,
                Func<Z80Cpu, byte, byte> apply
            )
            {
                Register(
                    table,
                    new OpcodeEntry((byte)(opBase | (byte)register), 4, [], c =>
                        c._state.SetRegister(register, apply(c, c._state.GetRegister(register)))
                    )
                );
            }
        }
    }
}
