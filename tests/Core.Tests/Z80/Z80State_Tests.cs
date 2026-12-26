using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80State_Tests
        {
            [Fact]
            public void Register8List_MatchesOpcodeEncoding()
            {
                Assert.Equal(
                    [
                        (0, Register8.B),
                        (1, Register8.C),
                        (2, Register8.D),
                        (3, Register8.E),
                        (4, Register8.H),
                        (5, Register8.L),
                        (7, Register8.A),
                    ], Z80State.GetRegister8List(RegisterGroup.Default)
                );
                Assert.Equal(
                    [
                        (0, Register8.B),
                        (1, Register8.C),
                        (2, Register8.D),
                        (3, Register8.E),
                        (4, Register8.IXH),
                        (5, Register8.IXL),
                        (7, Register8.A),
                    ], Z80State.GetRegister8List(RegisterGroup.IX)
                );
                Assert.Equal(
                    [
                        (0, Register8.B),
                        (1, Register8.C),
                        (2, Register8.D),
                        (3, Register8.E),
                        (4, Register8.IYH),
                        (5, Register8.IYL),
                        (7, Register8.A),
                    ], Z80State.GetRegister8List(RegisterGroup.IY)
                );
                Assert.Equal(
                    [
                        (0, Register8.B),
                        (1, Register8.C),
                        (2, Register8.D),
                        (3, Register8.E),
                        (4, Register8.IXH),
                        (5, Register8.IXL),
                        (7, Register8.A),
                    ], Z80State.GetRegister8List(Register16.IX)
                );
                Assert.Equal(
                    [
                        (0, Register8.B),
                        (1, Register8.C),
                        (2, Register8.D),
                        (3, Register8.E),
                        (4, Register8.IYH),
                        (5, Register8.IYL),
                        (7, Register8.A),
                    ], Z80State.GetRegister8List(Register16.IY)
                );
            }

            [Fact]
            public void Register16List_MatchesOpcodeEncoding()
            {
                Assert.Equal(
                    [
                        (0, Register16.BC),
                        (1, Register16.DE),
                        (2, Register16.HL),
                        (3, Register16.SP),
                    ], Z80State.GetRegister16List(RegisterGroup.Default)
                );
                Assert.Equal(
                    [
                        (0, Register16.BC),
                        (1, Register16.DE),
                        (2, Register16.HL),
                        (3, Register16.AF),
                    ], Z80State.GetRegister16List(RegisterGroup.Stack)
                );
                Assert.Equal(
                    [
                        (0, Register16.BC),
                        (1, Register16.DE),
                        (2, Register16.IX),
                        (3, Register16.SP),
                    ], Z80State.GetRegister16List(RegisterGroup.IX)
                );
                Assert.Equal(
                    [
                        (0, Register16.BC),
                        (1, Register16.DE),
                        (2, Register16.IY),
                        (3, Register16.SP),
                    ], Z80State.GetRegister16List(RegisterGroup.IY)
                );
                Assert.Equal(
                    [
                        (0, Register16.BC),
                        (1, Register16.DE),
                        (2, Register16.IX),
                        (3, Register16.SP),
                    ], Z80State.GetRegister16List(Register16.IX)
                );
                Assert.Equal(
                    [
                        (0, Register16.BC),
                        (1, Register16.DE),
                        (2, Register16.IY),
                        (3, Register16.SP),
                    ], Z80State.GetRegister16List(Register16.IY)
                );
            }

            [Fact]
            public void SetRegister_WritesCorrespondingProperty()
            {
                var state = new Z80State();
                state.SetRegister(Register8.B, 0x11);
                state.SetRegister(Register8.C, 0x22);
                state.SetRegister(Register8.D, 0x33);
                state.SetRegister(Register8.E, 0x44);
                state.SetRegister(Register8.H, 0x55);
                state.SetRegister(Register8.L, 0x66);
                state.SetRegister(Register8.A, 0x77);

                Assert.Equal(0x11, state.B);
                Assert.Equal(0x22, state.C);
                Assert.Equal(0x33, state.D);
                Assert.Equal(0x44, state.E);
                Assert.Equal(0x55, state.H);
                Assert.Equal(0x66, state.L);
                Assert.Equal(0x77, state.A);
            }

            [Fact]
            public void GetRegister_ReadsCorrespondingProperty()
            {
                var state = new Z80State
                {
                    B = 0x11,
                    C = 0x22,
                    D = 0x33,
                    E = 0x44,
                    H = 0x55,
                    L = 0x66,
                    A = 0x77,
                };

                Assert.Equal(0x11, state.GetRegister(Register8.B));
                Assert.Equal(0x22, state.GetRegister(Register8.C));
                Assert.Equal(0x33, state.GetRegister(Register8.D));
                Assert.Equal(0x44, state.GetRegister(Register8.E));
                Assert.Equal(0x55, state.GetRegister(Register8.H));
                Assert.Equal(0x66, state.GetRegister(Register8.L));
                Assert.Equal(0x77, state.GetRegister(Register8.A));
            }

            public static TheoryData<string> HighAndLowRegCases =>
                new()
                {
                    { nameof(Z80State.B) },
                    { nameof(Z80State.C) },
                    { nameof(Z80State.D) },
                    { nameof(Z80State.E) },
                    { nameof(Z80State.H) },
                    { nameof(Z80State.L) },
                    { nameof(Z80State.A) },
                    { nameof(Z80State.F) },
                    { nameof(Z80State.IXH) },
                    { nameof(Z80State.IXL) },
                    { nameof(Z80State.IYH) },
                    { nameof(Z80State.IYL) },
                };

            [Theory]
            [MemberData(nameof(HighAndLowRegCases))]
            public void Register16_SetHighAndLowBytes_UpdatesIndependently(string register)
            {
                var state = new Z80State
                {
                    BC = 0x1122,
                    DE = 0x3344,
                    HL = 0x5566,
                    AF = 0x7788,
                    IX = 0x99aa,
                    IY = 0xbbcc,
                };
                var propInfo = typeof(Z80State).GetProperty(register);
                Assert.NotNull(propInfo);
                propInfo.SetValue(state, (byte)0xff);
                Assert.Equal((byte)0xff, propInfo.GetValue(state));

                Assert.Equal(
                    register == nameof(Z80State.B)
                        ? 0xff22
                        : register == nameof(Z80State.C)
                            ? 0x11ff
                            : 0x1122,
                    state.BC
                );
                Assert.Equal(
                    register == nameof(Z80State.D)
                        ? 0xff44
                        : register == nameof(Z80State.E)
                            ? 0x33ff
                            : 0x3344,
                    state.DE
                );
                Assert.Equal(
                    register == nameof(Z80State.H)
                        ? 0xff66
                        : register == nameof(Z80State.L)
                            ? 0x55ff
                            : 0x5566,
                    state.HL
                );
                Assert.Equal(
                    register == nameof(Z80State.A)
                        ? 0xff88
                        : register == nameof(Z80State.F)
                            ? 0x77ff
                            : 0x7788,
                    state.AF
                );
                Assert.Equal(
                    register == nameof(Z80State.IXH)
                        ? 0xffaa
                        : register == nameof(Z80State.IXL)
                            ? 0x99ff
                            : 0x99aa,
                    state.IX
                );
                Assert.Equal(
                    register == nameof(Z80State.IYH)
                        ? 0xffcc
                        : register == nameof(Z80State.IYL)
                            ? 0xbbff
                            : 0xbbcc,
                    state.IY
                );
            }

            [Fact]
            public void FRegisterFlag_MatchesPosition()
            {
                Assert.Equal(0x01, (byte)FRegisterFlags.Carry);
                Assert.Equal(0x02, (byte)FRegisterFlags.Negative);
                Assert.Equal(0x04, (byte)FRegisterFlags.ParityOverflow);
                Assert.Equal(0x08, (byte)FRegisterFlags.X);
                Assert.Equal(0x10, (byte)FRegisterFlags.HalfCarry);
                Assert.Equal(0x20, (byte)FRegisterFlags.Y);
                Assert.Equal(0x40, (byte)FRegisterFlags.Zero);
                Assert.Equal(0x80, (byte)FRegisterFlags.Sign);
            }

            public static TheoryData<string, int> FRegisterFlagsCases =>
                new()
                {
                    { nameof(FRegisterFlags.Carry), 0 },
                    { nameof(FRegisterFlags.Negative), 1 },
                    { nameof(FRegisterFlags.ParityOverflow), 2 },
                    { nameof(FRegisterFlags.X), 3 },
                    { nameof(FRegisterFlags.HalfCarry), 4 },
                    { nameof(FRegisterFlags.Y), 5 },
                    { nameof(FRegisterFlags.Zero), 6 },
                    { nameof(FRegisterFlags.Sign), 7 },
                };

            [Theory]
            [MemberData(nameof(FRegisterFlagsCases))]
            public void FRegisterFlag_UpdateCorrespondingBit(string flag, int bit)
            {
                var state = new Z80State { F = 0xff };
                var propInfo = typeof(Z80State).GetProperty(flag);
                Assert.NotNull(propInfo);
                propInfo.SetValue(state, false);
                Assert.Equal((byte)(0xff & ~(1 << bit)), state.F);

                state.F = 0x00;
                propInfo.SetValue(state, true);
                Assert.Equal((byte)(1 << bit), state.F);

                state.F = (byte)(1 << bit);
                Assert.True((bool)propInfo.GetValue(state)!);

                state.F = (byte)(0xff & ~(1 << bit));
                Assert.False((bool)propInfo.GetValue(state)!);
            }
        }
    }
}
