using RetroEmu.Core.Abstraction.Interface;

namespace RetroEmu
{
    namespace Core.Z80
    {
        /// <summary>
        /// Z80の実装
        /// </summary>
        public partial class Z80Cpu : ICpu
        {
            public event Action? OnReti;

            // NMOS 固有の癖は、各命令側のコメントを参照
#if Z80_CMOS
            public const bool IsNmos = false;
#else
            public const bool IsNmos = true;
#endif

            public const byte ED71OutValue = IsNmos ? 0x00 : 0xff;

            private readonly IMemoryBus _memory;
            private readonly IIoBus _io;
            private readonly Z80State _state = new();

            private OpcodeEntry[] _currentTable = MainOpcodeTable;
            private OpcodeEntry _currentEntry;
            private MicroCycle[] _cycles = [];
            private int _step;
            private MicroCycle _current;
            private ushort _address;
            private byte _data;
            private bool _carryOrBorrow;

            private bool _nmiPending;
            private byte _vectorLow;
            private bool _ldAirExecuting;
            private bool _eiExecuting;

            private int _currentM1WaitStates;

            /// <summary>現在のCPUの状態を取得します。</summary>
            public IMemoryBus Memory => _memory;
            public IIoBus Io => _io;
            public Z80State State => _state;

            public Func<int>? FetchM1WaitStates { get; set; }
            public Func<byte>? FetchInterruptVector { get; set; }
            public bool IntLine { get; set; }

            /// <summary>
            /// Z80 CPU
            /// </summary>
            /// <param name="memory">メモリインタフェース</param>
            /// <param name="io">IOインタフェース</param>
            public Z80Cpu(IMemoryBus memory, IIoBus io)
            {
                ArgumentNullException.ThrowIfNull(memory);
                ArgumentNullException.ThrowIfNull(io);

                _memory = memory;
                _io = io;
            }

            /// <inheritdoc/>
            public void Reset()
            {
                _currentTable = MainOpcodeTable;
                _nmiPending = false;
                _ldAirExecuting = false;
                _eiExecuting = false;

                _state.PC = 0x0000;
                _state.I = 0x00;
                _state.R = 0x00;
                _state.Q = 0x00;
                _state.IFF1 = false;
                _state.IFF2 = false;
                _state.IM = InterruptMode.IM0;
                _state.Halted = false;
                _state.FlagsWritten = false;
                _state.PrevInstructionLdAIR = false;
                _state.PrevInstructionEi = false;

                BeginOpCodeFetch();
            }

            /// <inheritdoc/>
            public void Tick()
            {
                if (_state.RequiredTStates <= 0)
                {
                    BeginOpCodeFetch();
                }

                _state.ElapsedTStates++;

                if ((_state.MachineCycle is MachineCycleKind.OpCodeFetch or MachineCycleKind.InterruptAcknowledge) &&
                    _state.ElapsedTStates == 2)
                {
                    IncrementRefreshRegister();
                }

                if (_state.RemainingTStates > 0)
                {
                    return;
                }

                CompleteCurrentCycle();
            }

            public void RequestNmi() => _nmiPending = true;

            private void BeginOpCodeFetch()
            {
                _state.Q = _state.FlagsWritten ? _state.F : (byte)0x00;
                _state.FlagsWritten = false;

                _state.PrevInstructionLdAIR = _ldAirExecuting;
                _ldAirExecuting = false;

                _state.PrevInstructionEi = _eiExecuting;
                _eiExecuting = false;

                if (_currentTable == MainOpcodeTable)
                {
                    var intBlocked = _state.PrevInstructionEi;

                    if (_nmiPending)
                    {
                        _nmiPending = false;
                        BeginNmiAcknowledge();
                        return;
                    }
                    if (!intBlocked && IntLine && _state.IFF1)
                    {
                        BeginIntAcknowledge();
                        return;
                    }
                }

                _currentM1WaitStates = FetchM1WaitStates?.Invoke() ?? 0;
                _state.MachineCycle = MachineCycleKind.OpCodeFetch;
                _state.RequiredTStates = 4 + _currentM1WaitStates;
                _state.ElapsedTStates = 0;
            }

            private void BeginNextCycle()
            {
                if (_step >= _cycles.Length)
                {
                    BeginOpCodeFetch();
                    return;
                }

                _current = _cycles[_step++];
                _state.MachineCycle = _current.Kind;
                _state.RequiredTStates = _current.TStates;
                _state.ElapsedTStates = 0;
                if (_current.Address is not null)
                {
                    _address = _current.Address(this);
                }

                if (_current.Value is not null)
                {
                    _data = _current.Value(this);
                }
            }

            private void CompleteCurrentCycle()
            {
                switch (_state.MachineCycle)
                {
                    case MachineCycleKind.OpCodeFetch:
                        ExecuteOpCodeFetch();
                        return;
                    case MachineCycleKind.MemoryRead:
                        _data = _memory.ReadByte(_address);
                        break;
                    case MachineCycleKind.MemoryWrite:
                        _memory.WriteByte(_address, _data);
                        break;
                    case MachineCycleKind.IORead:
                        _data = _io.ReadIo(_address);
                        break;
                    case MachineCycleKind.IOWrite:
                        _io.WriteIo(_address, _data);
                        break;
                    case MachineCycleKind.Internal:
                    case MachineCycleKind.InterruptAcknowledge:
                        break;
                    default:
                        throw new NotSupportedException();
                }

                _current.Complete?.Invoke(this);
                BeginNextCycle();
            }

            private void ExecuteOpCodeFetch()
            {
                if (_state.ElapsedTStates == 4 + _currentM1WaitStates)
                {
                    var opcode = _memory.ReadByte(_state.PC);
                    if (_state.Halted)
                    {
                        opcode = 0x00;
                    }
                    else
                    {
                        _state.PC++;
                    }
                    _currentEntry = _currentTable[opcode];
                    _currentTable = MainOpcodeTable;
                    if (_currentEntry.FetchTStates > 4)
                    {
                        _state.RequiredTStates = _currentEntry.FetchTStates + _currentM1WaitStates;
                        return;
                    }
                }

                _cycles = _currentEntry.MicroCycles;
                _step = 0;
                _currentEntry.OnFetch?.Invoke(this);
                BeginNextCycle();
            }

            private void IncrementRefreshRegister()
            {
                var bit7 = _state.R & 0x80;
                var low7 = ((_state.R & 0x7f) + 1) & 0x7f;
                _state.R = (byte)(bit7 | low7);
            }

            private void BeginNmiAcknowledge()
            {
                _state.Halted = false;

                _cycles = NmiCycles;
                _step = 0;
                BeginNextCycle();
            }

            private void BeginIntAcknowledge()
            {
                _state.Halted = false;

                _cycles = _state.IM switch
                {
                    InterruptMode.IM0 => IntIm0Cycles,
                    InterruptMode.IM1 => IntIm1Cycles,
                    InterruptMode.IM2 => IntIm2Cycles,
                    _ => throw new NotSupportedException(),
                };
                _step = 0;

                if (_state.PrevInstructionLdAIR && IsNmos)
                {
                    _state.ParityOverflow = false;
                }

                BeginNextCycle();
            }
        }
    }
}
