using RetroEmu.Machine.X1.Hardware;
using RetroEmu.Machine.X1.Media;

namespace RetroEmu
{
    namespace Machine.X1.Chip
    {
        internal class FdcMb8877
        {
            private enum CommandType
            {
                I,
                II,
                III,
                IV,
            }

            private enum FdcCommand
            {
                Restore,
                Seek,
                Step,
                StepIn,
                StepOut,
                ReadData,
                WriteData,
                ReadAddress,
                ReadTrack,
                WriteTrack,
                ForceInterrupt,
            }

            private const int CyclesPerRotation = 800000;

            private const int IndexPulseWidthCycles = 12000;

            private const long MotorSpinUpTicks = (long)(X1Timing.CpuClock * 0.56);

            private const long MotorOffDelayTicks = (long)(X1Timing.CpuClock * 1.5);

            private const long TicksPerMillisecond = (long)(X1Timing.CpuClock / 1000);

            // E=1のヘッドロード遅延 1MHzで30ms (Graf Elektronik FLO3 Handbuch, FD179X / p.49)
            private const long HeadSettleTicks = 30 * TicksPerMillisecond;

            // MFM 250kbps では 1 バイト 32µs
            private const long TicksPerByte = (long)(X1Timing.CpuClock * 32 / 1000000);

            // ID（7 バイト）+ ギャップ（22 バイト）+ 同期（12 バイト）+ データマーク（4 バイト）
            private const long IdToDataTicks = (7 + 22 + 12 + 4) * TicksPerByte;

            private const int DataCrcBytes = 2;

            private const long RecordNotFoundTimeoutTicks = CyclesPerRotation * 5;

            private const int DriveMaxTrack = 41;

            private static readonly long[] StepTicks =
            [
                6 * TicksPerMillisecond,
                12 * TicksPerMillisecond,
                20 * TicksPerMillisecond,
                30 * TicksPerMillisecond,
            ];

            private readonly X1Clock _x1Clock;

            private readonly IFloppyDisk?[] _disk = new IFloppyDisk[4];

            private readonly int[] _currentTrack = new int[4];

            private readonly long[] _headArrivalTick = new long[4];

            private bool _motorOn;

            private long _motorReadyTick;

            private long _rotationOriginTick;

            private long? _motorOffTick;

            private int _selectedSide;

            private int _selectedDrive;

            private byte[]? _sectorBuffer;

            private int _sectorReadIndex;

            // 先頭のバイトがデータレジスタに届く時刻
            private long _transferStartTick;

            private bool _multiRecord;

            private bool _recordType;

            private bool _seekError;

            private bool _crcError;

            private bool _recordNotFound;

            private bool _lostData;

            private bool _dataRequest;

            private bool _isBusy;

            private long _busyUntilTick;

            private int _targetDrive;

            private int _targetTrack;

            private bool _needVerifyTrack;

            private bool _pendingRecordNotFound;

            private byte[]? _pendingSectorBuffer;

            private bool _pendingCrcError;

            private bool _pendingDeletedData;

            private FdcCommand? _pendingCommand;

            private CommandType _commandType;

            private FdcCommand _lastCommand;

            private int _stepDirection = 1;

            private byte _lastReadData;

            private byte _trackRegister;

            private byte _sectorRegister;

            private byte _dataRegister;

            internal FdcMb8877(X1Clock x1Clock)
            {
                _x1Clock = x1Clock;
            }

            public void InsertDisk(int driveNo, IFloppyDisk disk) => _disk[driveNo] = disk;

            public void EjectDisk(int driveNo) => _disk[driveNo] = null;

            public void WritePort0ff8(byte value)
            {
                UpdateBusyState();

                StoreComandType(value);
                var command = DecodeCommand(value);
                _lastCommand = command;

                ResetTransferState();
                _pendingCommand = default;

                switch (command)
                {
                    case FdcCommand.Restore:
                        ExecuteRestore(value);
                        break;

                    case FdcCommand.Seek:
                        ExecuteSeek(value);
                        break;

                    case FdcCommand.Step:
                        ExecuteStep(value);
                        break;

                    case FdcCommand.StepIn:
                        ExecuteStepIn(value);
                        break;

                    case FdcCommand.StepOut:
                        ExecuteStepOut(value);
                        break;

                    case FdcCommand.ReadData:
                        ExecuteReadData(value, _x1Clock.TotalTicks);
                        break;

                    case FdcCommand.WriteData:
                        break;

                    case FdcCommand.ReadAddress:
                        ExecuteReadAddress(value);
                        break;

                    case FdcCommand.ReadTrack:
                        break;

                    case FdcCommand.WriteTrack:
                        break;

                    case FdcCommand.ForceInterrupt:
                        ExecuteForceInterrupt(value);
                        break;
                }
            }

            public byte ReadPort0ff8()
            {
                UpdateBusyState();

                return _commandType switch
                {
                    CommandType.I or CommandType.IV => GetStatusCommandTypeI(),
                    CommandType.II or CommandType.III => GetStatesCommanTypeII(),
                    _ => 0xff,
                };
            }

            public void WritePort0ff9(byte value)
            {
                UpdateBusyState();

                _trackRegister = value;
            }

            public byte ReadPort0ff9()
            {
                UpdateBusyState();

                return _trackRegister;
            }

            public void WritePort0ffa(byte value)
            {
                UpdateBusyState();

                _sectorRegister = value;
            }

            public byte ReadPort0ffa()
            {
                UpdateBusyState();

                return _sectorRegister;
            }

            public void WritePort0ffb(byte value)
            {
                UpdateBusyState();

                _dataRegister = value;
            }

            public byte ReadPort0ffb()
            {
                UpdateBusyState();

                _dataRequest = false;
                return _dataRegister;
            }

            public void WritePort0ffc(byte value)
            {
                UpdateBusyState();

                if ((value & 0x80) != 0)
                {
                    StartMotor();
                }
                else
                {
                    ScheduleMotorOff();
                }
                _selectedSide = (value & 0x10) >> 4;
                _selectedDrive = value & 0x03;
            }

            private static FdcCommand DecodeCommand(byte value) => value switch
            {
                < 0x10 => FdcCommand.Restore,
                < 0x20 => FdcCommand.Seek,
                < 0x40 => FdcCommand.Step,
                < 0x60 => FdcCommand.StepIn,
                < 0x80 => FdcCommand.StepOut,
                < 0xa0 => FdcCommand.ReadData,
                < 0xc0 => FdcCommand.WriteData,
                < 0xd0 => FdcCommand.ReadAddress,
                < 0xe0 => FdcCommand.ForceInterrupt,
                < 0xf0 => FdcCommand.ReadTrack,
                _ => FdcCommand.WriteTrack,
            };

            private static (bool U, bool H, bool V, int R) DecodeCommandTypeIFlag(byte command)
            {
                var u = (command & 0x10) != 0;
                var h = (command & 0x08) != 0;
                var v = (command & 0x04) != 0;
                var r = command & 0x03;
                return (u, h, v, r);
            }

            private static (bool M, bool S, bool E, bool C, bool A) DecodeCommandTypeIIFlag(byte command)
            {
                var m = (command & 0x10) != 0;
                var s = (command & 0x08) != 0;
                var e = (command & 0x04) != 0;
                var c = (command & 0x02) != 0;
                var a = (command & 0x01) != 0;
                return (m, s, e, c, a);
            }

            private static ushort ComputeHeaderCrcCcitt(SectorId id) =>
                id.Density == DensityType.Mfm
                    ? ComputeCrcCcitt([0xa1, 0xa1, 0xa1, 0xfe, id.C, id.H, id.R, id.N])
                    : ComputeCrcCcitt([0xfe, id.C, id.H, id.R, id.N]);

            private static ushort ComputeCrcCcitt(ReadOnlySpan<byte> data)
            {
                const ushort poly = 0x1021;

                var crc = (ushort)0xffff;

                foreach (var b in data)
                {
                    crc ^= (ushort)(b << 8);
                    for (var i = 0; i < 8; i++)
                    {
                        if ((crc & 0x8000) != 0)
                        {
                            crc = (ushort)((crc << 1) ^ poly);
                        }
                        else
                        {
                            crc <<= 1;
                        }
                    }
                }

                return crc;
            }

            private static long GetIdPosition(long index, int idCount) =>
                ((index * CyclesPerRotation) + idCount - 1) / idCount;

            private void UpdateBusyState()
            {
                UpdateMotorState();

                while (UpdatePendingCommand() || UpdateTransfer())
                {
                }
            }

            /// <returns>待っていたコマンドの処理を進めた場合 true</returns>
            private bool UpdatePendingCommand()
            {
                if (_pendingCommand is null || _x1Clock.TotalTicks < _busyUntilTick)
                {
                    return false;
                }

                var pending = _pendingCommand;
                _pendingCommand = default;

                switch (pending)
                {
                    case FdcCommand.Seek:
                        _isBusy = false;
                        if (_needVerifyTrack)
                        {
                            var ids = _disk[_targetDrive]?.GetSectorIds(_targetTrack, _selectedSide) ?? [];
                            var candidates = ids.Where(id => id.C == _trackRegister);
                            _seekError = !candidates.Any(id => !id.HasCrcError);
                            _crcError = _seekError && candidates.Any();
                        }
                        break;

                    case FdcCommand.ReadData:
                    case FdcCommand.ReadAddress:
                        if (_pendingRecordNotFound)
                        {
                            _recordNotFound = true;
                            _pendingSectorBuffer = null;
                            _isBusy = false;
                            break;
                        }
                        _sectorBuffer = _pendingSectorBuffer;
                        _pendingSectorBuffer = null;
                        _sectorReadIndex = 0;
                        _transferStartTick = _busyUntilTick;
                        _recordType = _pendingDeletedData;
                        if (pending == FdcCommand.ReadAddress)
                        {
                            _sectorRegister = _sectorBuffer![0];
                        }
                        break;

                    default:
                        _isBusy = false;
                        break;
                }

                return true;
            }

            private bool UpdateTransfer()
            {
                if (_sectorBuffer is null)
                {
                    return false;
                }

                var currentTicks = _x1Clock.TotalTicks;
                while (_sectorReadIndex < _sectorBuffer.Length &&
                    currentTicks >= _transferStartTick + (_sectorReadIndex * TicksPerByte))
                {
                    if (_dataRequest)
                    {
                        _lostData = true;
                    }
                    _dataRegister = _sectorBuffer[_sectorReadIndex++];
                    _dataRequest = true;
                }

                // Read Address の 6 バイトには CRC が含まれている
                var crcBytes = _lastCommand == FdcCommand.ReadAddress ? 0 : DataCrcBytes;
                var completeTick = _transferStartTick + ((_sectorBuffer.Length + crcBytes) * TicksPerByte);
                if (currentTicks < completeTick)
                {
                    return false;
                }

                _sectorBuffer = null;
                _sectorReadIndex = 0;
                _crcError = _pendingCrcError;
                if (_multiRecord && !_crcError)
                {
                    _sectorRegister++;
                    ExecuteReadData(_lastReadData, completeTick, isContinued: true);
                }
                else
                {
                    // 最後のバイトが未読なら、DRQ は読まれるまで残る
                    _isBusy = false;
                }
                return true;
            }

            private void StartMotor()
            {
                _motorOffTick = null;
                if (!_motorOn)
                {
                    _motorOn = true;
                    _rotationOriginTick = _x1Clock.TotalTicks;
                    _motorReadyTick = _rotationOriginTick + MotorSpinUpTicks;
                }
            }

            private void ScheduleMotorOff()
            {
                if (_motorOn && _motorOffTick is null)
                {
                    _motorOffTick = _x1Clock.TotalTicks + MotorOffDelayTicks;
                }
            }

            private void UpdateMotorState()
            {
                if (_motorOffTick is not null && _x1Clock.TotalTicks >= _motorOffTick)
                {
                    _motorOn = false;
                    _motorOffTick = null;
                }
            }

            private void StoreComandType(byte value)
            {
                _commandType = 0 switch
                {
                    _ when (value & 0x80) == 0 => CommandType.I,
                    _ when (value & 0xc0) == 0x80 => CommandType.II,
                    _ when (value & 0xf0) == 0xd0 => CommandType.IV,
                    _ => CommandType.III,
                };
            }

            private void ExecuteRestore(byte command)
            {
                var (_, _, v, r) = DecodeCommandTypeIFlag(command);
                _stepDirection = -1;
                StartHeadMove(0, updateTrackRegister: true, v, r);
            }

            private void ExecuteSeek(byte command)
            {
                var (_, _, v, r) = DecodeCommandTypeIFlag(command);
                if (_dataRegister > _trackRegister)
                {
                    _stepDirection = 1;
                }
                else if (_dataRegister < _trackRegister)
                {
                    _stepDirection = -1;
                }
                StartHeadMove(_dataRegister, updateTrackRegister: true, v, r);
            }

            private void ExecuteStep(byte command)
            {
                var (u, _, v, r) = DecodeCommandTypeIFlag(command);
                StartStep(u, v, r);
            }

            private void ExecuteStepIn(byte command)
            {
                var (u, _, v, r) = DecodeCommandTypeIFlag(command);
                _stepDirection = 1;
                StartStep(u, v, r);
            }

            private void ExecuteStepOut(byte command)
            {
                var (u, _, v, r) = DecodeCommandTypeIFlag(command);
                _stepDirection = -1;
                StartStep(u, v, r);
            }

            private void ExecuteReadData(byte command, long currentTicks, bool isContinued = false)
            {
                var (m, s, e, c, a) = DecodeCommandTypeIIFlag(command);

                _crcError = false;
                _recordType = false;
                _recordNotFound = false;
                if (!isContinued)
                {
                    _lostData = false;
                    _dataRequest = false;
                }

                var disk = _disk[_selectedDrive];
                if (!IsDriveReady() || disk is null)
                {
                    _isBusy = false;
                    return;
                }

                _multiRecord = m;
                _lastReadData = command;
                _sectorBuffer = null;
                _sectorReadIndex = 0;

                var startTicks = currentTicks + (e && !isContinued ? HeadSettleTicks : 0);
                _isBusy = true;
                _pendingCommand = FdcCommand.ReadData;

                var track = _currentTrack[_selectedDrive];
                byte? sideCompare = c ? (byte)_selectedSide : null;
                var sector = disk.ReadSector(track, _selectedSide, _trackRegister, sideCompare, _sectorRegister);
                var ids = disk.GetSectorIds(track, _selectedSide);
                var waitTicks = GetTicksUntilSector(ids, sideCompare, startTicks);
                if (sector is null || waitTicks is null)
                {
                    _pendingRecordNotFound = true;
                    _busyUntilTick = startTicks + RecordNotFoundTimeoutTicks;
                    return;
                }

                _pendingRecordNotFound = false;
                _pendingSectorBuffer = sector.Data.ToArray();
                _pendingCrcError = sector.HasCrcError;
                _pendingDeletedData = sector.IsDeletedData;
                _busyUntilTick = startTicks + waitTicks.Value + IdToDataTicks;
            }

            private void ExecuteReadAddress(byte command)
            {
                var (_, _, e, _, _) = DecodeCommandTypeIIFlag(command);

                _crcError = false;
                _recordType = false;
                _recordNotFound = false;
                _lostData = false;

                var disk = _disk[_selectedDrive];
                if (!IsDriveReady() || disk is null)
                {
                    _isBusy = false;
                    return;
                }

                var currentTicks = _x1Clock.TotalTicks + (e ? HeadSettleTicks : 0);
                _isBusy = true;
                _pendingCommand = FdcCommand.ReadAddress;

                var ids = disk.GetSectorIds(_currentTrack[_selectedDrive], _selectedSide);
                if (ids.Count == 0)
                {
                    _pendingRecordNotFound = true;
                    _busyUntilTick = currentTicks + RecordNotFoundTimeoutTicks;
                    return;
                }

                var position = GetRotationPosition(currentTicks);
                var next = (position * ids.Count / CyclesPerRotation) + 1;
                var id = ids[(int)(next % ids.Count)];
                var crc = ComputeHeaderCrcCcitt(id);
                _pendingSectorBuffer = [id.C, id.H, id.R, id.N, (byte)(crc >> 8), (byte)crc];
                _pendingCrcError = id.HasCrcError;
                _busyUntilTick = currentTicks + (GetIdPosition(next, ids.Count) - position);
            }

            private void ExecuteForceInterrupt(byte command)
            {
                _isBusy = false;
                _pendingCommand = null;
                ResetTransferState();

                // X1 では INTRQ が CPU に接続されていないため、割り込み条件(bit0-3)は扱わない
            }

            private void StartStep(bool updateTrackRegister, bool verify, int stepRate)
            {
                _seekError = false;
                _crcError = false;

                var current = _currentTrack[_selectedDrive];
                if (updateTrackRegister)
                {
                    _trackRegister = (byte)(_trackRegister + _stepDirection);
                }
                if (current == 0 && _stepDirection < 0)
                {
                    _trackRegister = 0;
                }

                StartHeadMove(Math.Max(0, current + _stepDirection), false, verify, stepRate);
            }

            private void StartHeadMove(int targetTrack, bool updateTrackRegister, bool verify, int stepRate)
            {
                _seekError = false;
                _crcError = false;

                if (_disk[_selectedDrive] is null || targetTrack > DriveMaxTrack)
                {
                    _seekError = true;
                    _isBusy = false;
                    return;
                }
                if (updateTrackRegister)
                {
                    _trackRegister = (byte)targetTrack;
                }

                var currentTicks = _x1Clock.TotalTicks;
                _isBusy = true;
                _targetDrive = _selectedDrive;
                _targetTrack = targetTrack;
                _needVerifyTrack = verify;
                _pendingCommand = FdcCommand.Seek;
                var steps = Math.Abs(targetTrack - _currentTrack[_targetDrive]);
                _currentTrack[_targetDrive] = targetTrack;
                _headArrivalTick[_targetDrive] = currentTicks + (steps * StepTicks[stepRate]);
                _busyUntilTick = _headArrivalTick[_targetDrive] + (verify ? HeadSettleTicks : 0);
            }

            private byte GetStatusCommandTypeI()
            {
                byte status = 0x00;
                var isReady = IsDriveReady();
                if (!isReady)
                {
                    status |= 0x80;
                }
                if (_disk[_selectedDrive]?.WriteProtected == true)
                {
                    status |= 0x40;
                }
                if (isReady)
                {
                    status |= 0x20;
                }
                if (_seekError)
                {
                    status |= 0x10;
                }
                if (_crcError)
                {
                    status |= 0x08;
                }
                if (isReady && IsHeadAtTrack0())
                {
                    status |= 0x04;
                }
                if (IsIndexHoleDetected())
                {
                    status |= 0x02;
                }
                if (_isBusy)
                {
                    status |= 0x01;
                }

                return status;
            }

            private byte GetStatesCommanTypeII()
            {
                // まずはリードの場合のみ
                byte status = 0x00;
                var isReady = IsDriveReady();
                if (!isReady)
                {
                    status |= 0x80;
                }
                if (_recordType)
                {
                    status |= 0x20;
                }
                if (_recordNotFound)
                {
                    status |= 0x10;
                }
                if (_crcError)
                {
                    status |= 0x08;
                }
                if (_lostData)
                {
                    status |= 0x04;
                }
                if (_dataRequest)
                {
                    status |= 0x02;
                }
                if (_isBusy)
                {
                    status |= 0x01;
                }

                return status;
            }

            private bool IsDriveReady() =>
                _motorOn && _x1Clock.TotalTicks >= _motorReadyTick && _disk[_selectedDrive] is not null;

            private void ResetTransferState()
            {
                _dataRequest = false;
                _multiRecord = false;
                _sectorBuffer = null;
                _sectorReadIndex = 0;
                _pendingSectorBuffer = null;
                _pendingRecordNotFound = false;
                _pendingCrcError = false;
                _pendingDeletedData = false;
            }

            private bool IsIndexHoleDetected()
            {
                if (!_motorOn || _disk[_selectedDrive] == null)
                {
                    return false;
                }
                return GetRotationPosition(_x1Clock.TotalTicks) < IndexPulseWidthCycles;
            }

            private bool IsHeadAtTrack0() =>
                _currentTrack[_selectedDrive] == 0 && _x1Clock.TotalTicks >= _headArrivalTick[_selectedDrive];

            private long GetRotationPosition(long ticks) => (ticks - _rotationOriginTick) % CyclesPerRotation;

            private long? GetTicksUntilSector(IReadOnlyList<SectorId> ids, byte? side, long fromTicks)
            {
                for (var i = 0; i < ids.Count; i++)
                {
                    var id = ids[i];
                    if (id.C != _trackRegister || id.R != _sectorRegister || (side.HasValue && id.H != side.Value))
                    {
                        continue;
                    }

                    var wait = GetIdPosition(i, ids.Count) - GetRotationPosition(fromTicks);
                    return wait > 0 ? wait : wait + CyclesPerRotation;
                }
                return null;
            }
        }
    }
}
