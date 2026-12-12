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

            private void ExecuteAddReg(Register8 srcReg)
            {
                var result = ApplyAddOrAdc(_state.A, _state.GetRegister(srcReg));
                _state.A = result;
                BeginOpCodeFetch();
            }

            private void ExecuteAdcReg(Register8 srcReg)
            {
                var result = ApplyAddOrAdc(_state.A, _state.GetRegister(srcReg), true);
                _state.A = result;
                BeginOpCodeFetch();
            }

            private void ExecuteSubReg(Register8 srcReg)
            {
                var result = ApplySubOrSbc(_state.A, _state.GetRegister(srcReg));
                _state.A = result;
                BeginOpCodeFetch();
            }

            private void ExecuteSbcReg(Register8 srcReg)
            {
                var result = ApplySubOrSbc(_state.A, _state.GetRegister(srcReg), true);
                _state.A = result;
                BeginOpCodeFetch();
            }

            private void ExecuteAndReg(Register8 srcReg)
            {
                var result = ApplyAnd(_state.A, _state.GetRegister(srcReg));
                _state.A = result;
                BeginOpCodeFetch();
            }

            private void ExecuteOrReg(Register8 srcReg)
            {
                var result = ApplyOr(_state.A, _state.GetRegister(srcReg));
                _state.A = result;
                BeginOpCodeFetch();
            }

            private void ExecuteXorReg(Register8 srcReg)
            {
                var result = ApplyXor(_state.A, _state.GetRegister(srcReg));
                _state.A = result;
                BeginOpCodeFetch();
            }

            private void ExecuteCpReg(Register8 srcReg)
            {
                ApplyCp(_state.A, _state.GetRegister(srcReg));
                BeginOpCodeFetch();
            }

            private void ExecuteIncReg(Register8 register)
            {
                var result = ApplyInc(_state.GetRegister(register));
                _state.SetRegister(register, result);
                BeginOpCodeFetch();
            }

            private void ExecuteDecReg(Register8 register)
            {
                var result = ApplyDec(_state.GetRegister(register));
                _state.SetRegister(register, result);
                BeginOpCodeFetch();
            }

            private void BeginIncIndirectHl()
            {
                BeginMemoryRead(_state.HL, 3, value =>
                {
                    BeginInternal(1, () =>
                    {
                        var result = ApplyInc(value);
                        BeginMemoryWrite(_state.HL, result, 3, BeginOpCodeFetch);
                    });
                });
            }

            private void BeginDecIndirectHl()
            {
                BeginMemoryRead(_state.HL, 3, value =>
                {
                    BeginInternal(1, () =>
                    {
                        var result = ApplyDec(value);
                        BeginMemoryWrite(_state.HL, result, 3, BeginOpCodeFetch);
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
