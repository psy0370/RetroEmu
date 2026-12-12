using System.Numerics;

namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private byte ApplyAddOrAdc(byte a, byte value, bool withCarry = false)
            {
                var result = a + value + (withCarry && _state.Carry ? 1 : 0);
                SetValueBasedFlags((byte)result);
                SetAddOrAdcResultFlags(a, value, result);

                return (byte)result;
            }

            private byte ApplySubOrSbc(byte a, byte value, bool withCarry = false)
            {
                var result = a - value - (withCarry && _state.Carry ? 1 : 0);
                SetValueBasedFlags((byte)result);
                SetSubOrSbcResultFlags(a, value, result);

                return (byte)result;
            }

            private byte ApplyAnd(byte a, byte value)
            {
                var result = (byte)(a & value);
                SetValueBasedFlags(result);
                SetLogOpResultFlags(result, true);
                return result;
            }

            private byte ApplyOr(byte a, byte value)
            {
                var result = (byte)(a | value);
                SetValueBasedFlags(result);
                SetLogOpResultFlags(result, false);

                return result;
            }

            private byte ApplyXor(byte a, byte value)
            {
                var result = (byte)(a ^ value);
                SetValueBasedFlags(result);
                SetLogOpResultFlags(result, false);

                return result;
            }

            private void ApplyCp(byte a, byte value)
            {
                var result = a - value;
                SetValueBasedFlags((byte)result, value);
                SetSubOrSbcResultFlags(a, value, result);
            }

            private byte ApplyInc(byte value)
            {
                var result = (byte)(value + 1);
                SetValueBasedFlags(result);
                SetIncResultFlags(value);

                return result;
            }

            private byte ApplyDec(byte value)
            {
                var result = (byte)(value - 1);
                SetValueBasedFlags(result);
                SetDecResultFlags(value);

                return result;
            }

            private void SetValueBasedFlags(byte value, byte? undocumentedSource = null)
            {
                _state.Sign = (value & 0x80) != 0x00;
                _state.Zero = value == 0x00;
                _state.Undocumented3 = ((undocumentedSource ?? value) & 0x08) != 0;
                _state.Undocumented5 = ((undocumentedSource ?? value) & 0x20) != 0;
            }

            private void SetAddOrAdcResultFlags(byte a, byte value, int result)
            {
                _state.HalfCarry = ((a ^ value ^ result) & 0x10) != 0;
                _state.ParityOverflow = (~(a ^ value) & (a ^ result) & 0x80) != 0;
                _state.Negative = false;
                _state.Carry = (result & 0x100) != 0;
            }

            private void SetSubOrSbcResultFlags(byte a, byte value, int result)
            {
                _state.HalfCarry = ((a ^ value ^ result) & 0x10) != 0;
                _state.ParityOverflow = ((a ^ value) & (a ^ result) & 0x80) != 0;
                _state.Negative = true;
                _state.Carry = (result & 0x100) != 0;
            }

            private void SetLogOpResultFlags(byte result, bool halfCarry)
            {
                _state.HalfCarry = halfCarry;
                _state.ParityOverflow = (BitOperations.PopCount(result) & 0x01) == 0;
                _state.Negative = false;
                _state.Carry = false;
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
        }
    }
}
