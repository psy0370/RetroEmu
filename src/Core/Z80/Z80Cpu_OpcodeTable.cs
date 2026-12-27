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

            private static MicroCycle In(Func<Z80Cpu, ushort> port, Action<Z80Cpu>? done = null, int t = 4) =>
                new(MachineCycleKind.IORead, t, Address: port, Complete: done);

            private static MicroCycle Out(
                Func<Z80Cpu, ushort> port,
                Func<Z80Cpu, byte>? value = null,
                Action<Z80Cpu>? done = null,
                int t = 4
            ) => new(MachineCycleKind.IOWrite, t, Address: port, Value: value, Complete: done);

            private static MicroCycle Internal(int t, Action<Z80Cpu>? done = null) =>
                new(MachineCycleKind.Internal, t, Complete: done);

            private static MicroCycle InterruptAcknowledge(int t, Action<Z80Cpu>? done = null) =>
                new(MachineCycleKind.InterruptAcknowledge, t, Complete: done);

            private static readonly MicroCycle[] NmiCycles = [
                InterruptAcknowledge(
                    5,
                    static c =>
                    {
                        c._state.IFF2 = c._state.IFF1;
                        c._state.IFF1 = false;
                    }
                ),
                .. Push(
                    static c => c._state.PCH,
                    static c => c._state.PCL,
                    static c =>
                    {
                        c._state.WZ = 0x0066;
                        c._state.PC = c._state.WZ;
                    }
                ),
            ];

            private static readonly MicroCycle[] IntIm0Cycles = [
                InterruptAcknowledge(
                    7,
                    static c => AcceptIm0Vector(c)
                ),
            ];

            private static readonly MicroCycle[] IntIm1Cycles = [
                InterruptAcknowledge(
                    7,
                    static c =>
                    {
                        c._state.IFF1 = false;
                        c._state.IFF2 = false;
                    }
                ),
                .. Push(
                    static c => c._state.PCH,
                    static c => c._state.PCL,
                    static c =>
                    {
                        c._state.WZ = 0x0038;
                        c._state.PC = c._state.WZ;
                    }
                ),
            ];

            private static readonly MicroCycle[] IntIm2Cycles = [
                InterruptAcknowledge(
                    7,
                    static c =>
                    {
                        c._state.IFF1 = false;
                        c._state.IFF2 = false;
                        var vector = c.FetchInterruptVector?.Invoke() ?? 0xff;
                        c._state.WZ = (ushort)((c._state.I << 8) | vector);
                    }
                ),
                .. Push(
                    static c => c._state.PCH,
                    static c => c._state.PCL
                ),
                Read(static c => c._state.WZ, static c => c._vectorLow = c._data),
                Read(
                    static c => (ushort)(c._state.WZ + 1),
                    static c =>
                    {
                        c._state.WZ = (ushort)((c._data << 8) | c._vectorLow);
                        c._state.PC = c._state.WZ;
                    }
                ),
            ];

            private static void AcceptIm0Vector(Z80Cpu c)
            {
                var opCode = c.FetchInterruptVector?.Invoke() ?? 0xff;
                if ((opCode & 0xc7) != 0xc7)
                {
                    throw new NotSupportedException($"未対応のオペコード 0x{opCode:X2}");
                }
                c._state.IFF1 = false;
                c._state.IFF2 = false;
                c._currentEntry = MainOpcodeTable[opCode];
                c._cycles = c._currentEntry.MicroCycles;
                c._step = 0;
                c._currentEntry.OnFetch?.Invoke(c);
            }

            private static readonly OpcodeEntry[] MainOpcodeTable = BuildMainOpcodeTable();

            private static readonly OpcodeEntry[] CbPrefixOpcodeTable = BuildCbPrefixOpcodeTable();

            private static readonly OpcodeEntry[] DdPrefixOpcodeTable = BuildIndexRegisterOpcodeTable(Register16.IX);

            private static readonly OpcodeEntry[] EdPrefixOpcodeTable = BuildEdPrefixOpcodeTable();

            private static readonly OpcodeEntry[] FdPrefixOpcodeTable = BuildIndexRegisterOpcodeTable(Register16.IY);

            private static OpcodeEntry[] BuildMainOpcodeTable()
            {
                var table = new OpcodeEntry[256];

                // 8-Bit Load Group
                RegisterLoad8(table);

                // 16-Bit Load Group
                RegisterLoad16(table);

                // Exchange, Block Transfer, Search Group
                RegisterExchangeBlockTransferSearch(table);

                // 8-Bit Arithmetic and Logical Group
                RegisterArithmetic8(table);

                // General-Purpose Arithmetic and CPU Control Group
                RegisterGeneralPurposeArithmetic(table);

                // 16-Bit Arithmetic Group
                RegisterArithmetic16(table);

                // Rotate and Shift Group
                RegisterRotateShift(table);

                // Jump Group
                RegisterJump(table);

                // Call and Return Group
                RegisterCallReturn(table);

                // Input and Output Group
                RegisterInputOutput(table);

                // CB Prefix
                Register(table, new OpcodeEntry(0xcb, 4, [], static c => c._currentTable = CbPrefixOpcodeTable));

                // DD Prefix
                Register(table, new OpcodeEntry(0xdd, 4, [], static c => c._currentTable = DdPrefixOpcodeTable));

                // ED Prefix
                Register(table, new OpcodeEntry(0xed, 4, [], static c => c._currentTable = EdPrefixOpcodeTable));

                // FD Prefix
                Register(table, new OpcodeEntry(0xfd, 4, [], static c => c._currentTable = FdPrefixOpcodeTable));

                // 未定義部分に未実装例外
                SetUnimplementedOpcode(table);

                return table;
            }

            private static OpcodeEntry[] BuildCbPrefixOpcodeTable()
            {
                var table = new OpcodeEntry[256];

                // Rotate and Shift Group
                RegisterCbPrefixRotateShift(table);

                // Bit Set, Reset and Test Group
                RegisterBitSetResetTest(table);

                // 未定義部分に未実装例外
                SetUnimplementedOpcode(table);

                return table;
            }

            private static OpcodeEntry[] BuildEdPrefixOpcodeTable()
            {
                var table = new OpcodeEntry[256];

                // 8-Bit Load Group
                RegisterEdPrefixLoad8(table);

                // 16-Bit Load Group
                RegisterEdPrefixLoad16(table);

                // Exchange, Block Transfer, Search Group
                RegisterEdPrefixExchangeBlockTransferSearch(table);

                // General-Purpose Arithmetic and CPU Control Group
                RegisterEdPrefixGeneralPurposeArithmetic(table);

                // 16-Bit Arithmetic Group
                RegisterEdPrefixArithmetic16(table);

                // Rotate and Shift Group
                RegisterEdPrefixRotateShift(table);

                // Call and Return Group
                RegisterEdPrefixCallReturn(table);

                // Input and Output Group
                RegisterEdPrefixInputOutput(table);

                // 未定義部分にNOPと同じ処理を登録
                SetUnimplementedOpcode(table, asNop: true);

                return table;
            }

            private static OpcodeEntry[] BuildIndexRegisterOpcodeTable(Register16 register)
            {
                if (register != Register16.IX && register != Register16.IY)
                {
                    throw new ArgumentException($"インデックスレジスタではない {register}");
                }

                var table = new OpcodeEntry[256];

                // 登録処理は共通でregisterでIXとIYを振り分ける
                // 8-Bit Load Group
                RegisterIndexRegisterLoad8(table, register);

                // 16-Bit Load Group
                RegisterIndexRegisterLoad16(table, register);

                // Exchange, Block Transfer, Search Group
                RegisterIndexRegisterExchangeBlockTransferSearch(table, register);

                // 8-Bit Arithmetic and Logical Group
                RegisterIndexRegisterArithmetic8(table, register);

                // 16-Bit Arithmetic Group
                RegisterIndexRegisterArithmetic16(table, register);

                // Jump Group
                RegisterIndexRegisterJump(table, register);

                // CB Table
                Register(table, new OpcodeEntry(
                    0xcb,
                    4,
                    [
                        ReadImmediate(static c => c._state.Z = c._data),
                        ReadImmediate(
                            c =>
                            {
                                c._state.WZ = (ushort)(c._state.GetRegister(register) + (sbyte)c._state.Z);
                                c._cycles = IndexCbTailTable[c._data];
                                c._step = 0;
                            },
                            t: 5
                        ),
                    ]
                ));

                // DD Prefix
                Register(table, new OpcodeEntry(0xdd, 4, [], static c => c._currentTable = DdPrefixOpcodeTable));

                // ED Prefix
                Register(table, new OpcodeEntry(0xed, 4, [], static c => c._currentTable = EdPrefixOpcodeTable));

                // FD Prefix
                Register(table, new OpcodeEntry(0xfd, 4, [], static c => c._currentTable = FdPrefixOpcodeTable));

                // メインテーブルのエントリを空きに登録（メインテーブル構築後に実行すること）
                SetMainOpcodeEntryIntoEmpty(table);

                // 未定義部分に未実装例外
                SetUnimplementedOpcode(table);

                return table;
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

            private static MicroCycle[] CalcIndexAddress(Register16 register) =>
                [
                    ReadImmediate(),
                    Internal(5, c => c._state.WZ = (ushort)(c._state.GetRegister(register) + (sbyte)c._data)),
                ];

            private static void RegisterModify8(OpcodeEntry[] table, byte opBase, Func<Z80Cpu, byte, byte> apply)
            {
                foreach (var (code, r) in Z80State.GetRegister8List(RegisterGroup.Default))
                {
                    Register(
                        table,
                        new OpcodeEntry((byte)(opBase | code), 4, [], c =>
                            c._state.SetRegister(r, apply(c, c._state.GetRegister(r)))
                        )
                    );
                }

                Register(
                    table,
                    new OpcodeEntry(
                        (byte)(opBase | 6),
                        4,
                        [Read(static c => c._state.HL, t: 4), Write(static c => c._state.HL, c => apply(c, c._data))]
                    )
                );
            }

            private static void Register(OpcodeEntry[] table, OpcodeEntry entry)
            {
                if (table[entry.Opcode].MicroCycles is not null)
                {
                    throw new InvalidOperationException($"オペコード重複 0x{entry.Opcode:X2}");
                }

                table[entry.Opcode] = entry;
            }

            private static void SetUnimplementedOpcode(OpcodeEntry[] table, bool asNop = false)
            {
                for (var i = 0; i < table.Length; i++)
                {
                    if (table[i].MicroCycles is not null)
                    {
                        continue;
                    }

                    var unimplemented = (byte)i;
                    table[i] = asNop
                        ? new OpcodeEntry(unimplemented, 4, [])
                        : new OpcodeEntry(unimplemented, 4, [], cpu => cpu.HandleUnimplementedOpcode(unimplemented));
                }
            }

            private static void SetMainOpcodeEntryIntoEmpty(OpcodeEntry[] table)
            {
                for (var i = 0; i < table.Length; i++)
                {
                    if (table[i].MicroCycles is not null)
                    {
                        continue;
                    }

                    table[i] = MainOpcodeTable[i];
                }
            }
        }
    }
}
