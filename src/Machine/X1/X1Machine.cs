using System.Diagnostics;
using RetroEmu.Core.Z80;
using RetroEmu.Machine.X1.Chip;
using RetroEmu.Machine.X1.Hardware;

namespace RetroEmu
{
    namespace Machine.X1
    {
        public class X1Machine
        {
            public const int FloppyDriveCount = X1Fdd.DriveCount;

            private readonly X1Clock _x1Clock;

            private readonly X1Rom _x1Rom;

            private readonly X1Palette _x1Palette;

            private readonly X1Pcg _x1Pcg;

            private readonly X1Text _x1Text;

            private readonly X1Gram _x1Gram;

            private readonly X1Keyboard _x1Keyboard;

            private readonly X1Joystick _x1Joystick;

            private readonly X1Screen _x1Screen;

            private readonly X1Fdd _x1Fdd;

            private readonly SubCpu80C49 _subCpu80C49;

            private readonly Ppi8255 _ppi8255;

            private readonly FdcMb8877 _fdcMb8877;

            private readonly CrtcHd46505SP _crtcHd46505SP;

            private readonly PsgAy38910 _psgAy38910;

            private readonly X1Bus _bus;

            private readonly Z80Cpu _cpu;

            private double _frameIntervalTicks;

            private double _cycleCarry = 0.0;

            private double _nextFrameTick;

            public X1Machine(string biosPath, List<string> imagePath, IX1Input input)
            {
                _x1Clock = new X1Clock();
                _x1Rom = new X1Rom(biosPath);
                _x1Keyboard = new X1Keyboard(input);
                _x1Joystick = new X1Joystick(input);
                _x1Palette = new X1Palette();
                _x1Text = new X1Text();
                _x1Gram = new X1Gram();
                _x1Fdd = new X1Fdd(_x1Clock);
                _subCpu80C49 = new SubCpu80C49(_x1Keyboard);
                _crtcHd46505SP = new CrtcHd46505SP(_x1Clock);
                _ppi8255 = new Ppi8255(_x1Clock, _crtcHd46505SP);
                _fdcMb8877 = new FdcMb8877(_x1Clock, _x1Fdd);
                _psgAy38910 = new PsgAy38910(_x1Clock, _x1Joystick);
                _x1Pcg = new X1Pcg(_x1Rom, _x1Text, _crtcHd46505SP);
                _bus = new X1Bus(
                    _x1Rom,
                    _x1Palette,
                    _x1Pcg,
                    _x1Text,
                    _x1Gram,
                    _x1Fdd,
                    _subCpu80C49,
                    _ppi8255,
                    _fdcMb8877,
                    _crtcHd46505SP,
                    _psgAy38910
                );
                _x1Screen = new X1Screen(_x1Rom, _x1Palette, _x1Pcg, _x1Text, _x1Gram, _ppi8255, _crtcHd46505SP);

                _cpu = new Z80Cpu(_bus, _bus)
                {
                    FetchM1WaitStates = _bus.GetM1WaitStates,
                    FetchInterruptVector = _subCpu80C49.AcknowledgeInterrupt,
                };
                _cpu.Reset();

                _nextFrameTick = Stopwatch.GetTimestamp();

                _subCpu80C49.InterruptLineChanged += l => _cpu.IntLine = l;
                _bus.OnUnhandledIo += (p, d, v) => OnUnhandledIo?.Invoke($"{_cpu.State.PC:X4}:{p:X4}:{d}:{v:X2}");

                SetFloppyDisk(imagePath);
                _x1Clock.BeginFrame(
                    X1Timing.DefaultHorizontalTotal,
                    X1Timing.DefaultDotsPerChar,
                    X1Timing.DefaultLinesPerFrame
                );
            }

            public event Action<string>? OnUnhandledIo;

            public ReadOnlyMemory<uint> RenderringBuffer => _x1Screen.Buffer;

            public ReadOnlyMemory<short> AudioBuffer => _psgAy38910.Buffer;

            public FloppyDriveStatus GetFloppyDriveStatus(int driveNo) => _x1Fdd.GetDriveStatus(driveNo);

            public void InsertDisk(int driveNo, string path) => _x1Fdd.InsertDisk(driveNo, path);

            public void EjectDisk(int driveNo) => _x1Fdd.EjectDisk(driveNo);

            public void Frame()
            {
                var dotsPerChar = _ppi8255.IsColumn40 ? 16 : 8;
                _x1Clock.BeginFrame(_crtcHd46505SP.HorizontalTotal, dotsPerChar, _crtcHd46505SP.LinesPerFrame);

                _x1Keyboard.PollKeys();

                var budget = _x1Clock.TicksPerFrame + _cycleCarry;
                var cpuTicks = (int)budget;
                _cycleCarry = budget - cpuTicks;

                var displayEndTick = (int)Math.Min(
                    cpuTicks,
                    (long)cpuTicks * _crtcHd46505SP.DisplayLines / _crtcHd46505SP.LinesPerFrame
                );
                for (var i = 0; i < displayEndTick; i++)
                {
                    _cpu.Tick();
                    _x1Clock.Advance(1);
                }
                _x1Screen.Render();
                for (var i = displayEndTick; i < cpuTicks; i++)
                {
                    _cpu.Tick();
                    _x1Clock.Advance(1);
                }
                _psgAy38910.GenerateSamples();

                _frameIntervalTicks = Stopwatch.Frequency * _x1Clock.TicksPerFrame / X1Timing.CpuClock;
                _nextFrameTick += _frameIntervalTicks;
            }

            public void WaitForNextFrame()
            {
                while (Stopwatch.GetTimestamp() < _nextFrameTick)
                {
                    var remainingTicks = _nextFrameTick - Stopwatch.GetTimestamp();
                    var remainingMs = remainingTicks * 1000.0 / Stopwatch.Frequency;
                    if (remainingMs > 2.0)
                    {
                        Thread.Sleep(1);
                    }
                    else
                    {
                        Thread.SpinWait(50);
                    }
                }

                var now = Stopwatch.GetTimestamp();
                if (now - _nextFrameTick > _frameIntervalTicks * 2)
                {
                    _nextFrameTick = now;
                }
            }

            private void SetFloppyDisk(List<string> imagePath)
            {
                foreach (var (index, path) in imagePath.Index())
                {
                    _x1Fdd.InsertDisk(index, path);
                }
            }
        }
    }
}
