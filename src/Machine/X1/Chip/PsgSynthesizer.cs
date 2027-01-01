namespace RetroEmu
{
    namespace Machine.X1.Chip
    {
        internal class PsgSynthesizer
        {
            private const int SampleRate = 44100;

            private const int RegisterCount = 14;

            private const int ChannelCount = 3;

            private const int CpuTicksPerStep = 16;

            private const long UnitsPerSample = (long)X1Timing.CpuClock;

            private const double MaxAmplitude = 24000.0;

            private const double DcFilterCoefficient = 0.999;

            private static readonly double[] VolumeTable = CreateVolumeTable();

            private readonly byte[] _registers = new byte[RegisterCount];

            private readonly int[] _toneCounter = new int[ChannelCount];

            private readonly bool[] _toneOutput = new bool[ChannelCount];

            private short[] _buffer = new short[(int)(SampleRate / X1Timing.Fps) + 2];

            private int _ticksUntilStep = CpuTicksPerStep;

            private int _noiseCounter;

            private int _noiseShiftRegister = 1;

            private int _envelopeCounter;

            private int _envelopeStep;

            private int _envelopeAttack;

            private bool _envelopeHold;

            private bool _envelopeAlternate;

            private bool _envelopeHolding;

            private double _level;

            private long _sampleUnits;

            private double _sampleSum;

            private double _dcPreviousInput;

            private double _dcPreviousOutput;

            private int _sampleCount;

            public ReadOnlyMemory<short> Buffer => _buffer.AsMemory(0, _sampleCount);

            internal PsgSynthesizer()
            {
                RestartEnvelope();
            }

            public void Generate(IReadOnlyList<RegisterWriteEntry> writes, long frameTicks)
            {
                _sampleCount = 0;
                EnsureBufferCapacity(frameTicks);

                var currentTick = 0L;
                for (var i = 0; i < writes.Count; i++)
                {
                    var entry = writes[i];
                    var writeTick = Math.Clamp(entry.Tick, currentTick, frameTicks);
                    Advance(writeTick - currentTick);
                    currentTick = writeTick;
                    WriteRegister(entry.Address, entry.Value);
                }
                Advance(frameTicks - currentTick);
            }

            private static double[] CreateVolumeTable()
            {
                var table = new double[16];
                for (var i = 1; i < table.Length; i++)
                {
                    table[i] = Math.Pow(2.0, (i - 15) / 2.0);
                }
                return table;
            }

            private void EnsureBufferCapacity(long frameTicks)
            {
                var required = (int)((_sampleUnits + (frameTicks * SampleRate)) / UnitsPerSample);
                if (_buffer.Length < required)
                {
                    _buffer = new short[required];
                }
            }

            private void WriteRegister(byte address, byte value)
            {
                if (address >= RegisterCount)
                {
                    return;
                }

                _registers[address] = value;
                if (address == 13)
                {
                    RestartEnvelope();
                }
                UpdateLevel();
            }

            private void Advance(long ticks)
            {
                while (ticks > 0)
                {
                    var span = (int)Math.Min(ticks, _ticksUntilStep);
                    AccumulateSample(span);
                    ticks -= span;
                    _ticksUntilStep -= span;

                    if (_ticksUntilStep == 0)
                    {
                        _ticksUntilStep = CpuTicksPerStep;
                        StepGenerators();
                        UpdateLevel();
                    }
                }
            }

            private void AccumulateSample(int ticks)
            {
                var units = (long)ticks * SampleRate;
                while (_sampleUnits + units >= UnitsPerSample)
                {
                    var consumed = UnitsPerSample - _sampleUnits;
                    _sampleSum += _level * consumed;
                    EmitSample(_sampleSum / UnitsPerSample);

                    units -= consumed;
                    _sampleUnits = 0;
                    _sampleSum = 0.0;
                }
                _sampleSum += _level * units;
                _sampleUnits += units;
            }

            private void EmitSample(double input)
            {
                var output = input - _dcPreviousInput + (DcFilterCoefficient * _dcPreviousOutput);
                _dcPreviousInput = input;
                _dcPreviousOutput = output;

                _buffer[_sampleCount++] = (short)Math.Clamp(
                    Math.Round(output * MaxAmplitude),
                    short.MinValue,
                    short.MaxValue
                );
            }

            private void StepGenerators()
            {
                for (var channel = 0; channel < ChannelCount; channel++)
                {
                    var period = Math.Max(1, _registers[channel * 2] | (_registers[(channel * 2) + 1] << 8));
                    if (++_toneCounter[channel] >= period)
                    {
                        _toneCounter[channel] = 0;
                        _toneOutput[channel] = !_toneOutput[channel];
                    }
                }

                if (++_noiseCounter >= Math.Max(1, (int)_registers[6]) * 2)
                {
                    _noiseCounter = 0;

                    var feedback = (_noiseShiftRegister ^ (_noiseShiftRegister >> 3)) & 1;
                    _noiseShiftRegister = (_noiseShiftRegister >> 1) | (feedback << 16);
                }

                var envelopePeriod = _registers[11] | (_registers[12] << 8);
                if (++_envelopeCounter >= Math.Max(1, envelopePeriod * 2))
                {
                    _envelopeCounter = 0;
                    StepEnvelope();
                }
            }

            private void RestartEnvelope()
            {
                var shape = _registers[13];
                var isAttack = (shape & 0x04) != 0;

                _envelopeAttack = isAttack ? 0x0f : 0x00;
                if ((shape & 0x08) == 0)
                {
                    _envelopeHold = true;
                    _envelopeAlternate = isAttack;
                }
                else
                {
                    _envelopeHold = (shape & 0x01) != 0;
                    _envelopeAlternate = (shape & 0x02) != 0;
                }
                _envelopeCounter = 0;
                _envelopeStep = 15;
                _envelopeHolding = false;
            }

            private void StepEnvelope()
            {
                if (_envelopeHolding)
                {
                    return;
                }
                if (--_envelopeStep >= 0)
                {
                    return;
                }

                if (_envelopeAlternate)
                {
                    _envelopeAttack ^= 0x0f;
                }
                _envelopeHolding = _envelopeHold;
                _envelopeStep = _envelopeHold ? 0 : 15;
            }

            private void UpdateLevel()
            {
                var mixer = _registers[7];
                var noiseOutput = (_noiseShiftRegister & 1) != 0;
                var envelopeVolume = _envelopeStep ^ _envelopeAttack;

                var sum = 0.0;
                for (var channel = 0; channel < ChannelCount; channel++)
                {
                    var tone = _toneOutput[channel] || (mixer & (0x01 << channel)) != 0;
                    var noise = noiseOutput || (mixer & (0x08 << channel)) != 0;
                    if (tone && noise)
                    {
                        var volume = _registers[8 + channel];
                        sum += VolumeTable[(volume & 0x10) != 0 ? envelopeVolume : volume & 0x0f];
                    }
                }
                _level = sum / ChannelCount;
            }
        }
    }
}
