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

                // RLA
                Register(table, new OpcodeEntry(0x17, 4, [], static c => c.ApplyRlA()));

                // RRCA
                Register(table, new OpcodeEntry(0x0f, 4, [], static c => c.ApplyRrcA()));

                // RRA
                Register(table, new OpcodeEntry(0x1f, 4, [], static c => c.ApplyRrA()));
            }
        }
    }
}
