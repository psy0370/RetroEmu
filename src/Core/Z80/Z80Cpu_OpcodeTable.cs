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

                // Bit Set, Reset and Test Group
                // RegisterBitSetResetTest(table);

                // Jump Group
                RegisterJump(table);

                // Call and Return Group
                RegisterCallReturn(table);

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
