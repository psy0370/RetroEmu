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

            private static MicroCycle Read(Func<Z80Cpu, ushort> address, Action<Z80Cpu>? done = null, int t = 3) =>
                new(MachineCycleKind.MemoryRead, t, Address: address, Complete: done);

            private static MicroCycle Write(
                Func<Z80Cpu, ushort> address,
                Func<Z80Cpu, byte>? value = null,
                Action<Z80Cpu>? done = null,
                int t = 3
            ) => new(MachineCycleKind.MemoryWrite, t, Address: address, Value: value, Complete: done);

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
                            new OpcodeEntry((byte)(0x40 | (byte)dstReg << 3 | (byte)srcReg), 4, [], c =>
                                c._state.SetRegister(dstReg, c._state.GetRegister(srcReg))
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
                            [ReadImmediate(c => c._state.SetRegister(register, c._data))]
                        )
                    );

                    // LD r, (HL)
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x46 | (byte)register << 3),
                            4,
                            [Read(static c => c._state.HL, c => c._state.SetRegister(register, c._data))]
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

                    // INC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x04 | (byte)register << 3), 4, [], c =>
                            c._state.SetRegister(register, c.ApplyInc8(c._state.GetRegister(register)))
                        )
                    );

                    // DEC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x05 | (byte)register << 3), 4, [], c =>
                            c._state.SetRegister(register, c.ApplyDec8(c._state.GetRegister(register)))
                        )
                    );
                }

                foreach (var register in Enum.GetValues<Register16>())
                {
                    if (register <= Register16.DE)
                    {
                        // LD A, (BC)
                        // LD A, (DE)
                        Register(
                            table,
                            new OpcodeEntry(
                                (byte)(0x0a | (byte)register << 4),
                                4,
                                [
                                    Read(
                                        c => c._state.GetRegister(register),
                                        c =>
                                        {
                                            c._state.WZ = (ushort)(c._state.GetRegister(register) + 1);
                                            c._state.A = c._data;
                                        }
                                    ),
                                ]
                            )
                        );

                        // LD (BC), A
                        // LD (DE), A
                        Register(
                            table,
                            new OpcodeEntry(
                                (byte)(0x02 | (byte)register << 4),
                                4,
                                [
                                    Write(
                                        c => c._state.GetRegister(register),
                                        static c => c._state.A,
                                        c =>
                                        {
                                            c._state.Z = (byte)(c._state.GetRegister(register) + 1);
                                            c._state.W = c._state.A;
                                        }
                                    ),
                                ]
                            )
                        );
                    }

                    // LD dd, nn
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x01 | (byte)register << 4),
                            4,
                            [
                                ReadImmediate(c => c._state.SetRegisterLow(register, c._data)),
                                ReadImmediate(c => c._state.SetRegisterHigh(register, c._data)),
                            ]
                        )
                    );

                    // ADD HL, ss
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0x09 | (byte)register << 4),
                            4,
                            [Internal(4, c => c.ApplyAddHlLow(register)), Internal(3, c => c.ApplyAddHlHigh(register))]
                        )
                    );

                    // INC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x03 | (byte)register << 4), 6, [], c =>
                            c._state.SetRegister(register, Increment16(c._state.GetRegister(register)))
                        )
                    );

                    // DEC ss
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x0b | (byte)register << 4), 6, [], c =>
                            c._state.SetRegister(register, Decrement16(c._state.GetRegister(register)))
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
                            [.. Push(c => c._state.GetRegisterHigh(register), c => c._state.GetRegisterLow(register))]
                        )
                    );

                    // POP qq
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc1 | (byte)register << 4),
                            4,
                            [
                                .. Pop(
                                    c => c._state.SetRegisterLow(register, c._data),
                                    c => c._state.SetRegisterHigh(register, c._data)
                                ),
                            ]
                        )
                    );
                }

                foreach (var condition in Enum.GetValues<Condition>())
                {
                    // JP cc, nn
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc2 | (byte)condition << 3),
                            4,
                            [
                                ReadImmediate(static c => c._state.Z = c._data),
                                ReadImmediate(c => c.ApplyJump(condition)),
                            ]
                        )
                    );

                    // JR cc, e
                    if (condition <= Condition.Carry)
                    {
                        Register(
                            table,
                            new OpcodeEntry(
                                (byte)(0x20 | (byte)condition << 3),
                                4,
                                [
                                    ReadImmediate(c => c.FinishUnless(condition)),
                                    Internal(5, static c => c.ApplyJumpRelative()),
                                ]
                            )
                        );
                    }

                    // CALL cc, nn
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc4 | (byte)condition << 3),
                            4,
                            [
                                ReadImmediate(static c => c._state.Z = c._data),
                                ReadImmediate(c =>
                                {
                                    c._state.W = c._data;
                                    c.FinishUnless(condition);
                                }),
                                Internal(1),
                                .. Push(
                                    static c => c._state.PCH,
                                    static c => c._state.PCL,
                                    static c => c._state.PC = c._state.WZ
                                ),
                            ]
                        )
                    );

                    // RET cc
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc0 | (byte)condition << 3),
                            5,
                            [
                                .. Pop(
                                    static c => c._state.Z = c._data,
                                    static c =>
                                    {
                                        c._state.W = c._data;
                                        c._state.PC = c._state.WZ;
                                    }
                                ),
                            ],
                            c => c.FinishUnless(condition)
                        )
                    );
                }

                for (var t = 0; t <= 7; t++)
                {
                    var p = t << 3;

                    // RST p
                    Register(
                        table,
                        new OpcodeEntry(
                            (byte)(0xc7 | p),
                            5,
                            [
                                .. Push(
                                    static c => c._state.PCH,
                                    static c => c._state.PCL,
                                    c =>
                                    {
                                        c._state.WZ = (ushort)p;
                                        c._state.PC = c._state.WZ;
                                    }
                                ),
                            ]
                        )
                    );
                }

                // LD (HL), n
                Register(table, new OpcodeEntry(0x36, 4, [ReadImmediate(), Write(static c => c._state.HL)]));

                // LD A, (nn)
                Register(
                    table,
                    new OpcodeEntry(
                        0x3a,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(static c => c._state.W = c._data),
                            Read(
                                static c => c._state.WZ,
                                static c =>
                                {
                                    c._state.A = c._data;
                                    c._state.WZ++;
                                }
                            ),
                        ]
                    )
                );

                // LD (nn), A
                Register(
                    table,
                    new OpcodeEntry(
                        0x32,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(static c => c._state.W = c._data),
                            Write(
                                static c => c._state.WZ,
                                static c => c._state.A,
                                static c =>
                                {
                                    c._state.Z = (byte)(c._state.WZ + 1);
                                    c._state.W = c._state.A;
                                }
                            ),
                        ]
                    )
                );

                // LD HL, (nn)
                Register(
                    table,
                    new OpcodeEntry(
                        0x2a,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(static c => c._state.W = c._data),
                            Read(
                                static c => c._state.WZ,
                                static c =>
                                {
                                    c._state.L = c._data;
                                    c._state.WZ++;
                                }
                            ),
                            Read(static c => c._state.WZ, static c => c._state.H = c._data),
                        ]
                    )
                );

                // LD (nn), HL
                Register(
                    table,
                    new OpcodeEntry(
                        0x22,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(static c => c._state.W = c._data),
                            Write(static c => c._state.WZ, static c => c._state.L, static c => c._state.WZ++),
                            Write(static c => c._state.WZ, static c => c._state.H),
                        ]
                    )
                );

                // LD SP, HL
                Register(table, new OpcodeEntry(0xf9, 6, [], static c => c._state.SP = c._state.HL));

                // EX DE, HL
                Register(
                    table,
                    new OpcodeEntry(0xeb, 4, [], static c => (c._state.DE, c._state.HL) = (c._state.HL, c._state.DE))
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

                // EX (SP), HL
                Register(
                    table,
                    new OpcodeEntry(
                        0xe3,
                        4,
                        [
                            Read(static c => c._state.SP, static c => c._state.Z = c._data),
                            Read(static c => (ushort)(c._state.SP + 1), static c => c._state.W = c._data, 4),
                            Write(static c => (ushort)(c._state.SP + 1), static c => c._state.H),
                            Write(
                                static c => c._state.SP,
                                static c => c._state.L,
                                static c => c._state.HL = c._state.WZ,
                                5
                            ),
                        ]
                    )
                );

                // ADD A, r
                // ADD A, n
                // ADD A, (HL)
                RegisterAlu(table, 0, static (c, v) => c.ApplyAddA(v));

                // ADC A, r
                // ADC A, n
                // ADC A, (HL)
                RegisterAlu(table, 1, static (c, v) => c.ApplyAdcA(v));

                // SUB r
                // SUB n
                // SUB (HL)
                RegisterAlu(table, 2, static (c, v) => c.ApplySubA(v));

                // SBC A, r
                // SBC A, n
                // SBC A, (HL)
                RegisterAlu(table, 3, static (c, v) => c.ApplySbcA(v));

                // AND r
                // AND n
                // AND (HL)
                RegisterAlu(table, 4, static (c, v) => c.ApplyAndA(v));

                // OR r
                // OR n
                // OR (HL)
                RegisterAlu(table, 6, static (c, v) => c.ApplyOrA(v));

                // XOR r
                // XOR n
                // XOR (HL)
                RegisterAlu(table, 5, static (c, v) => c.ApplyXorA(v));

                // CP r
                // CP n
                // CP (HL)
                RegisterAlu(table, 7, static (c, v) => c.ApplyCpA(v));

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

                // JP nn
                Register(
                    table,
                    new OpcodeEntry(
                        0xc3,
                        4,
                        [ReadImmediate(static c => c._state.Z = c._data), ReadImmediate(static c => c.ApplyJump())]
                    )
                );

                // JR e
                Register(
                    table,
                    new OpcodeEntry(0x18, 4, [ReadImmediate(), Internal(5, static c => c.ApplyJumpRelative())])
                );

                // JP (HL)
                Register(table, new OpcodeEntry(0xe9, 4, [], static c => c._state.PC = c._state.HL));

                // DJNZ e
                Register(
                    table,
                    new OpcodeEntry(
                        0x10,
                        5,
                        [
                            ReadImmediate(static c =>
                            {
                                if (c._state.B == 0)
                                {
                                    c.FinishInstruction();
                                }
                            }),
                            Internal(5, static c => c.ApplyJumpRelative()),
                        ],
                        static c => c._state.B--
                    )
                );

                // CALL nn
                Register(
                    table,
                    new OpcodeEntry(
                        0xcd,
                        4,
                        [
                            ReadImmediate(static c => c._state.Z = c._data),
                            ReadImmediate(static c => c._state.W = c._data, 4),
                            .. Push(
                                static c => c._state.PCH,
                                static c => c._state.PCL,
                                static c => c._state.PC = c._state.WZ
                            ),
                        ]
                    )
                );

                // RET
                Register(
                    table,
                    new OpcodeEntry(
                        0xc9,
                        4,
                        [
                            .. Pop(
                                static c => c._state.Z = c._data,
                                static c =>
                                {
                                    c._state.W = c._data;
                                    c._state.PC = c._state.WZ;
                                }
                            ),
                        ]
                    )
                );

                // 未定義部分に未実装例外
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

            private static void RegisterAlu(OpcodeEntry[] table, int op, Action<Z80Cpu, byte> apply)
            {
                var row = op << 3;

                foreach (var register in Enum.GetValues<Register8>())
                {
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x80 | row | (byte)register), 4, [], c =>
                            apply(c, c._state.GetRegister(register))
                        )
                    );
                }

                Register(
                    table,
                    new OpcodeEntry((byte)(0x86 | row), 4, [Read(static c => c._state.HL, c => apply(c, c._data))])
                );

                Register(table, new OpcodeEntry((byte)(0xc6 | row), 4, [ReadImmediate(c => apply(c, c._data))]));
            }

            private static MicroCycle[] Push(
                Func<Z80Cpu, byte> getHigh,
                Func<Z80Cpu, byte> getLow,
                Action<Z80Cpu>? done = null
            ) => [Write(static c => --c._state.SP, getHigh), Write(static c => --c._state.SP, getLow, done)];

            private static MicroCycle[] Pop(Action<Z80Cpu> setLow, Action<Z80Cpu> setHigh) =>
                [
                    Read(
                        static c => c._state.SP,
                        c =>
                        {
                            c._state.SP++;
                            setLow(c);
                        }
                    ),
                    Read(
                        static c => c._state.SP,
                        c =>
                        {
                            c._state.SP++;
                            setHigh(c);
                        }
                    ),
                ];

            private static void Register(OpcodeEntry[] table, OpcodeEntry entry)
            {
                if (table[entry.Opcode].MicroCycles is not null)
                    throw new InvalidOperationException($"オペコード重複 0x{entry.Opcode:X2}");

                table[entry.Opcode] = entry;
            }
        }
    }
}
