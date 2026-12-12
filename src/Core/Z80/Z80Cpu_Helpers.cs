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

            private void SetValueBasedFlags(byte value)
            {
                _state.Sign = (value & 0x80) != 0x00;
                _state.Zero = value == 0x00;
                _state.Undocumented3 = (value & 0x08) != 0;
                _state.Undocumented5 = (value & 0x20) != 0;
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
