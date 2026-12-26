namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static void RegisterArithmetic8(OpcodeEntry[] table)
            {
                foreach (var (code, r) in Z80State.GetRegister8List(RegisterGroup.Default))
                {
                    // INC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x04 | (code << 3)), 4, [], c =>
                            c._state.SetRegister(r, c.ApplyInc8(c._state.GetRegister(r)))
                        )
                    );

                    // DEC r
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x05 | (code << 3)), 4, [], c =>
                            c._state.SetRegister(r, c.ApplyDec8(c._state.GetRegister(r)))
                        )
                    );
                }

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
                            Read(static c => c._state.HL, t: 4),
                            Write(static c => c._state.HL, c => c.ApplyInc8(c._data)),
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
                            Read(static c => c._state.HL, t: 4),
                            Write(static c => c._state.HL, c => c.ApplyDec8(c._data)),
                        ]
                    )
                );
            }

            private static void RegisterIndexRegisterArithmetic8(OpcodeEntry[] table, Register16 register)
            {
                foreach (var (code, r) in Z80State.GetRegister8List(register))
                {
                    if (Z80State.IsPartIndexRegister(r))
                    {
                        // INC p
                        // INC q
                        Register(
                            table,
                            new OpcodeEntry((byte)(0x04 | (code << 3)), 4, [], c =>
                                c._state.SetRegister(r, c.ApplyInc8(c._state.GetRegister(r)))
                            )
                        );

                        // DEC p
                        // DEC q
                        Register(
                            table,
                            new OpcodeEntry((byte)(0x05 | (code << 3)), 4, [], c =>
                                c._state.SetRegister(r, c.ApplyDec8(c._state.GetRegister(r)))
                            )
                        );
                    }
                }

                // ADD A, (IX+d)
                // ADD A, (IY+d)
                RegisterIndexAlu(table, register, 0, static (c, v) => c.ApplyAddA(v));

                // ADC A, (IX+d)
                // ADC A, (IY+d)
                RegisterIndexAlu(table, register, 1, static (c, v) => c.ApplyAdcA(v));

                // SUB (IX+d)
                // SUB (IY+d)
                RegisterIndexAlu(table, register, 2, static (c, v) => c.ApplySubA(v));

                // SBC A, (IX+d)
                // SBC A, (IY+d)
                RegisterIndexAlu(table, register, 3, static (c, v) => c.ApplySbcA(v));

                // AND (IX+d)
                // AND (IY+d)
                RegisterIndexAlu(table, register, 4, static (c, v) => c.ApplyAndA(v));

                // OR (IX+d)
                // OR (IY+d)
                RegisterIndexAlu(table, register, 6, static (c, v) => c.ApplyOrA(v));

                // XOR (IX+d)
                // XOR (IY+d)
                RegisterIndexAlu(table, register, 5, static (c, v) => c.ApplyXorA(v));

                // CP (IX+d)
                // CP (IY+d)
                RegisterIndexAlu(table, register, 7, static (c, v) => c.ApplyCpA(v));

                // INC (IX+d)
                // INC (IY+d)
                Register(
                    table,
                    new OpcodeEntry(
                        0x34,
                        4,
                        [
                            .. CalcIndexAddress(register),
                            Read(static c => c._state.WZ, t: 4),
                            Write(static c => c._state.WZ, c => c.ApplyInc8(c._data)),
                        ]
                    )
                );

                // DEC (IX+d)
                // DEC (IY+d)
                Register(
                    table,
                    new OpcodeEntry(
                        0x35,
                        4,
                        [
                            .. CalcIndexAddress(register),
                            Read(static c => c._state.WZ, t: 4),
                            Write(static c => c._state.WZ, c => c.ApplyDec8(c._data)),
                        ]
                    )
                );
            }

            private static void RegisterAlu(OpcodeEntry[] table, int op, Action<Z80Cpu, byte> apply)
            {
                var row = op << 3;

                foreach (var (code, r) in Z80State.GetRegister8List(RegisterGroup.Default))
                {
                    Register(
                        table,
                        new OpcodeEntry((byte)(0x80 | row | code), 4, [], c =>
                            apply(c, c._state.GetRegister(r))
                        )
                    );
                }

                Register(
                    table,
                    new OpcodeEntry((byte)(0x86 | row), 4, [Read(static c => c._state.HL, c => apply(c, c._data))])
                );

                Register(table, new OpcodeEntry((byte)(0xc6 | row), 4, [ReadImmediate(c => apply(c, c._data))]));
            }

            private static void RegisterIndexAlu(
                OpcodeEntry[] table,
                Register16 register,
                int op,
                Action<Z80Cpu, byte> apply
            )
            {
                var row = op << 3;

                foreach (var (code, r) in Z80State.GetRegister8List(register))
                {
                    if (Z80State.IsPartIndexRegister(r))
                    {
                        Register(
                            table,
                            new OpcodeEntry((byte)(0x80 | row | code), 4, [], c =>
                                apply(c, c._state.GetRegister(r))
                            )
                        );
                    }
                }

                Register(
                    table,
                    new OpcodeEntry(
                        (byte)(0x86 | row),
                        4,
                        [
                            .. CalcIndexAddress(register),
                            Read(static c => c._state.WZ, c => apply(c, c._data)),
                        ]
                    )
                );
            }
        }
    }
}
