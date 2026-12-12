namespace RetroEmu
{
    namespace Core.Z80
    {
        public readonly record struct OpcodeEntry(
            byte Opcode,
            int FetchTStates,
            Action<Z80Cpu> Execute
        );

        public partial class Z80Cpu
        {
            private static readonly OpcodeEntry[] MainOpcodeTable = BuildMainOpcodeTable();

            private static OpcodeEntry[] BuildMainOpcodeTable()
            {
                var table = new OpcodeEntry[256];

                for (var i = 0; i < table.Length; i++)
                {
                    var unimplemented = (byte)i;
                    table[i] = new OpcodeEntry(unimplemented, 4, cpu =>
                        cpu.HandleUnimplementedOpcode(unimplemented)
                    );
                }

                // NOP
                Register(table, new OpcodeEntry(0x00, 4, static cpu => cpu.ExecuteNop()));

                foreach (Register8 register in Enum.GetValues<Register8>())
                {
                    // LD r, r'
                    foreach (Register8 secondRegister in Enum.GetValues<Register8>())
                    {
                        Register(
                            table,
                            new OpcodeEntry(
                                (byte)(0x40 | (byte)register << 3 | (byte)secondRegister),
                                4,
                                cpu => cpu.ExecuteLdRegReg(register, secondRegister)
                            )
                        );
                    }

                    // LD r, n
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x06 | (byte)register << 3), 4, cpu =>
                            cpu.BeginLdRegImm8(register)
                        )
                    );

                    // LD r, (HL)
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x46 | (byte)register << 3), 4, cpu =>
                            cpu.BeginLdRegIndirectHl(register)
                        )
                    );

                    // LD (HL), r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x70 | (byte)register), 4, cpu =>
                            cpu.BeginLdIndirectHlReg(register)
                        )
                    );

                    // ADD A, r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x80 | (byte)register), 4, cpu =>
                            cpu.ExecuteAddReg(register)
                        )
                    );

                    // ADC A, r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x88 | (byte)register), 4, cpu =>
                            cpu.ExecuteAdcReg(register)
                        )
                    );

                    // SUB r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x90 | (byte)register), 4, cpu =>
                            cpu.ExecuteSubReg(register)
                        )
                    );

                    // SBC A, r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x98 | (byte)register), 4, cpu =>
                            cpu.ExecuteSbcReg(register)
                        )
                    );

                    // AND r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xa0 | (byte)register), 4, cpu =>
                            cpu.ExecuteAndReg(register)
                        )
                    );

                    // OR r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xb0 | (byte)register), 4, cpu =>
                            cpu.ExecuteOrReg(register)
                        )
                    );

                    // XOR r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xa8 | (byte)register), 4, cpu =>
                            cpu.ExecuteXorReg(register)
                        )
                    );

                    // CP r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xb8 | (byte)register), 4, cpu =>
                            cpu.ExecuteCpReg(register)
                        )
                    );

                    // INC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x04 | (byte)register << 3), 4, cpu =>
                            cpu.ExecuteIncReg(register)
                        )
                    );

                    // DEC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x05 | (byte)register << 3), 4, cpu =>
                            cpu.ExecuteDecReg(register)
                        )
                    );
                }

                // LD (HL), n
                Register(
                    table,
                    new OpcodeEntry(0x36, 4, static cpu => cpu.BeginLdIndirectHlImm8())
                );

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
