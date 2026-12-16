namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterGeneralPurposeArithmetic(OpcodeEntry[] table)
            {
                // NOP
                Register(table, new OpcodeEntry(0x00, 4, []));

                // DAA
                Register(table, new OpcodeEntry(0x27, 4, [], static c => c.ApplyDaa()));

                // CPL
                Register(table, new OpcodeEntry(0x2f, 4, [], static c => c.ApplyCpl()));

                // CCF
                Register(table, new OpcodeEntry(0x3f, 4, [], static c => c.ApplyCcf()));

                // SCF
                Register(table, new OpcodeEntry(0x37, 4, [], static c => c.ApplyScf()));
            }
        }
    }
}
