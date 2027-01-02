using RetroEmu.Machine.X1.Media;

namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        public readonly record struct FloppyDriveStatus(bool HasDisk, bool IsLampOn);

        internal class X1Fdd
        {
            public const int DriveCount = 4;

            public const int MaxTrack = 41;

            public const int CyclesPerRotation = 800000;

            private const int IndexPulseWidthCycles = 12000;

            private const long MotorSpinUpTicks = (long)(X1Timing.CpuClock * 0.56);

            // LS123(R13が68kΩ、C17が47µF、約0.9秒) (CZ-851C/852C(X1turbo)回路図(Oh!MZ誌) / p.6)
            private const long MotorOffDelayTicks = (long)(X1Timing.CpuClock * 0.9);

            private readonly X1Clock _x1Clock;

            private readonly IFloppyDisk?[] _disk = new IFloppyDisk[DriveCount];

            private readonly int[] _currentTrack = new int[DriveCount];

            private readonly long[] _headArrivalTick = new long[DriveCount];

            private bool _motorOn;

            private long _motorReadyTick;

            private long _rotationOriginTick;

            private long? _motorOffTick;

            public event Action? ControlChanging;

            public IFloppyDisk? SelectedDisk => _disk[SelectedDrive];

            public int CurrentTrack => _currentTrack[SelectedDrive];

            public int SelectedDrive { get; private set; }

            public int SelectedSide { get; private set; }

            public bool IsReady =>
                IsMotorOn && _x1Clock.TotalTicks >= _motorReadyTick && SelectedDisk is not null;

            // _currentTrack はシーク開始時に更新されるため、到着時刻もあわせて判定する
            public bool IsTrack0 => CurrentTrack == 0 && _x1Clock.TotalTicks >= _headArrivalTick[SelectedDrive];

            public bool IsIndexHoleDetected =>
                IsMotorOn && SelectedDisk is not null &&
                GetRotationPosition(_x1Clock.TotalTicks) < IndexPulseWidthCycles;

            public bool IsWriteProtected => SelectedDisk?.WriteProtected == true;

            private bool IsMotorOn =>
                _motorOn && (_motorOffTick is null || _x1Clock.TotalTicks < _motorOffTick);

            internal X1Fdd(X1Clock x1Clock)
            {
                _x1Clock = x1Clock;
            }

            public void InsertDisk(int driveNo, string path)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));
                ValidateDriveNo(driveNo);

                _disk[driveNo] = FloppyDiskLoader.Load(path);
            }

            public void EjectDisk(int driveNo)
            {
                ValidateDriveNo(driveNo);

                _disk[driveNo] = null;
            }

            public FloppyDriveStatus GetDriveStatus(int driveNo)
            {
                ValidateDriveNo(driveNo);

                return new(HasDisk: _disk[driveNo] is not null, IsLampOn: IsMotorOn && SelectedDrive == driveNo);
            }

            public IFloppyDisk? GetDisk(int driveNo) => _disk[driveNo];

            public void WritePort0ffc(byte value)
            {
                ControlChanging?.Invoke();

                if ((value & 0x80) != 0)
                {
                    StartMotor();
                }
                else
                {
                    ScheduleMotorOff();
                }
                SelectedSide = (value & 0x10) >> 4;
                SelectedDrive = value & 0x03;
            }

            public void MoveHead(int drive, int track, long arrivalTick)
            {
                _currentTrack[drive] = track;
                _headArrivalTick[drive] = arrivalTick;
            }

            public long GetRotationPosition(long ticks) => (ticks - _rotationOriginTick) % CyclesPerRotation;

            private void StartMotor()
            {
                if (!IsMotorOn)
                {
                    _motorOn = true;
                    _rotationOriginTick = _x1Clock.TotalTicks;
                    _motorReadyTick = _rotationOriginTick + MotorSpinUpTicks;
                }
                _motorOffTick = null;
            }

            private void ScheduleMotorOff()
            {
                if (IsMotorOn && _motorOffTick is null)
                {
                    _motorOffTick = _x1Clock.TotalTicks + MotorOffDelayTicks;
                }
            }

            private void ValidateDriveNo(int driveNo)
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(driveNo, 0, nameof(driveNo));
                ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(driveNo, DriveCount, nameof(driveNo));
            }
        }
    }
}
