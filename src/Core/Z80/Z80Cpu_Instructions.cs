namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private void ExecuteNop()
            {
                BeginOpCodeFetch();
            }

            private void ExecuteLdRegReg(Register8 dstReg, Register8 srcReg)
            {
                _state.SetRegister(dstReg, _state.GetRegister(srcReg));
                BeginOpCodeFetch();
            }

            private void BeginLdRegImm8(Register8 dstReg)
            {
                BeginMemoryRead(_state.PC, 3, value =>
                {
                    _state.SetRegister(dstReg, value);
                    _state.PC++;
                    BeginOpCodeFetch();
                });
            }

            private void BeginLdRegIndirectHl(Register8 dstReg)
            {
                BeginMemoryRead(_state.HL, 3, value =>
                {
                    _state.SetRegister(dstReg, value);
                    BeginOpCodeFetch();
                });
            }

            private void BeginLdIndirectHlReg(Register8 srcReg)
            {
                BeginMemoryWrite(_state.HL, _state.GetRegister(srcReg), 3, BeginOpCodeFetch);
            }

            private void BeginLdIndirectHlImm8()
            {
                BeginMemoryRead(_state.PC, 3, value =>
                {
                    _state.PC++;
                    BeginMemoryWrite(_state.HL, value, 3, BeginOpCodeFetch);
                });
            }

            private void ExecuteIncReg(Register8 dstReg)
            {
                var newValue = ApplyInc(_state.GetRegister(dstReg));
                _state.SetRegister(dstReg, newValue);
                BeginOpCodeFetch();
            }

            private void ExecuteDecReg(Register8 dstReg)
            {
                var newValue = ApplyDec(_state.GetRegister(dstReg));
                _state.SetRegister(dstReg, newValue);
                BeginOpCodeFetch();
            }

            private void BeginIncIndirectHl()
            {
                BeginMemoryRead(_state.HL, 3, value =>
                {
                    BeginInternal(1, () =>
                    {
                        var newValue = ApplyInc(value);
                        BeginMemoryWrite(_state.HL, newValue, 3, BeginOpCodeFetch);
                    });
                });
            }

            private void BeginDecIndirectHl()
            {
                BeginMemoryRead(_state.HL, 3, value =>
                {
                    BeginInternal(1, () =>
                    {
                        var newValue = ApplyDec(value);
                        BeginMemoryWrite(_state.HL, newValue, 3, BeginOpCodeFetch);
                    });
                });
            }

            private void HandleUnimplementedOpcode(byte opcode)
            {
                throw new NotSupportedException($"未対応のオペコード 0x{opcode:X2}");
            }
        }
    }
}
