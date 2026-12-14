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
            private readonly IMemoryBus _memory;
            private readonly IIoBus _io;
            private readonly Z80State _state = new();
            private ushort _memoryReadAddress;
            private Action<byte>? _afterMemoryRead;
            private ushort _memoryWriteAddress;
            private byte _memoryWriteValue;
            private Action? _afterMemoryWrite;
            private Action? _afterInternal;
            private OpcodeEntry _currentEntry;

            /// <summary>現在のCPUの状態を取得します。</summary>
            public Z80State State => _state;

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
                _state.PC = 0x0000;
                _state.I = 0x00;
                _state.R = 0x00;
                _state.IFF1 = false;
                _state.IFF2 = false;
                _state.IM = InterruptMode.IM0;
                _state.Halted = false;

                _memoryReadAddress = 0x0000;
                _afterMemoryRead = null;
                _memoryWriteAddress = 0x0000;
                _memoryWriteValue = 0x00;
                _afterMemoryWrite = null;
                _afterInternal = null;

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

                if (
                    _state.MachineCycle == MachineCycleKind.OpCodeFetch
                    && _state.ElapsedTStates == 2
                )
                {
                    IncrementRefreshRegister();
                }

                if (_state.RemainingTStates > 0)
                {
                    return;
                }

                CompleteCurrentCycle();
            }

            private void BeginOpCodeFetch()
            {
                _state.MachineCycle = MachineCycleKind.OpCodeFetch;
                _state.RequiredTStates = 4;
                _state.ElapsedTStates = 0;
            }

            private void BeginMemoryRead(ushort address, int tStates, Action<byte> onRead)
            {
                _memoryReadAddress = address;
                _afterMemoryRead = onRead;
                _state.MachineCycle = MachineCycleKind.MemoryRead;
                _state.RequiredTStates = tStates;
                _state.ElapsedTStates = 0;
            }

            private void BeginMemoryWrite(ushort address, byte value, int tStates, Action onWrite)
            {
                _memoryWriteAddress = address;
                _memoryWriteValue = value;
                _afterMemoryWrite = onWrite;
                _state.MachineCycle = MachineCycleKind.MemoryWrite;
                _state.RequiredTStates = tStates;
                _state.ElapsedTStates = 0;
            }

            private void BeginInternal(int tStates, Action onComplete)
            {
                _afterInternal = onComplete;
                _state.MachineCycle = MachineCycleKind.Internal;
                _state.RequiredTStates = tStates;
                _state.ElapsedTStates = 0;
            }

            private void CompleteCurrentCycle()
            {
                switch (_state.MachineCycle)
                {
                    case MachineCycleKind.OpCodeFetch:
                        ExecuteOpCodeFetch();
                        break;

                    case MachineCycleKind.MemoryRead:
                        ExecuteMemoryRead();
                        break;

                    case MachineCycleKind.MemoryWrite:
                        ExecuteMemoryWrite();
                        break;

                    case MachineCycleKind.Internal:
                        ExecuteInternal();
                        break;

                    default:
                        throw new NotSupportedException(
                            $"未対応のマシンサイクルです: {_state.MachineCycle}"
                        );
                }
            }

            private void ExecuteOpCodeFetch()
            {
                if (_state.ElapsedTStates == 4)
                {
                    var opcode = _memory.ReadByte(_state.PC++);
                    _currentEntry = MainOpcodeTable[opcode];
                    if (_currentEntry.FetchTStates > 4)
                    {
                        _state.RequiredTStates = _currentEntry.FetchTStates;
                        return;
                    }
                }

                _currentEntry.Execute(this);
            }

            private void ExecuteMemoryRead()
            {
                var address = _memoryReadAddress;
                var value = _memory.ReadByte(address);
                var callback = _afterMemoryRead;
                _afterMemoryRead = null;

                callback?.Invoke(value);
            }

            private void ExecuteMemoryWrite()
            {
                var address = _memoryWriteAddress;
                _memory.WriteByte(address, _memoryWriteValue);
                var callback = _afterMemoryWrite;
                _afterMemoryWrite = null;

                callback?.Invoke();
            }

            private void ExecuteInternal()
            {
                var callback = _afterInternal;
                _afterInternal = null;

                callback?.Invoke();
            }

            private void IncrementRefreshRegister()
            {
                var bit7 = _state.R & 0x80;
                var low7 = ((_state.R & 0x7F) + 1) & 0x7F;
                _state.R = (byte)(bit7 | low7);
            }
        }
    }
}
