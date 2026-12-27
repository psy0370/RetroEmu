namespace RetroEmu
{
    namespace Core.Z80
    {
        /// <summary>
        /// 割り込み応答モード
        /// </summary>
        public enum InterruptMode
        {
            /// <summary>モード0</summary>
            IM0,

            /// <summary>モード1</summary>
            IM1,

            /// <summary>モード2</summary>
            IM2,
        }

        /// <summary>
        /// マシンサイクル
        /// </summary>
        public enum MachineCycleKind
        {
            /// <summary>オペコードフェッチ</summary>
            OpCodeFetch,

            /// <summary>メモリリード</summary>
            MemoryRead,

            /// <summary>メモリライト</summary>
            MemoryWrite,

            /// <summary>I/Oリード</summary>
            IORead,

            /// <summary>I/Oライト</summary>
            IOWrite,

            /// <summary>割り込みアクノリッジ</summary>
            InterruptAcknowledge,

            /// <summary>内部処理</summary>
            Internal,
        }

        /// <summary>
        /// 8ビットレジスタ
        /// </summary>
        public enum Register8
        {
            B,
            C,
            D,
            E,
            H,
            L,
            A,
            IXH,
            IXL,
            IYH,
            IYL,
        }

        /// <summary>
        /// 16ビットレジスタ
        /// </summary>
        public enum Register16
        {
            BC,
            DE,
            HL,
            AF,
            SP,
            IX,
            IY,
        }

        public enum RegisterGroup
        {
            Default,
            Stack,
            IX,
            IY,
        }

        [Flags]
        public enum FRegisterFlags : byte
        {
            Carry = 0x01,
            Negative = 0x02,
            ParityOverflow = 0x04,
            X = 0x08,
            HalfCarry = 0x10,
            Y = 0x20,
            Zero = 0x40,
            Sign = 0x80,
        }

        public enum Condition : byte
        {
            NonZero = 0,
            Zero = 1,
            NoCarry = 2,
            Carry = 3,
            ParityOdd = 4,
            ParityEven = 5,
            SignPositive = 6,
            SignNegative = 7,
        }

        /// <summary>
        /// Z80の状態を保持するクラス
        /// </summary>
        public class Z80State
        {
            /// <summary>アキュムレータ・フラグレジスタ</summary>
            public ushort AF;

            /// <summary>汎用レジスタペア BC</summary>
            public ushort BC;

            /// <summary>汎用レジスタペア DE</summary>
            public ushort DE;

            /// <summary>汎用レジスタペア HL</summary>
            public ushort HL;

            /// <summary>裏アキュムレータ・裏フラグレジスタ</summary>
            public ushort AltAF;

            /// <summary>裏汎用レジスタぺア BC</summary>
            public ushort AltBC;

            /// <summary>裏汎用レジスタペア DE</summary>
            public ushort AltDE;

            /// <summary>裏汎用レジスタペア HL</summary>
            public ushort AltHL;

            /// <summary>インデックスレジスタ IX</summary>
            public ushort IX;

            /// <summary>インデックスレジスタ IY</summary>
            public ushort IY;

            /// <summary>スタックポインタ</summary>
            public ushort SP;

            /// <summary>プログラムカウンタ</summary>
            public ushort PC;

            /// <summary>割り込みベクタレジスタ</summary>
            public byte I;

            /// <summary>リフレッシュレジスタ</summary>
            public byte R;

            /// <summary>内部一時レジスタ WZ（MEMPTR）</summary>
            public ushort WZ;

            /// <summary>内部レジスタ Q</summary>
            public byte Q;

            /// <summary>マスク可能割り込み（INT）の有効状態</summary>
            public bool IFF1;

            /// <summary>IFF1の退避用フラグ</summary>
            public bool IFF2;

            /// <summary>割り込み応答モード</summary>
            public InterruptMode IM;

            /// <summary>HALT命令による停止状態</summary>
            public bool Halted;

            /// <summary>Fレジスタ更新フラグ</summary>
            public bool FlagsWritten;

            /// <summary>直前の命令が LD A, I または LD A, R</summary>
            public bool PrevInstructionLdAIR;

            /// <summary>直前の命令が EI</summary>
            public bool PrevInstructionEi;

            /// <summary>マシンサイクル</summary>
            public MachineCycleKind MachineCycle;

            /// <summary>必要Tステート数</summary>
            public int RequiredTStates;

            /// <summary>経過Tステート数</summary>
            public int ElapsedTStates;

            /// <summary>残りTステート数</summary>
            public int RemainingTStates => Math.Max(0, RequiredTStates - ElapsedTStates);

            /// <summary>アキュムレータ A</summary>
            public byte A
            {
                get => GetHigh(AF);
                set => AF = SetHigh(AF, value);
            }

            /// <summary>フラグレジスタ F</summary>
            public byte F
            {
                get
                {
                    return GetLow(AF);
                }
                set
                {
                    AF = SetLow(AF, value);
                    FlagsWritten = true;
                }
            }

            /// <summary>汎用レジスタ B</summary>
            public byte B
            {
                get => GetHigh(BC);
                set => BC = SetHigh(BC, value);
            }

            /// <summary>汎用レジスタ C</summary>
            public byte C
            {
                get => GetLow(BC);
                set => BC = SetLow(BC, value);
            }

            /// <summary>汎用レジスタ D</summary>
            public byte D
            {
                get => GetHigh(DE);
                set => DE = SetHigh(DE, value);
            }

            /// <summary>汎用レジスタ E</summary>
            public byte E
            {
                get => GetLow(DE);
                set => DE = SetLow(DE, value);
            }

            /// <summary>汎用レジスタ H</summary>
            public byte H
            {
                get => GetHigh(HL);
                set => HL = SetHigh(HL, value);
            }

            /// <summary>汎用レジスタ L</summary>
            public byte L
            {
                get => GetLow(HL);
                set => HL = SetLow(HL, value);
            }

            /// <summary>インデックスレジスタ IX 上位8ビット</summary>
            public byte IXH
            {
                get => GetHigh(IX);
                set => IX = SetHigh(IX, value);
            }

            /// <summary>インデックスレジスタ IX 下位8ビット</summary>
            public byte IXL
            {
                get => GetLow(IX);
                set => IX = SetLow(IX, value);
            }

            /// <summary>インデックスレジスタ IY 上位8ビット</summary>
            public byte IYH
            {
                get => GetHigh(IY);
                set => IY = SetHigh(IY, value);
            }

            /// <summary>インデックスレジスタ IY 下位8ビット</summary>
            public byte IYL
            {
                get => GetLow(IY);
                set => IY = SetLow(IY, value);
            }

            /// <summary>スタックポインタ 上位8ビット</summary>
            public byte SPH
            {
                get => GetHigh(SP);
                set => SP = SetHigh(SP, value);
            }

            /// <summary>スタックポインタ 下位8ビット</summary>
            public byte SPL
            {
                get => GetLow(SP);
                set => SP = SetLow(SP, value);
            }

            /// <summary>プログラムカウンタ 上位8ビット</summary>
            public byte PCH
            {
                get => GetHigh(PC);
                set => PC = SetHigh(PC, value);
            }

            /// <summary>プログラムカウンタ 下位8ビット</summary>
            public byte PCL
            {
                get => GetLow(PC);
                set => PC = SetLow(PC, value);
            }

            /// <summary>内部一時レジスタ WZ（MEMPTR） 上位8ビット</summary>
            public byte W
            {
                get => GetHigh(WZ);
                set => WZ = SetHigh(WZ, value);
            }

            /// <summary>内部一時レジスタ WZ（MEMPTR） 下位8ビット</summary>
            public byte Z
            {
                get => GetLow(WZ);
                set => WZ = SetLow(WZ, value);
            }

            private static byte GetHigh(ushort register) => (byte)(register >> 8);

            private static byte GetLow(ushort register) => (byte)register;

            private static ushort SetHigh(ushort register, byte value) => (ushort)((register & 0x00FF) | (value << 8));

            private static ushort SetLow(ushort register, byte value) => (ushort)((register & 0xFF00) | value);

            public byte GetRegister(Register8 register) =>
                register switch
                {
                    Register8.B => B,
                    Register8.C => C,
                    Register8.D => D,
                    Register8.E => E,
                    Register8.H => H,
                    Register8.L => L,
                    Register8.A => A,
                    Register8.IXH => IXH,
                    Register8.IXL => IXL,
                    Register8.IYH => IYH,
                    Register8.IYL => IYL,
                    _ => throw new ArgumentException($"未定義のレジスタ: {register}"),
                };

            public void SetRegister(Register8 register, byte value)
            {
                switch (register)
                {
                    case Register8.B:
                        B = value;
                        break;

                    case Register8.C:
                        C = value;
                        break;

                    case Register8.D:
                        D = value;
                        break;

                    case Register8.E:
                        E = value;
                        break;

                    case Register8.H:
                        H = value;
                        break;

                    case Register8.L:
                        L = value;
                        break;

                    case Register8.A:
                        A = value;
                        break;

                    case Register8.IXH:
                        IXH = value;
                        break;

                    case Register8.IXL:
                        IXL = value;
                        break;

                    case Register8.IYH:
                        IYH = value;
                        break;

                    case Register8.IYL:
                        IYL = value;
                        break;

                    default:
                        throw new ArgumentException($"未定義のレジスタ: {register}");
                }
            }

            public static (byte Code, Register8 Register)[] GetRegister8List(Register16 register) => register switch
            {
                Register16.IX => GetRegister8List(RegisterGroup.IX),
                Register16.IY => GetRegister8List(RegisterGroup.IY),
                _ => throw new ArgumentException($"未定義のレジスタ: {register}"),
            };

            public static (byte Code, Register8 Register)[] GetRegister8List(RegisterGroup group) => group switch
            {
                RegisterGroup.Default => [
                    (0, Register8.B),
                    (1, Register8.C),
                    (2, Register8.D),
                    (3, Register8.E),
                    (4, Register8.H),
                    (5, Register8.L),
                    (7, Register8.A),
                ],
                RegisterGroup.IX => [
                    (0, Register8.B),
                    (1, Register8.C),
                    (2, Register8.D),
                    (3, Register8.E),
                    (4, Register8.IXH),
                    (5, Register8.IXL),
                    (7, Register8.A),
                ],
                RegisterGroup.IY => [
                    (0, Register8.B),
                    (1, Register8.C),
                    (2, Register8.D),
                    (3, Register8.E),
                    (4, Register8.IYH),
                    (5, Register8.IYL),
                    (7, Register8.A),
                ],
                _ => throw new ArgumentOutOfRangeException(nameof(group)),
            };

            public static (byte Code, Register16 Register)[] GetRegister16List(Register16 register) => register switch
            {
                Register16.IX => GetRegister16List(RegisterGroup.IX),
                Register16.IY => GetRegister16List(RegisterGroup.IY),
                _ => throw new ArgumentException($"未定義のレジスタ: {register}"),
            };

            public static (byte Code, Register16 Register)[] GetRegister16List(RegisterGroup group) => group switch
            {
                RegisterGroup.Default => [
                    (0, Register16.BC),
                    (1, Register16.DE),
                    (2, Register16.HL),
                    (3, Register16.SP),
                ],
                RegisterGroup.Stack => [
                    (0, Register16.BC),
                    (1, Register16.DE),
                    (2, Register16.HL),
                    (3, Register16.AF),
                ],
                RegisterGroup.IX => [
                    (0, Register16.BC),
                    (1, Register16.DE),
                    (2, Register16.IX),
                    (3, Register16.SP),
                ],
                RegisterGroup.IY => [
                    (0, Register16.BC),
                    (1, Register16.DE),
                    (2, Register16.IY),
                    (3, Register16.SP),
                ],
                _ => throw new ArgumentOutOfRangeException(nameof(group)),
            };

            public ushort GetRegister(Register16 register) =>
                register switch
                {
                    Register16.BC => BC,
                    Register16.DE => DE,
                    Register16.HL => HL,
                    Register16.AF => AF,
                    Register16.SP => SP,
                    Register16.IX => IX,
                    Register16.IY => IY,
                    _ => throw new ArgumentException($"未定義のレジスタ: {register}"),
                };

            public void SetRegister(Register16 register, ushort value)
            {
                switch (register)
                {
                    case Register16.BC:
                        BC = value;
                        break;

                    case Register16.DE:
                        DE = value;
                        break;

                    case Register16.HL:
                        HL = value;
                        break;

                    case Register16.AF:
                        AF = value;
                        break;

                    case Register16.SP:
                        SP = value;
                        break;

                    case Register16.IX:
                        IX = value;
                        break;

                    case Register16.IY:
                        IY = value;
                        break;

                    default:
                        throw new ArgumentException($"未定義のレジスタ: {register}");
                }
            }

            public byte GetRegisterHigh(Register16 register) => GetHigh(GetRegister(register));

            public byte GetRegisterLow(Register16 register) => GetLow(GetRegister(register));

            public void SetRegisterHigh(Register16 register, byte value) =>
                SetRegister(register, SetHigh(GetRegister(register), value));

            public void SetRegisterLow(Register16 register, byte value) =>
                SetRegister(register, SetLow(GetRegister(register), value));

            /// <summary>キャリーフラグ</summary>
            public bool Carry
            {
                get => GetFlag(FRegisterFlags.Carry);
                set => SetFlag(FRegisterFlags.Carry, value);
            }

            /// <summary>ネガティブフラグ</summary>
            public bool Negative
            {
                get => GetFlag(FRegisterFlags.Negative);
                set => SetFlag(FRegisterFlags.Negative, value);
            }

            /// <summary>パリティ/オーバーフローフラグ</summary>
            public bool ParityOverflow
            {
                get => GetFlag(FRegisterFlags.ParityOverflow);
                set => SetFlag(FRegisterFlags.ParityOverflow, value);
            }

            /// <summary>未定義フラグ（3ビット目）</summary>
            public bool X
            {
                get => GetFlag(FRegisterFlags.X);
                set => SetFlag(FRegisterFlags.X, value);
            }

            /// <summary>ハーフキャリーフラグ</summary>
            public bool HalfCarry
            {
                get => GetFlag(FRegisterFlags.HalfCarry);
                set => SetFlag(FRegisterFlags.HalfCarry, value);
            }

            /// <summary>未定義フラグ（5ビット）</summary>
            public bool Y
            {
                get => GetFlag(FRegisterFlags.Y);
                set => SetFlag(FRegisterFlags.Y, value);
            }

            /// <summary>ゼロフラグ</summary>
            public bool Zero
            {
                get => GetFlag(FRegisterFlags.Zero);
                set => SetFlag(FRegisterFlags.Zero, value);
            }

            /// <summary>サインフラグ</summary>
            public bool Sign
            {
                get => GetFlag(FRegisterFlags.Sign);
                set => SetFlag(FRegisterFlags.Sign, value);
            }

            private bool GetFlag(FRegisterFlags flag) => (F & (byte)flag) == (byte)flag;

            private void SetFlag(FRegisterFlags flag, bool value) =>
                F = value ? (byte)(F | (byte)flag) : (byte)(F & (byte)~flag);

            public static bool IsPartIndexRegister(Register8 register) =>
                register is Register8.IXH or Register8.IXL or Register8.IYH or Register8.IYL;
        }
    }
}
