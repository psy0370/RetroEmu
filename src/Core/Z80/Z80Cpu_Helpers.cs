using System.Numerics;

namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private static MicroCycle ReadImmediate(Action<Z80Cpu>? done = null, int t = 3) =>
                Read(
                    static c => c._state.PC,
                    c =>
                    {
                        c._state.PC++;
                        done?.Invoke(c);
                    },
                    t
                );

            private void FinishUnless(Condition condition)
            {
                if (!CheckCondition(condition))
                {
                    FinishInstruction();
                }
            }

            private void FinishInstruction() => _step = _cycles.Length;

            private void ApplyLdAIR(byte value)
            {
                _state.HalfCarry = false;
                _state.ParityOverflow = _state.IFF2;
                _state.Negative = false;
                SetValueBasedFlags(value);
                _state.A = value;
            }

            private void ApplyAddA(byte value) => _state.A = ApplyAddOrAdc(_state.A, value);

            private void ApplyAdcA(byte value) => _state.A = ApplyAddOrAdc(_state.A, value, true);

            private void ApplySubA(byte value) => _state.A = ApplySubOrSbc(_state.A, value);

            private void ApplySbcA(byte value) => _state.A = ApplySubOrSbc(_state.A, value, true);

            private void ApplyAndA(byte value)
            {
                var result = (byte)(_state.A & value);
                SetValueBasedFlags(result);
                SetLogOpResultFlags(result, true);
                _state.A = result;
            }

            private void ApplyOrA(byte value)
            {
                var result = (byte)(_state.A | value);
                SetValueBasedFlags(result);
                SetLogOpResultFlags(result, false);
                _state.A = result;
            }

            private void ApplyXorA(byte value)
            {
                var result = (byte)(_state.A ^ value);
                SetValueBasedFlags(result);
                SetLogOpResultFlags(result, false);
                _state.A = result;
            }

            private void ApplyCpA(byte value)
            {
                var result = _state.A - value;
                SetValueBasedFlags((byte)result, value);
                SetSubOrSbcResultFlags(_state.A, value, result);
            }

            private byte ApplyRld(byte value)
            {
                var (result, newValue) = ((byte)(_state.A & 0xf0 | value >> 4), (byte)(value << 4 | _state.A & 0x0f));
                SetValueBasedFlags(result);
                SetParityFlags(result);
                _state.A = result;

                return newValue;
            }

            private byte ApplyRrd(byte value)
            {
                var (result, newValue) = ((byte)(_state.A & 0xf0 | value & 0x0f), (byte)(_state.A << 4 | value >> 4));
                SetValueBasedFlags(result);
                SetParityFlags(result);
                _state.A = result;

                return newValue;
            }

            private void ApplyNeg()
            {
                var result = 0 - _state.A;
                SetValueBasedFlags((byte)result);
                SetSubOrSbcResultFlags(0, _state.A, result);

                _state.A = (byte)result;
            }

            private byte ApplyAddOrAdc(byte a, byte value, bool withCarry = false)
            {
                var result = a + value + (withCarry && _state.Carry ? 1 : 0);
                SetValueBasedFlags((byte)result);
                SetAddOrAdcResultFlags(a, value, result, true);

                return (byte)result;
            }

            private byte ApplySubOrSbc(byte a, byte value, bool withCarry = false)
            {
                var result = a - value - (withCarry && _state.Carry ? 1 : 0);
                SetValueBasedFlags((byte)result);
                SetSubOrSbcResultFlags(a, value, result);

                return (byte)result;
            }

            private byte ApplyInc8(byte value)
            {
                var result = (byte)(value + 1);
                SetValueBasedFlags(result);
                SetIncResultFlags(value);

                return result;
            }

            private byte ApplyDec8(byte value)
            {
                var result = (byte)(value - 1);
                SetValueBasedFlags(result);
                SetDecResultFlags(value);

                return result;
            }

            private void ApplyAddHlLow(Register16 source, bool withCarry = false)
            {
                _state.WZ = (ushort)(_state.HL + 1);
                _state.L = ApplyAddOrAdcLow(_state.L, _state.GetRegisterLow(source), withCarry);
            }

            private void ApplyAddHlHigh(Register16 source, bool withOverflow = false)
            {
                _state.H = ApplyAddOrAdcHigh(_state.H, _state.GetRegisterHigh(source), withOverflow);
            }

            private void ApplySbcHlLow(Register16 source, bool withCarry = false)
            {
                _state.WZ = (ushort)(_state.HL + 1);
                _state.L = ApplySbcLow(_state.L, _state.GetRegisterLow(source), withCarry);
            }

            private void ApplySbcHlHigh(Register16 source)
            {
                _state.H = ApplySbcHigh(_state.H, _state.GetRegisterHigh(source));
            }

            private void ApplyDaa()
            {
                var correction =
                    ((_state.Carry || _state.A > 0x99) ? 0x60 : 0)
                    | ((_state.HalfCarry || (_state.A & 0x0f) > 0x09) ? 0x06 : 0);
                var result = (byte)(_state.Negative ? _state.A - correction : _state.A + correction);
                _state.HalfCarry = ((_state.A ^ result) & 0x10) != 0;
                _state.Carry = _state.Carry || _state.A > 0x99;
                _state.A = result;
                SetValueBasedFlags(result);
                ApplyParityFlag(result);
            }

            private void ApplyCpl()
            {
                _state.A = (byte)~_state.A;
                _state.HalfCarry = true;
                _state.Negative = true;
                ApplyXyFlags(_state.A);
            }

            private void ApplyCcf()
            {
                _state.HalfCarry = _state.Carry;
                _state.Negative = false;
                _state.Carry = !_state.Carry;
                ApplyXyFlags(_state.A); // 現時点でQは未対応（X・YはAのコピーからセット）
            }

            private void ApplyScf()
            {
                _state.HalfCarry = false;
                _state.Negative = false;
                _state.Carry = true;
                ApplyXyFlags(_state.A); // 現時点でQは未対応（X・YはAのコピーからセット）
            }

            private void ApplyRlcA()
            {
                var a = _state.A;
                ApplyRotateA((a << 1) | (a >> 7), (a & 0x80) != 0);
            }

            private void ApplyRlA()
            {
                var a = _state.A;
                ApplyRotateA((a << 1) | (_state.Carry ? 0x01 : 0), (a & 0x80) != 0);
            }

            private void ApplyRrcA()
            {
                var a = _state.A;
                ApplyRotateA((a >> 1) | (a << 7), (a & 0x01) != 0);
            }

            private void ApplyRrA()
            {
                var a = _state.A;
                ApplyRotateA((a >> 1) | (_state.Carry ? 0x80 : 0), (a & 0x01) != 0);
            }

            private byte ApplyRlc(byte value)
            {
                return ApplyRotate((value << 1) | (value >> 7), (value & 0x80) != 0);
            }

            private byte ApplyRl(byte value)
            {
                return ApplyRotate((value << 1) | (_state.Carry ? 0x01 : 0), (value & 0x80) != 0);
            }

            private byte ApplyRrc(byte value)
            {
                return ApplyRotate((value >> 1) | (value << 7), (value & 0x01) != 0);
            }

            private byte ApplyRr(byte value)
            {
                return ApplyRotate((value >> 1) | (_state.Carry ? 0x80 : 0), (value & 0x01) != 0);
            }

            private byte ApplySla(byte value)
            {
                return ApplyRotate(value << 1, (value & 0x80) != 0);
            }

            private byte ApplySra(byte value)
            {
                return ApplyRotate((sbyte)value >> 1, (value & 0x01) != 0);
            }

            private byte ApplySrl(byte value)
            {
                return ApplyRotate(value >> 1, (value & 0x01) != 0);
            }

            private byte ApplySll(byte value)
            {
                return ApplyRotate(value << 1 | 0x01, (value & 0x80) != 0);
            }

            private void ApplyBit(int bit, byte value, byte undocumentedSource)
            {
                _state.Sign = bit == 7 && (value & 0x80) != 0;
                _state.Zero = (value & 0x01 << bit) == 0;
                _state.HalfCarry = true;
                _state.ParityOverflow = _state.Zero;
                _state.Negative = false;
                ApplyXyFlags(undocumentedSource);
            }

            private static byte ApplySet(int bit, byte value)
            {
                return (byte)(value | 0x01 << bit);
            }

            private static byte ApplyReset(int bit, byte value)
            {
                return (byte)(value & ~(0x01 << bit));
            }

            private void ApplyJump(Condition? condition = null)
            {
                _state.W = _data;

                if (condition is not { } cc || CheckCondition(cc))
                {
                    _state.PC = _state.WZ;
                }
            }

            private void ApplyJumpRelative()
            {
                _state.WZ = (ushort)(_state.PC + (sbyte)_data);
                _state.PC = _state.WZ;
            }

            private void ApplyInFlags(byte value)
            {
                SetValueBasedFlags(value);
                SetParityFlags(value);
            }

            private void ApplyBlockInOutFlags(int k)
            {
                _state.HalfCarry = k > 0xff;
                _state.Negative = (_data & 0x80) != 0;
                _state.Carry = k > 0xff;
                SetValueBasedFlags(_state.B);
                ApplyParityFlag((byte)((k & 0x07) ^ _state.B));
            }

            private void ApplyBlockInOutRepeatFlags()
            {
                int adjusted;
                if (_state.Carry)
                {
                    var negative = (_data & 0x80) != 0;
                    _state.HalfCarry = negative ? (_state.B & 0x0f) == 0x00 : (_state.B & 0x0f) == 0x0f;
                    adjusted = negative ? _state.B - 1 : _state.B + 1;
                }
                else
                {
                    adjusted = _state.B;
                }
                _state.ParityOverflow ^= (BitOperations.PopCount((uint)(adjusted & 0x07)) & 1) != 0;
                ApplyXyFlags(_state.W);
            }

            private byte ApplyAddOrAdcLow(byte lhs, byte rhs, bool withCarry)
            {
                var result = lhs + rhs + (withCarry && _state.Carry ? 1 : 0);
                _carryOrBorrow = (result & 0x0100) != 0;

                return (byte)result;
            }

            private byte ApplyAddOrAdcHigh(byte lhs, byte rhs, bool withOverflow)
            {
                var result = lhs + rhs + (_carryOrBorrow ? 1 : 0);
                SetAddOrAdcResultFlags(lhs, rhs, result, withOverflow);
                ApplyXyFlags((byte)result);

                return (byte)result;
            }

            private byte ApplySbcLow(byte lhs, byte rhs, bool withCarry)
            {
                var result = lhs - rhs - (withCarry && _state.Carry ? 1 : 0);
                _carryOrBorrow = (result & 0x0100) != 0;

                return (byte)result;
            }

            private byte ApplySbcHigh(byte lhs, byte rhs)
            {
                var result = lhs - rhs - (_carryOrBorrow ? 1 : 0);
                SetSubOrSbcResultFlags(lhs, rhs, result);
                ApplyXyFlags((byte)result);

                return (byte)result;
            }

            private static ushort Increment16(ushort value)
            {
                return (ushort)(value + 1);
            }

            private static ushort Decrement16(ushort value)
            {
                return (ushort)(value - 1);
            }

            private void SetValueBasedFlags(byte value, byte? undocumentedSource = null)
            {
                _state.Sign = (value & 0x80) != 0x00;
                _state.Zero = value == 0x00;
                ApplyXyFlags(undocumentedSource ?? value);
            }

            private void SetValueBasedFlags(ushort value)
            {
                _state.Sign = (value & 0x8000) != 0x00;
                _state.Zero = value == 0x0000;
            }

            private void SetAddOrAdcResultFlags(byte lhs, byte rhs, int result, bool withOverflow)
            {
                _state.HalfCarry = ((lhs ^ rhs ^ result) & 0x10) != 0;
                _state.Negative = false;
                _state.Carry = (result & 0x100) != 0;
                if (withOverflow)
                {
                    _state.ParityOverflow = (~(lhs ^ rhs) & (lhs ^ result) & 0x80) != 0;
                }
            }

            private void SetSubOrSbcResultFlags(byte lhs, byte rhs, int result)
            {
                _state.HalfCarry = ((lhs ^ rhs ^ result) & 0x10) != 0;
                _state.ParityOverflow = ((lhs ^ rhs) & (lhs ^ result) & 0x80) != 0;
                _state.Negative = true;
                _state.Carry = (result & 0x100) != 0;
            }

            private void SetLogOpResultFlags(byte result, bool halfCarry)
            {
                _state.HalfCarry = halfCarry;
                _state.Negative = false;
                _state.Carry = false;
                ApplyParityFlag(result);
            }

            private void SetParityFlags(byte result)
            {
                _state.HalfCarry = false;
                _state.Negative = false;
                ApplyParityFlag(result);
            }

            private void SetIncResultFlags(byte oldValue)
            {
                _state.HalfCarry = (oldValue & 0x0f) == 0x0f;
                _state.ParityOverflow = oldValue == 0x7f;
                _state.Negative = false;
            }

            private void SetDecResultFlags(byte oldValue)
            {
                _state.HalfCarry = (oldValue & 0x0f) == 0;
                _state.ParityOverflow = oldValue == 0x80;
                _state.Negative = true;
            }

            private void ApplyRotateA(int result, bool carry)
            {
                _state.A = (byte)result;
                _state.HalfCarry = false;
                _state.Negative = false;
                _state.Carry = carry;
                ApplyXyFlags((byte)result);
            }

            private byte ApplyRotate(int result, bool carry)
            {
                _state.HalfCarry = false;
                _state.Negative = false;
                _state.Carry = carry;
                SetValueBasedFlags((byte)result);
                ApplyParityFlag((byte)result);

                return (byte)result;
            }

            private void ApplyBlockTransferFlags()
            {
                _state.HalfCarry = false;
                _state.ParityOverflow = _state.BC != 0x0000;
                _state.Negative = false;
                ApplyBlockXyFlags((byte)(_state.A + _data));
            }

            private void ApplySearchFlags()
            {
                var result = _state.A - _data;
                SetValueBasedFlags((byte)result);

                _state.HalfCarry = ((_state.A ^ _data ^ result) & 0x10) != 0;
                _state.ParityOverflow = _state.BC != 0x0000;
                _state.Negative = true;
                ApplyBlockXyFlags((byte)(result - (_state.HalfCarry ? 1 : 0)));
            }

            private void ApplyXyFlags(byte value)
            {
                _state.X = (value & 0x08) != 0;
                _state.Y = (value & 0x20) != 0;
            }

            private void ApplyBlockXyFlags(byte value)
            {
                // Xフラグ：ビット3、Yフラグ：ビット1
                _state.X = (value & 0x08) != 0;
                _state.Y = (value & 0x02) != 0;
            }

            private void ApplyParityFlag(byte value)
            {
                _state.ParityOverflow = (BitOperations.PopCount(value) & 0x01) == 0;
            }

            private bool CheckCondition(Condition condition)
            {
                return condition switch
                {
                    Condition.NonZero => !_state.Zero,
                    Condition.Zero => _state.Zero,
                    Condition.NoCarry => !_state.Carry,
                    Condition.Carry => _state.Carry,
                    Condition.ParityOdd => !_state.ParityOverflow,
                    Condition.ParityEven => _state.ParityOverflow,
                    Condition.SignPositive => !_state.Sign,
                    Condition.SignNegative => _state.Sign,
                    _ => throw new ArgumentException($"未定義の条件: {condition}"),
                };
            }
        }
    }
}
