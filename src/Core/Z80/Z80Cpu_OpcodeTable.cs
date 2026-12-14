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

                // NOP
                Register(table, new OpcodeEntry(0x00, 4, static cpu => cpu.ExecuteNop()));

                foreach (var dstReg in Enum.GetValues<Register8>())
                {
                    // LD r, r'
                    foreach (var srcReg in Enum.GetValues<Register8>())
                    {
                        Register(
                            table,
                            new OpcodeEntry(
                                (byte)(0x40 | (byte)dstReg << 3 | (byte)srcReg),
                                4,
                                cpu =>
                                    cpu.ExecuteWithRegister8(srcReg, value =>
                                        cpu._state.SetRegister(dstReg, value)
                                    )
                            )
                        );
                    }
                }

                foreach (var register in Enum.GetValues<Register8>())
                {
                    // LD r, n
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x06 | (byte)register << 3), 4, cpu =>
                            cpu.BeginWithImmediate8(value =>
                                cpu._state.SetRegister(register, value)
                            )
                        )
                    );

                    // LD r, (HL)
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x46 | (byte)register << 3), 4, cpu =>
                            cpu.BeginWithIndirectHl(value =>
                                cpu._state.SetRegister(register, value)
                            )
                        )
                    );

                    // LD (HL), r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x70 | (byte)register), 4, cpu =>
                            cpu.BeginLdIndirectHlRegister(register)
                        )
                    );

                    // ADD A, r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x80 | (byte)register), 4, cpu =>
                            cpu.ExecuteWithRegister8(register, cpu.ApplyAddA)
                        )
                    );

                    // ADC A, r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x88 | (byte)register), 4, cpu =>
                            cpu.ExecuteWithRegister8(register, cpu.ApplyAdcA)
                        )
                    );

                    // SUB r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x90 | (byte)register), 4, cpu =>
                            cpu.ExecuteWithRegister8(register, cpu.ApplySubA)
                        )
                    );

                    // SBC A, r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x98 | (byte)register), 4, cpu =>
                            cpu.ExecuteWithRegister8(register, cpu.ApplySbcA)
                        )
                    );

                    // AND r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xa0 | (byte)register), 4, cpu =>
                            cpu.ExecuteWithRegister8(register, cpu.ApplyAndA)
                        )
                    );

                    // OR r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xb0 | (byte)register), 4, cpu =>
                            cpu.ExecuteWithRegister8(register, cpu.ApplyOrA)
                        )
                    );

                    // XOR r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xa8 | (byte)register), 4, cpu =>
                            cpu.ExecuteWithRegister8(register, cpu.ApplyXorA)
                        )
                    );

                    // CP r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xb8 | (byte)register), 4, cpu =>
                            cpu.ExecuteWithRegister8(register, cpu.ApplyCpA)
                        )
                    );

                    // INC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x04 | (byte)register << 3), 4, cpu =>
                            cpu.ExecuteModifyRegister8(register, cpu.ApplyInc8)
                        )
                    );

                    // DEC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x05 | (byte)register << 3), 4, cpu =>
                            cpu.ExecuteModifyRegister8(register, cpu.ApplyDec8)
                        )
                    );
                }

                foreach (var register in Enum.GetValues<Register16>())
                {
                    // LD dd, nn
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x01 | (byte)register << 4), 4, cpu =>
                            cpu.BeginWithImmediate16(
                                value => cpu._state.SetRegisterLow(register, value),
                                value => cpu._state.SetRegisterHigh(register, value)
                            )
                        )
                    );

                    // ADD HL, ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x09 | (byte)register << 4), 4, cpu =>
                            cpu.BeginAddHl(register)
                        )
                    );

                    // INC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x03 | (byte)register << 4), 6, cpu =>
                            cpu.ExecuteModifyRegister16(register, cpu.Increment16)
                        )
                    );

                    // DEC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x0b | (byte)register << 4), 6, cpu =>
                            cpu.ExecuteModifyRegister16(register, cpu.Decrement16)
                        )
                    );
                }

                foreach (var register in Enum.GetValues<StackRegister16>())
                {
                    // PUSH qq
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xc5 | (byte)register << 4), 5, cpu =>
                            cpu.BeginPushStack(register)
                        )
                    );

                    // POP qq
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xc1 | (byte)register << 4), 4, cpu =>
                            cpu.BeginPopStack(register)
                        )
                    );
                }

                // LD (HL), n
                Register(
                    table,
                    new OpcodeEntry(0x36, 4, static cpu => cpu.BeginLdIndirectHlImmediate8())
                );

                // LD SP, HL
                Register(
                    table,
                    new OpcodeEntry(0xf9, 6, static cpu =>
                        cpu.ExecuteWithRegister16(Register16.HL, value => cpu._state.SP = value)
                    )
                );

                // EX DE, HL
                Register(table, new OpcodeEntry(0xeb, 4, static cpu => cpu.ExecuteExDeHl()));

                // EX AF, AF'
                Register(table, new OpcodeEntry(0x08, 4, static cpu => cpu.ExecuteExAfAltAf()));

                // EXX
                Register(table, new OpcodeEntry(0xd9, 4, static cpu => cpu.ExecuteExx()));

                // ADD A, n
                Register(
                    table,
                    new OpcodeEntry(0xc6, 4, static cpu => cpu.BeginWithImmediate8(cpu.ApplyAddA))
                );

                // ADC A, n
                Register(
                    table,
                    new OpcodeEntry(0xce, 4, static cpu => cpu.BeginWithImmediate8(cpu.ApplyAdcA))
                );

                // SUB n
                Register(
                    table,
                    new OpcodeEntry(0xd6, 4, static cpu => cpu.BeginWithImmediate8(cpu.ApplySubA))
                );

                // SBC A, n
                Register(
                    table,
                    new OpcodeEntry(0xde, 4, static cpu => cpu.BeginWithImmediate8(cpu.ApplySbcA))
                );

                // AND n
                Register(
                    table,
                    new OpcodeEntry(0xe6, 4, static cpu => cpu.BeginWithImmediate8(cpu.ApplyAndA))
                );

                // OR n
                Register(
                    table,
                    new OpcodeEntry(0xf6, 4, static cpu => cpu.BeginWithImmediate8(cpu.ApplyOrA))
                );

                // XOR n
                Register(
                    table,
                    new OpcodeEntry(0xee, 4, static cpu => cpu.BeginWithImmediate8(cpu.ApplyXorA))
                );

                // CP n
                Register(
                    table,
                    new OpcodeEntry(0xfe, 4, static cpu => cpu.BeginWithImmediate8(cpu.ApplyCpA))
                );

                // ADD A, (HL)
                Register(
                    table,
                    new OpcodeEntry(0x86, 4, static cpu => cpu.BeginWithIndirectHl(cpu.ApplyAddA))
                );

                // ADC A, (HL)
                Register(
                    table,
                    new OpcodeEntry(0x8e, 4, static cpu => cpu.BeginWithIndirectHl(cpu.ApplyAdcA))
                );

                // SUB (HL)
                Register(
                    table,
                    new OpcodeEntry(0x96, 4, static cpu => cpu.BeginWithIndirectHl(cpu.ApplySubA))
                );

                // SBC A, (HL)
                Register(
                    table,
                    new OpcodeEntry(0x9e, 4, static cpu => cpu.BeginWithIndirectHl(cpu.ApplySbcA))
                );

                // AND (HL)
                Register(
                    table,
                    new OpcodeEntry(0xa6, 4, static cpu => cpu.BeginWithIndirectHl(cpu.ApplyAndA))
                );

                // OR (HL)
                Register(
                    table,
                    new OpcodeEntry(0xb6, 4, static cpu => cpu.BeginWithIndirectHl(cpu.ApplyOrA))
                );

                // XOR (HL)
                Register(
                    table,
                    new OpcodeEntry(0xae, 4, static cpu => cpu.BeginWithIndirectHl(cpu.ApplyXorA))
                );

                // CP (HL)
                Register(
                    table,
                    new OpcodeEntry(0xbe, 4, static cpu => cpu.BeginWithIndirectHl(cpu.ApplyCpA))
                );

                // INC (HL)
                Register(
                    table,
                    new OpcodeEntry(0x34, 4, static cpu => cpu.BeginModifyIndirectHl(cpu.ApplyInc8))
                );

                // DEC (HL)
                Register(
                    table,
                    new OpcodeEntry(0x35, 4, static cpu => cpu.BeginModifyIndirectHl(cpu.ApplyDec8))
                );

                // DAA
                Register(
                    table,
                    new OpcodeEntry(0x27, 4, static cpu => cpu.ExecuteAccumulatorOp(cpu.ApplyDaa))
                );

                // CPL
                Register(
                    table,
                    new OpcodeEntry(0x2f, 4, static cpu => cpu.ExecuteAccumulatorOp(cpu.ApplyCpl))
                );

                // CCF
                Register(
                    table,
                    new OpcodeEntry(0x3f, 4, static cpu => cpu.ExecuteAccumulatorOp(cpu.ApplyCcf))
                );

                // SCF
                Register(
                    table,
                    new OpcodeEntry(0x37, 4, static cpu => cpu.ExecuteAccumulatorOp(cpu.ApplyScf))
                );

                // RLCA
                Register(
                    table,
                    new OpcodeEntry(0x07, 4, static cpu => cpu.ExecuteAccumulatorOp(cpu.ApplyRlcA))
                );

                // RLA
                Register(
                    table,
                    new OpcodeEntry(0x17, 4, static cpu => cpu.ExecuteAccumulatorOp(cpu.ApplyRlA))
                );

                // RRCA
                Register(
                    table,
                    new OpcodeEntry(0x0f, 4, static cpu => cpu.ExecuteAccumulatorOp(cpu.ApplyRrcA))
                );

                // RRA
                Register(
                    table,
                    new OpcodeEntry(0x1f, 4, static cpu => cpu.ExecuteAccumulatorOp(cpu.ApplyRrA))
                );

                for (var i = 0; i < table.Length; i++)
                {
                    if (table[i].Execute != null)
                    {
                        continue;
                    }

                    var unimplemented = (byte)i;
                    table[i] = new OpcodeEntry(unimplemented, 4, cpu =>
                        cpu.HandleUnimplementedOpcode(unimplemented)
                    );
                }

                return table;
            }

            private static void Register(OpcodeEntry[] table, OpcodeEntry entry)
            {
                if (table[entry.Opcode].Execute is not null)
                    throw new InvalidOperationException($"オペコード重複 0x{entry.Opcode:X2}");

                table[entry.Opcode] = entry;
            }
        }
    }
}
