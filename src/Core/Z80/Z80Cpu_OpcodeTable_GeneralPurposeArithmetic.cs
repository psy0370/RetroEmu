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

                // HALT
                Register(table, new OpcodeEntry(0x76, 4, [], static c => c._state.Halted = true));

                // DI
                Register(table, new OpcodeEntry(0xf3, 4, [], static c =>
                    {
                        c._state.IFF1 = false;
                        c._state.IFF2 = false;
                    }));

                // EI
                Register(table, new OpcodeEntry(0xfb, 4, [], static c =>
                    {
                        c._state.IFF1 = true;
                        c._state.IFF2 = true;
                        c._eiExecuting = true;
                    }));
            }

            private static void RegisterEdPrefixGeneralPurposeArithmetic(OpcodeEntry[] table)
            {
                InterruptMode[] modes =
                [
                    InterruptMode.IM0,
                    InterruptMode.IM0,
                    InterruptMode.IM1,
                    InterruptMode.IM2,
                    InterruptMode.IM0,
                    InterruptMode.IM0,
                    InterruptMode.IM1,
                    InterruptMode.IM2,
                ];

                for (var i = 0; i <= 7; i++)
                {
                    // NEG + NEG*
                    Register(table, new OpcodeEntry((byte)(0x44 | (i << 3)), 4, [], static c => c.ApplyNeg()));

                    // IM m + IM m*
                    var im = modes[i];
                    Register(table, new OpcodeEntry((byte)(0x46 | (i << 3)), 4, [], c => c.State.IM = im));
                }
            }
        }
    }
}
