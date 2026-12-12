namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private byte ApplyInc(byte oldValue)
            {
                var newValue = (byte)(oldValue + 1);
                SetValueBasedFlags(newValue);
                SetIncResultFlags(oldValue);

                return newValue;
            }

            private byte ApplyDec(byte oldValue)
            {
                var newValue = (byte)(oldValue - 1);
                SetValueBasedFlags(newValue);
                SetDecResultFlags(oldValue);

                return newValue;
            }

            private void SetValueBasedFlags(byte value)
            {
                _state.Sign = (value & 0x80) != 0x00;
                _state.Zero = value == 0x00;
                _state.Undocumented3 = (value & 0x08) != 0x00;
                _state.Undocumented5 = (value & 0x20) != 0x00;
            }

            private void SetIncResultFlags(byte oldValue)
            {
                _state.HalfCarry = (oldValue & 0x0f) == 0x0f;
                _state.ParityOverflow = oldValue == 0x7f;
                _state.Negative = false;
            }

            private void SetDecResultFlags(byte oldValue)
            {
                _state.HalfCarry = (oldValue & 0x0f) == 0x00;
                _state.ParityOverflow = oldValue == 0x80;
                _state.Negative = true;
            }
        }
    }
}
