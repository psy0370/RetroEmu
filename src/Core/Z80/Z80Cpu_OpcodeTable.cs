namespace RetroEmu
{
    namespace Core.Z80
    {
        public readonly record struct OpcodeEntry(
            byte Opcode,
            int FetchTStates,
            Action<Z80Cpu> Execute);

        public partial class Z80Cpu
        {
            private static readonly OpcodeEntry[] MainOpcodeTable = BuildMainOpcodeTable();

            private static OpcodeEntry[] BuildMainOpcodeTable()
            {
                var table = new OpcodeEntry[256];

                for (var i = 0; i < table.Length; i++)
                {
                    var unimplemented = (byte)i;
                    table[i] = new OpcodeEntry(
                        unimplemented,
                        4,
                        cpu => cpu.HandleUnimplementedOpcode(unimplemented));
                }

                // NOP
                Register(table, new OpcodeEntry(0x00, 4, static cpu => cpu.ExecuteNop()));

                foreach (Register8 dstReg in Enum.GetValues<Register8>())
                {
                    // LD r, r'
                    foreach (Register8 srcReg in Enum.GetValues<Register8>())
                    {
                        Register(table, new OpcodeEntry(
                            (byte)(0x40 | (byte)dstReg << 3 | (byte)srcReg),
                             4,
                              cpu => cpu.ExecuteLdRegReg(dstReg, srcReg)));
                    }

                    // LD r, n
                    Register(table, new OpcodeEntry(
                        (byte)(0x06 | (byte)dstReg << 3),
                        4,
                        cpu => cpu.BeginLdRegImm8(dstReg)));

                    // LD r, (HL)
                    Register(table, new OpcodeEntry(
                        (byte)(0x46 | (byte)dstReg << 3),
                        4,
                        cpu => cpu.BeginLdRegIndirectHl(dstReg)));

                    // LD (HL), r
                    Register(table, new OpcodeEntry(
                        (byte)(0x70 | (byte)dstReg),
                        4,
                        cpu => cpu.BeginLdIndirectHlReg(dstReg)));

                    // INC r
                    Register(table, new OpcodeEntry(
                        (byte)(0x04 | (byte)dstReg << 3),
                        4,
                        cpu => cpu.ExecuteIncReg(dstReg)));

                    // DEC r
                    Register(table, new OpcodeEntry(
                        (byte)(0x05 | (byte)dstReg << 3),
                        4,
                        cpu => cpu.ExecuteDecReg(dstReg)));
                }

                // LD (HL), n
                Register(table, new OpcodeEntry(0x36, 4, static cpu => cpu.BeginLdIndirectHlImm8()));

                // INC (HL)
                Register(table, new OpcodeEntry(0x34, 4, static cpu => cpu.BeginIncIndirectHl()));

                // DEC (HL)
                Register(table, new OpcodeEntry(0x35, 4, static cpu => cpu.BeginDecIndirectHl()));

                return table;
            }

            private static void Register(OpcodeEntry[] table, OpcodeEntry entry)
            {
                table[entry.Opcode] = entry;
            }
        }
    }
}
