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
            public event Action<string>? OnUnhandledIo;

            public ReadOnlyMemory<uint> RenderringBuffer => _x1Screen.Buffer;

            private readonly X1Rom _x1Rom;

            private readonly X1Palette _x1Palette;

            private readonly X1Pcg _x1Pcg;

            private readonly X1Text _x1Text;

            private readonly X1Gram _x1Gram;

            private readonly X1Keyboard _x1Keyboard;

            private readonly X1Screen _x1Screen;

            private readonly SubCpu80C49 _subCpu80C49;

            private readonly Ppi8255 _ppi8255;

            private readonly FdcMb8877 _fdcMb8877;

            private readonly CrtcHd46505SP _crtcHd46505SP;

            private readonly X1Bus _bus;

            private readonly Z80Cpu _cpu;

            private readonly long _frequency;

            private readonly double _frameIntervalTicks;

            private double _cycleCarry = 0.0;

            private double _nextFrameTick;

            private long _totalTikcs;

            public X1Machine(string biosPath, List<string> imagePath, Func<X1Key, bool> inputFunc)
            {
                _x1Rom = new X1Rom(biosPath);
                _x1Keyboard = new X1Keyboard(inputFunc);
                _x1Palette = new X1Palette();
                _x1Text = new X1Text();
                _x1Gram = new X1Gram();
                _subCpu80C49 = new SubCpu80C49(_x1Keyboard);
                _crtcHd46505SP = new CrtcHd46505SP()
                {
                    GetTotalTicks = () => _totalTikcs,
                };
                _ppi8255 = new Ppi8255(_crtcHd46505SP)
                {
                    GetTotalTicks = () => _totalTikcs,
                };
                _fdcMb8877 = new FdcMb8877
                {
                    GetTotalTicks = () => _totalTikcs,
                };
                foreach (var (index, path) in imagePath.Index())
                {
                    _fdcMb8877.InsertDisk(index, path);
                }
                _x1Pcg = new X1Pcg(_x1Rom, _x1Text, _crtcHd46505SP);
                _bus = new X1Bus(
                    _x1Rom,
                    _x1Palette,
                    _x1Pcg,
                    _x1Text,
                    _x1Gram,
                    _subCpu80C49,
                    _ppi8255,
                    _fdcMb8877,
                    _crtcHd46505SP
                );
                _x1Screen = new X1Screen(_x1Rom, _x1Palette, _x1Pcg, _x1Text, _x1Gram, _crtcHd46505SP);

                _cpu = new Z80Cpu(_bus, _bus)
                {
                    FetchM1WaitStates = _bus.GetM1WaitStates,
                    FetchInterruptVector = _subCpu80C49.AcknowledgeInterrupt,
                };
                _cpu.Reset();

                _frequency = Stopwatch.Frequency;
                _frameIntervalTicks = _frequency / X1Timing.Fps;
                _nextFrameTick = Stopwatch.GetTimestamp();

                _subCpu80C49.InterruptLineChanged += l => _cpu.IntLine = l;
                _bus.OnUnhandledIo += (p, d, v) => OnUnhandledIo?.Invoke($"{_cpu.State.PC:X4}:{p:X4}:{d}:{v:X2}");
            }

            public void Frame()
            {
                _x1Keyboard.PollKeys();

                var budget = X1Timing.CpuTicksPerFrame + _cycleCarry;
                var cpuTicks = (int)budget;
                _cycleCarry = budget - cpuTicks;

                for (var i = 0; i < cpuTicks; i++)
                {
                    _cpu.Tick();
                    _totalTikcs++;
                }

                _nextFrameTick += _frameIntervalTicks;
            }

            public void WaitForNextFrame()
            {
                while (Stopwatch.GetTimestamp() < _nextFrameTick)
                {
                    var remainingTicks = _nextFrameTick - Stopwatch.GetTimestamp();
                    var remainingMs = remainingTicks * 1000.0 / _frequency;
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

            public void Render() => _x1Screen.Render();
        }
    }
}
