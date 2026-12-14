namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private readonly record struct OpcodeEntry(
                byte Opcode,
                int FetchTStates,
                MicroCycle[] MicroCycles,
                Action<Z80Cpu>? OnFetch = null
            );

            private readonly record struct MicroCycle(
                MachineCycleKind Kind,
                int TStates,
                Func<Z80Cpu, ushort>? Address = null,
                Func<Z80Cpu, byte>? Value = null,
                Action<Z80Cpu>? Complete = null
            );

            private static MicroCycle Read(
                Func<Z80Cpu, ushort> address,
                Action<Z80Cpu>? done = null,
                int t = 3
            ) => new(MachineCycleKind.MemoryRead, t, Address: address, Complete: done);

            private static MicroCycle Write(
                Func<Z80Cpu, ushort> address,
                Func<Z80Cpu, byte>? value = null,
                int t = 3
            ) => new(MachineCycleKind.MemoryWrite, t, Address: address, Value: value);

            private static MicroCycle Internal(int t, Action<Z80Cpu>? done = null) =>
                new(MachineCycleKind.Internal, t, Complete: done);

            private static readonly OpcodeEntry[] MainOpcodeTable = BuildMainOpcodeTable();

            private static OpcodeEntry[] BuildMainOpcodeTable()
            {
                var table = new OpcodeEntry[256];

                // NOP
                Register(table, new OpcodeEntry(0x00, 4, []));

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
                                [],
                                c => c._state.SetRegister(dstReg, c._state.GetRegister(srcReg))
                            )
                        );
                    }
                }

                foreach (var register in Enum.GetValues<Register8>())
                {
                    // LD r, n
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x06 | (byte)register << 3),
                            4,
                            [
                                Read(
                                    static c => c._state.PC,
                                    c =>
                                    {
                                        c._state.PC++;
                                        c._state.SetRegister(register, c._data);
                                    }
                                ),
                            ]
                        )
                    );

                    // LD r, (HL)
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x46 | (byte)register << 3),
                            4,
                            [
                                Read(
                                    static c => c._state.HL,
                                    c => c._state.SetRegister(register, c._data)
                                ),
                            ]
                        )
                    );

                    // LD (HL), r
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x70 | (byte)register),
                            4,
                            [Write(static c => c._state.HL, c => c._state.GetRegister(register))]
                        )
                    );

                    // ADD A, r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x80 | (byte)register), 4, [], c =>
                            c.ApplyAddA(c._state.GetRegister(register))
                        )
                    );

                    // ADC A, r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x88 | (byte)register), 4, [], c =>
                            c.ApplyAdcA(c._state.GetRegister(register))
                        )
                    );

                    // SUB r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x90 | (byte)register), 4, [], c =>
                            c.ApplySubA(c._state.GetRegister(register))
                        )
                    );

                    // SBC A, r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x98 | (byte)register), 4, [], c =>
                            c.ApplySbcA(c._state.GetRegister(register))
                        )
                    );

                    // AND r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xa0 | (byte)register), 4, [], c =>
                            c.ApplyAndA(c._state.GetRegister(register))
                        )
                    );

                    // OR r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xb0 | (byte)register), 4, [], c =>
                            c.ApplyOrA(c._state.GetRegister(register))
                        )
                    );

                    // XOR r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xa8 | (byte)register), 4, [], c =>
                            c.ApplyXorA(c._state.GetRegister(register))
                        )
                    );

                    // CP r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0xb8 | (byte)register), 4, [], c =>
                            c.ApplyCpA(c._state.GetRegister(register))
                        )
                    );

                    // INC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x04 | (byte)register << 3), 4, [], c =>
                            c._state.SetRegister(
                                register,
                                c.ApplyInc8(c._state.GetRegister(register))
                            )
                        )
                    );

                    // DEC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x05 | (byte)register << 3), 4, [], c =>
                            c._state.SetRegister(
                                register,
                                c.ApplyDec8(c._state.GetRegister(register))
                            )
                        )
                    );
                }

                foreach (var register in Enum.GetValues<Register16>())
                {
                    // LD dd, nn
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x01 | (byte)register << 4),
                            4,
                            [
                                Read(
                                    static c => c._state.PC,
                                    c =>
                                    {
                                        c._state.PC++;
                                        c._state.SetRegisterLow(register, c._data);
                                    }
                                ),
                                Read(
                                    static c => c._state.PC,
                                    c =>
                                    {
                                        c._state.PC++;
                                        c._state.SetRegisterHigh(register, c._data);
                                    }
                                ),
                            ]
                        )
                    );

                    // ADD HL, ss
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x09 | (byte)register << 4),
                            4,
                            [
                                Internal(4, c =>
                                    c._state.L = ApplyAddLow(
                                        c._state.L,
                                        c._state.GetRegisterLow(register),
                                        out c._carry
                                    )
                                ),
                                Internal(3, c =>
                                    c._state.H = c.ApplyAddHigh(
                                        c._state.H,
                                        c._state.GetRegisterHigh(register),
                                        c._carry
                                    )
                                ),
                            ]
                        )
                    );

                    // INC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x03 | (byte)register << 4), 6, [], c =>
                            c._state.SetRegister(
                                register,
                                c.Increment16(c._state.GetRegister(register))
                            )
                        )
                    );

                    // DEC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x0b | (byte)register << 4), 6, [], c =>
                            c._state.SetRegister(
                                register,
                                c.Decrement16(c._state.GetRegister(register))
                            )
                        )
                    );
                }

                foreach (var register in Enum.GetValues<StackRegister16>())
                {
                    // PUSH qq
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc5 | (byte)register << 4),
                            5,
                            [
                                Write(
                                    static c => --c._state.SP,
                                    c => c._state.GetRegisterHigh(register)
                                ),
                                Write(
                                    static c => --c._state.SP,
                                    c => c._state.GetRegisterLow(register)
                                ),
                            ]
                        )
                    );

                    // POP qq
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc1 | (byte)register << 4),
                            4,
                            [
                                Read(
                                    static c => c._state.SP,
                                    c =>
                                    {
                                        c._state.SP++;
                                        c._state.SetRegisterLow(register, c._data);
                                    }
                                ),
                                Read(
                                    static c => c._state.SP,
                                    c =>
                                    {
                                        c._state.SP++;
                                        c._state.SetRegisterHigh(register, c._data);
                                    }
                                ),
                            ]
                        )
                    );
                }

                // LD (HL), n
                Register(
                    table,
                    new OpcodeEntry(
                        0x36,
                        4,
                        [
                            Read(static c => c._state.PC, c => c._state.PC++),
                            Write(static c => c._state.HL),
                        ]
                    )
                );

                // LD SP, HL
                Register(
                    table,
                    new OpcodeEntry(0xf9, 6, [], static c => c._state.SP = c._state.HL)
                );

                // EX DE, HL
                Register(
                    table,
                    new OpcodeEntry(0xeb, 4, [], static c =>
                        (c._state.DE, c._state.HL) = (c._state.HL, c._state.DE)
                    )
                );

                // EX AF, AF'
                Register(
                    table,
                    new OpcodeEntry(0x08, 4, [], static c =>
                        (c._state.AF, c._state.AltAF) = (c._state.AltAF, c._state.AF)
                    )
                );

                // EXX
                Register(table, new OpcodeEntry(0xd9, 4, [], static c =>
                    {
                        (c._state.BC, c._state.AltBC) = (c._state.AltBC, c._state.BC);
                        (c._state.DE, c._state.AltDE) = (c._state.AltDE, c._state.DE);
                        (c._state.HL, c._state.AltHL) = (c._state.AltHL, c._state.HL);
                    }));

                // ADD A, n
                Register(
                    table,
                    new OpcodeEntry(
                        0xc6,
                        4,
                        [
                            Read(
                                static c => c._state.PC,
                                c =>
                                {
                                    c._state.PC++;
                                    c.ApplyAddA(c._data);
                                }
                            ),
                        ]
                    )
                );

                // ADC A, n
                Register(
                    table,
                    new OpcodeEntry(
                        0xce,
                        4,
                        [
                            Read(
                                static c => c._state.PC,
                                c =>
                                {
                                    c._state.PC++;
                                    c.ApplyAdcA(c._data);
                                }
                            ),
                        ]
                    )
                );

                // SUB n
                Register(
                    table,
                    new OpcodeEntry(
                        0xd6,
                        4,
                        [
                            Read(
                                static c => c._state.PC,
                                c =>
                                {
                                    c._state.PC++;
                                    c.ApplySubA(c._data);
                                }
                            ),
                        ]
                    )
                );

                // SBC A, n
                Register(
                    table,
                    new OpcodeEntry(
                        0xde,
                        4,
                        [
                            Read(
                                static c => c._state.PC,
                                c =>
                                {
                                    c._state.PC++;
                                    c.ApplySbcA(c._data);
                                }
                            ),
                        ]
                    )
                );

                // AND n
                Register(
                    table,
                    new OpcodeEntry(
                        0xe6,
                        4,
                        [
                            Read(
                                static c => c._state.PC,
                                c =>
                                {
                                    c._state.PC++;
                                    c.ApplyAndA(c._data);
                                }
                            ),
                        ]
                    )
                );

                // OR n
                Register(
                    table,
                    new OpcodeEntry(
                        0xf6,
                        4,
                        [
                            Read(
                                static c => c._state.PC,
                                c =>
                                {
                                    c._state.PC++;
                                    c.ApplyOrA(c._data);
                                }
                            ),
                        ]
                    )
                );

                // XOR n
                Register(
                    table,
                    new OpcodeEntry(
                        0xee,
                        4,
                        [
                            Read(
                                static c => c._state.PC,
                                c =>
                                {
                                    c._state.PC++;
                                    c.ApplyXorA(c._data);
                                }
                            ),
                        ]
                    )
                );

                // CP n
                Register(
                    table,
                    new OpcodeEntry(
                        0xfe,
                        4,
                        [
                            Read(
                                static c => c._state.PC,
                                c =>
                                {
                                    c._state.PC++;
                                    c.ApplyCpA(c._data);
                                }
                            ),
                        ]
                    )
                );

                // ADD A, (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0x86,
                        4,
                        [Read(static c => c._state.HL, c => c.ApplyAddA(c._data))]
                    )
                );

                // ADC A, (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0x8e,
                        4,
                        [Read(static c => c._state.HL, c => c.ApplyAdcA(c._data))]
                    )
                );

                // SUB (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0x96,
                        4,
                        [Read(static c => c._state.HL, c => c.ApplySubA(c._data))]
                    )
                );

                // SBC A, (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0x9e,
                        4,
                        [Read(static c => c._state.HL, c => c.ApplySbcA(c._data))]
                    )
                );

                // AND (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0xa6,
                        4,
                        [Read(static c => c._state.HL, c => c.ApplyAndA(c._data))]
                    )
                );

                // OR (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0xb6,
                        4,
                        [Read(static c => c._state.HL, c => c.ApplyOrA(c._data))]
                    )
                );

                // XOR (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0xae,
                        4,
                        [Read(static c => c._state.HL, c => c.ApplyXorA(c._data))]
                    )
                );

                // CP (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0xbe,
                        4,
                        [Read(static c => c._state.HL, c => c.ApplyCpA(c._data))]
                    )
                );

                // INC (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0x34,
                        4,
                        [
                            Read(static c => c._state.HL),
                            Internal(1, c => c._data = c.ApplyInc8(c._data)),
                            Write(static c => c._state.HL),
                        ]
                    )
                );

                // DEC (HL)
                Register(
                    table,
                    new OpcodeEntry(
                        0x35,
                        4,
                        [
                            Read(static c => c._state.HL),
                            Internal(1, c => c._data = c.ApplyDec8(c._data)),
                            Write(static c => c._state.HL),
                        ]
                    )
                );

                // DAA
                Register(table, new OpcodeEntry(0x27, 4, [], static c => c.ApplyDaa()));

                // CPL
                Register(table, new OpcodeEntry(0x2f, 4, [], static c => c.ApplyCpl()));

                // CCF
                Register(table, new OpcodeEntry(0x3f, 4, [], static c => c.ApplyCcf()));

                // SCF
                Register(table, new OpcodeEntry(0x37, 4, [], static c => c.ApplyScf()));

                // RLCA
                Register(table, new OpcodeEntry(0x07, 4, [], static c => c.ApplyRlcA()));

                // RLA
                Register(table, new OpcodeEntry(0x17, 4, [], static c => c.ApplyRlA()));

                // RRCA
                Register(table, new OpcodeEntry(0x0f, 4, [], static c => c.ApplyRrcA()));

                // RRA
                Register(table, new OpcodeEntry(0x1f, 4, [], static c => c.ApplyRrA()));

                for (var i = 0; i < table.Length; i++)
                {
                    if (table[i].MicroCycles is not null)
                    {
                        continue;
                    }

                    var unimplemented = (byte)i;
                    table[i] = new OpcodeEntry(unimplemented, 4, [], cpu =>
                        cpu.HandleUnimplementedOpcode(unimplemented)
                    );
                }

                return table;
            }

            private static void Register(OpcodeEntry[] table, OpcodeEntry entry)
            {
                if (table[entry.Opcode].MicroCycles is not null)
                    throw new InvalidOperationException($"オペコード重複 0x{entry.Opcode:X2}");

                table[entry.Opcode] = entry;
            }
        }
    }
}
