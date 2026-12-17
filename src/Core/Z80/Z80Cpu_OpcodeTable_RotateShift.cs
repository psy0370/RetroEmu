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
                // RLC r
                // RLC (HL)
                RegisterRotateShift(table, 0x00, static (c, v) => c.ApplyRlc(v));

                // RRC r
                // RRC (HL)
                RegisterRotateShift(table, 0x08, static (c, v) => c.ApplyRrc(v));

                // RL r
                // RL (HL)
                RegisterRotateShift(table, 0x10, static (c, v) => c.ApplyRl(v));

                // RR r
                // RR (HL)
                RegisterRotateShift(table, 0x18, static (c, v) => c.ApplyRr(v));

                // SLA r
                // SLA (HL)
                RegisterRotateShift(table, 0x20, static (c, v) => c.ApplySla(v));

                // SRA r
                // SRA (HL)
                RegisterRotateShift(table, 0x28, static (c, v) => c.ApplySra(v));

                // SLL r
                // SLL (HL)
                RegisterRotateShift(table, 0x30, static (c, v) => c.ApplySll(v));

                // SRL r
                // SRL (HL)
                RegisterRotateShift(table, 0x38, static (c, v) => c.ApplySrl(v));
            }

            private static void RegisterRotateShift(OpcodeEntry[] table, byte opBase, Func<Z80Cpu, byte, byte> apply)
            {
                foreach (var register in Enum.GetValues<Register8>())
                {
                    Register(
                        table,
                        new OpcodeEntry((byte)(opBase | (byte)register), 4, [], c =>
                            c._state.SetRegister(register, apply(c, c._state.GetRegister(register)))
                        )
                    );
                }

                Register(
                    table,
                    new OpcodeEntry(
                        (byte)(opBase | 6),
                        4,
                        [Read(static c => c._state.HL, t: 4), Write(static c => c._state.HL, c => apply(c, c._data))]
                    )
                );
            }
        }
    }
}
