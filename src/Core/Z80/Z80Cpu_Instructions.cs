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

            private void ExecuteWithReg(Register8 srcReg, Action<byte> operation)
            {
                operation(_state.GetRegister(srcReg));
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
