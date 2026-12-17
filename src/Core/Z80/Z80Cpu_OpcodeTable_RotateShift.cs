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
                RegisterModify8(table, 0x00, static (c, v) => c.ApplyRlc(v));

                // RRC r
                // RRC (HL)
                RegisterModify8(table, 0x08, static (c, v) => c.ApplyRrc(v));

                // RL r
                // RL (HL)
                RegisterModify8(table, 0x10, static (c, v) => c.ApplyRl(v));

                // RR r
                // RR (HL)
                RegisterModify8(table, 0x18, static (c, v) => c.ApplyRr(v));

                // SLA r
                // SLA (HL)
                RegisterModify8(table, 0x20, static (c, v) => c.ApplySla(v));

                // SRA r
                // SRA (HL)
                RegisterModify8(table, 0x28, static (c, v) => c.ApplySra(v));

                // SLL r
                // SLL (HL)
                RegisterModify8(table, 0x30, static (c, v) => c.ApplySll(v));

                // SRL r
                // SRL (HL)
                RegisterModify8(table, 0x38, static (c, v) => c.ApplySrl(v));
            }
        }
    }
}
