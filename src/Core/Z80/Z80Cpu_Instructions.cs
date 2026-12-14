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

            private void ExecuteAccumulatorOp(Action operation)
            {
                operation();
                BeginOpCodeFetch();
            }

            private void ExecuteWithRegister8(Register8 srcReg, Action<byte> operation)
            {
                operation(_state.GetRegister(srcReg));
                BeginOpCodeFetch();
            }

            private void BeginWithImmediate8(Action<byte> operation)
            {
                BeginMemoryRead(_state.PC, 3, value =>
                {
                    _state.PC++;
                    operation(value);
                    BeginOpCodeFetch();
                });
            }

            private void BeginWithIndirectHl(Action<byte> operation)
            {
                BeginMemoryRead(_state.HL, 3, value =>
                {
                    operation(value);
                    BeginOpCodeFetch();
                });
            }

            private void ExecuteWithRegister16(Register16 srcReg, Action<ushort> operation)
            {
                operation(_state.GetRegister(srcReg));
                BeginOpCodeFetch();
            }

            private void BeginWithImmediate16(Action<byte> onLow, Action<byte> onHigh)
            {
                BeginMemoryRead(_state.PC, 3, lowValue =>
                {
                    _state.PC++;
                    onLow(lowValue);
                    BeginMemoryRead(_state.PC, 3, highValue =>
                    {
                        _state.PC++;
                        onHigh(highValue);
                        BeginOpCodeFetch();
                    });
                });
            }

            private void ExecuteModifyRegister8(Register8 dstReg, Func<byte, byte> operation)
            {
                _state.SetRegister(dstReg, operation(_state.GetRegister(dstReg)));
                BeginOpCodeFetch();
            }

            private void BeginModifyIndirectHl(Func<byte, byte> operation)
            {
                BeginMemoryRead(_state.HL, 3, value =>
                {
                    BeginInternal(1, () =>
                    {
                        var result = operation(value);
                        BeginMemoryWrite(_state.HL, result, 3, BeginOpCodeFetch);
                    });
                });
            }

            private void ExecuteModifyRegister16(Register16 dstReg, Func<ushort, ushort> operation)
            {
                _state.SetRegister(dstReg, operation(_state.GetRegister(dstReg)));
                BeginOpCodeFetch();
            }

            private void BeginLdIndirectHlRegister(Register8 srcReg)
            {
                BeginMemoryWrite(_state.HL, _state.GetRegister(srcReg), 3, BeginOpCodeFetch);
            }

            private void BeginLdIndirectHlImmediate8()
            {
                BeginMemoryRead(_state.PC, 3, value =>
                {
                    _state.PC++;
                    BeginMemoryWrite(_state.HL, value, 3, BeginOpCodeFetch);
                });
            }

            private void ExecuteExDeHl()
            {
                (_state.DE, _state.HL) = (_state.HL, _state.DE);
                BeginOpCodeFetch();
            }

            private void ExecuteExAfAltAf()
            {
                (_state.AF, _state.AltAF) = (_state.AltAF, _state.AF);
                BeginOpCodeFetch();
            }

            private void ExecuteExx()
            {
                (_state.BC, _state.AltBC) = (_state.AltBC, _state.BC);
                (_state.DE, _state.AltDE) = (_state.AltDE, _state.DE);
                (_state.HL, _state.AltHL) = (_state.AltHL, _state.HL);
                BeginOpCodeFetch();
            }

            private void BeginAddHl(Register16 srcReg)
            {
                BeginInternal(4, () =>
                {
                    _state.L = ApplyAddLow(_state.L, _state.GetRegisterLow(srcReg), out var carry);
                    BeginInternal(3, () =>
                    {
                        _state.H = ApplyAddHigh(_state.H, _state.GetRegisterHigh(srcReg), carry);
                        BeginOpCodeFetch();
                    });
                });
            }

            private void BeginPushStack(StackRegister16 register)
            {
                BeginMemoryWrite(--_state.SP, _state.GetRegisterHigh(register), 3, () =>
                {
                    BeginMemoryWrite(
                        --_state.SP,
                        _state.GetRegisterLow(register),
                        3,
                        BeginOpCodeFetch
                    );
                });
            }

            private void BeginPopStack(StackRegister16 register)
            {
                BeginMemoryRead(_state.SP, 3, lowValue =>
                {
                    _state.SP++;
                    _state.SetRegisterLow(register, lowValue);
                    BeginMemoryRead(_state.SP, 3, highValue =>
                    {
                        _state.SP++;
                        _state.SetRegisterHigh(register, highValue);
                        BeginOpCodeFetch();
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
