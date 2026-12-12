using RetroEmu.Core.Z80;

namespace RetroEmu
{
    namespace Core.Tests
    {
        public class Z80Cpu_AluFlags_Tests
        {
            public static TheoryData<byte, byte, byte, byte, byte> AddRegFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0xff, 0x40 },
                    { 0x0e, 0x01, 0x0f, 0xff, 0x08 },
                    { 0x0f, 0x01, 0x10, 0xff, 0x10 },
                    { 0x50, 0xf0, 0x40, 0xff, 0x01 },
                    { 0x7e, 0x01, 0x7f, 0xff, 0x28 },
                    { 0x7f, 0x01, 0x80, 0xff, 0x94 },
                    { 0x80, 0x80, 0x00, 0xff, 0x45 },
                    { 0xff, 0x01, 0x00, 0xff, 0x51 },
                    { 0xff, 0x80, 0x7f, 0xff, 0x2d },
                    { 0xff, 0xff, 0xfe, 0xff, 0xb9 },
                };

            [Theory]
            [MemberData(nameof(AddRegFlagsCases))]
            public void AddReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0x80, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> AdcRegFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0x00, 0x40 },
                    { 0x00, 0x00, 0x01, 0xff, 0x00 },
                    { 0x0e, 0x01, 0x10, 0xff, 0x10 },
                    { 0x0f, 0x00, 0x0f, 0x00, 0x08 },
                    { 0x0f, 0x00, 0x10, 0xff, 0x10 },
                    { 0x7f, 0x00, 0x7f, 0x00, 0x28 },
                    { 0x7f, 0x00, 0x80, 0xff, 0x94 },
                    { 0x80, 0x7f, 0x00, 0xff, 0x51 },
                    { 0x80, 0x80, 0x00, 0x00, 0x45 },
                    { 0x80, 0x80, 0x01, 0xff, 0x05 },
                    { 0xff, 0x00, 0xff, 0x00, 0xa8 },
                    { 0xff, 0x00, 0x00, 0xff, 0x51 },
                    { 0xff, 0xff, 0xfe, 0x00, 0xb9 },
                    { 0xff, 0xff, 0xff, 0xff, 0xb9 },
                };

            [Theory]
            [MemberData(nameof(AdcRegFlagsCases))]
            public void AdcReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0x88, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> SubRegFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0xff, 0x42 },
                    { 0x00, 0x01, 0xff, 0x00, 0xbb },
                    { 0x01, 0x02, 0xff, 0x00, 0xbb },
                    { 0x10, 0x00, 0x10, 0xff, 0x02 },
                    { 0x10, 0x01, 0x0f, 0x00, 0x1a },
                    { 0x7f, 0xff, 0x80, 0x00, 0x87 },
                    { 0x80, 0x01, 0x7f, 0x00, 0x3e },
                    { 0x80, 0x80, 0x00, 0xff, 0x42 },
                    { 0x50, 0xf0, 0x60, 0xff, 0x23 },
                    { 0xff, 0xff, 0x00, 0x00, 0x42 },
                };

            [Theory]
            [MemberData(nameof(SubRegFlagsCases))]
            public void SubReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0x90, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> SbcRegFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0x00, 0x42 },
                    { 0x00, 0x00, 0xff, 0xff, 0xbb },
                    { 0x00, 0x7f, 0x80, 0xff, 0x93 },
                    { 0x00, 0x80, 0x7f, 0xff, 0x3b },
                    { 0x00, 0xff, 0x00, 0xff, 0x53 },
                    { 0x01, 0x00, 0x00, 0xff, 0x42 },
                    { 0x10, 0x00, 0x10, 0x00, 0x02 },
                    { 0x10, 0x00, 0x0f, 0xff, 0x1a },
                    { 0x80, 0x00, 0x80, 0x00, 0x82 },
                    { 0x80, 0x00, 0x7f, 0xff, 0x3e },
                    { 0x80, 0x7f, 0x00, 0xff, 0x56 },
                    { 0x7f, 0xfe, 0x80, 0xff, 0x87 },
                    { 0x7f, 0xff, 0x7f, 0xff, 0x3b },
                    { 0xff, 0xff, 0x00, 0x00, 0x42 },
                    { 0xff, 0xff, 0xff, 0xff, 0xbb },
                };

            [Theory]
            [MemberData(nameof(SbcRegFlagsCases))]
            public void SbcReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0x98, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> AndRegFlagsCases =>
                new()
                {
                    { 0xff, 0x00, 0x00, 0xff, 0x54 },
                    { 0xff, 0x03, 0x03, 0x00, 0x14 },
                    { 0xff, 0x07, 0x07, 0xff, 0x10 },
                    { 0xff, 0x80, 0x80, 0x00, 0x90 },
                    { 0xff, 0xa8, 0xa8, 0x00, 0xb8 },
                    { 0xff, 0xa9, 0xa9, 0xff, 0xbc },
                };

            [Theory]
            [MemberData(nameof(AndRegFlagsCases))]
            public void AndReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0xa0, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> OrRegFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0xff, 0x44 },
                    { 0x01, 0x02, 0x03, 0x00, 0x04 },
                    { 0x03, 0x04, 0x07, 0xff, 0x00 },
                    { 0x0f, 0x35, 0x3f, 0xff, 0x2c },
                    { 0x80, 0x00, 0x80, 0x00, 0x80 },
                    { 0x80, 0x28, 0xa8, 0xff, 0xa8 },
                };

            [Theory]
            [MemberData(nameof(OrRegFlagsCases))]
            public void OrReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0xb0, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> XorRegFlagsCases =>
                new()
                {
                    { 0xff, 0xff, 0x00, 0xff, 0x44 },
                    { 0x05, 0x06, 0x03, 0x00, 0x04 },
                    { 0x05, 0x02, 0x07, 0xff, 0x00 },
                    { 0x0f, 0x35, 0x3a, 0xff, 0x2c },
                    { 0x55, 0xfd, 0xa8, 0xff, 0xa8 },
                    { 0xff, 0x7f, 0x80, 0x00, 0x80 },
                };

            [Theory]
            [MemberData(nameof(XorRegFlagsCases))]
            public void XorReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0xa8, a, value, result, flags, expected);

            public static TheoryData<byte, byte, byte, byte, byte> CpRegFlagsCases =>
                new()
                {
                    { 0x00, 0x00, 0x00, 0xff, 0x42 },
                    { 0x00, 0x28, 0x00, 0x00, 0xbb },
                    { 0x00, 0x28, 0x00, 0xff, 0xbb },
                    { 0x28, 0x28, 0x28, 0xff, 0x6a },
                    { 0x28, 0x00, 0x28, 0xff, 0x02 },
                    { 0x10, 0x01, 0x10, 0x00, 0x12 },
                    { 0x7f, 0xff, 0x7f, 0x00, 0xaf },
                    { 0x80, 0x01, 0x80, 0x00, 0x16 },
                };

            [Theory]
            [MemberData(nameof(CpRegFlagsCases))]
            public void CpReg_SetsFlags(
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            ) => AluReg_SetsFlags(0xb8, a, value, result, flags, expected);

            private static void AluReg_SetsFlags(
                byte opCode,
                byte a,
                byte value,
                byte result,
                byte flags,
                byte expected
            )
            {
                var bus = new TestBus();
                bus.LoadAt(0x0000, opCode);

                var cpu = new Z80Cpu(bus, bus);
                cpu.State.B = value;
                cpu.State.A = a;
                cpu.State.F = flags;
                cpu.Reset();

                for (var i = 0; i < 4; i++)
                {
                    cpu.Tick();
                }

                Assert.Equal(result, cpu.State.A);
                Assert.Equal(expected, cpu.State.F);
            }
        }
    }
}
