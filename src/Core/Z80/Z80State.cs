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

        public enum IndexRegister
        {
            IX,
            IY,
        }

        /// <summary>
        /// 8ビットレジスタ
        /// </summary>
        public enum Register8 : byte
        {
            B = 0,
            C = 1,
            D = 2,
            E = 3,
            H = 4,
            L = 5,
            A = 7,
        }

        /// <summary>
        /// 16ビットレジスタ
        /// </summary>
        public enum Register16 : byte
        {
            BC = 0,
            DE = 1,
            HL = 2,
            SP = 3,
        }

        public enum StackRegister16 : byte
        {
            BC = 0,
            DE = 1,
            HL = 2,
            AF = 3,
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

            /// <summary>マスク可能割り込み（INT）の有効状態</summary>
            public bool IFF1;

            /// <summary>IFF1の退避用フラグ</summary>
            public bool IFF2;

            /// <summary>割り込み応答モード</summary>
            public InterruptMode IM;

            /// <summary>HALT命令による停止状態</summary>
            public bool Halted;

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
                get => GetLow(AF);
                set => AF = SetLow(AF, value);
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

                    default:
                        throw new ArgumentException($"未定義のレジスタ: {register}");
                }
            }

            public ushort GetRegister(Register16 register) =>
                register switch
                {
                    Register16.BC => BC,
                    Register16.DE => DE,
                    Register16.HL => HL,
                    Register16.SP => SP,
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

                    case Register16.SP:
                        SP = value;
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

            public ushort GetRegister(StackRegister16 register) =>
                register switch
                {
                    StackRegister16.BC => BC,
                    StackRegister16.DE => DE,
                    StackRegister16.HL => HL,
                    StackRegister16.AF => AF,
                    _ => throw new ArgumentException($"未定義のレジスタ: {register}"),
                };

            public void SetRegister(StackRegister16 register, ushort value)
            {
                switch (register)
                {
                    case StackRegister16.BC:
                        BC = value;
                        break;

                    case StackRegister16.DE:
                        DE = value;
                        break;

                    case StackRegister16.HL:
                        HL = value;
                        break;

                    case StackRegister16.AF:
                        AF = value;
                        break;

                    default:
                        throw new ArgumentException($"未定義のレジスタ: {register}");
                }
            }

            public byte GetRegisterHigh(StackRegister16 register) => GetHigh(GetRegister(register));

            public byte GetRegisterLow(StackRegister16 register) => GetLow(GetRegister(register));

            public void SetRegisterHigh(StackRegister16 register, byte value) =>
                SetRegister(register, SetHigh(GetRegister(register), value));

            public void SetRegisterLow(StackRegister16 register, byte value) =>
                SetRegister(register, SetLow(GetRegister(register), value));

            public ushort GetIndex(IndexRegister register) =>
                register switch
                {
                    IndexRegister.IX => IX,
                    IndexRegister.IY => IY,
                    _ => throw new ArgumentException($"未定義のレジスタ: {register}"),
                };

            public void SetIndex(IndexRegister register, ushort value)
            {
                switch (register)
                {
                    case IndexRegister.IX:
                        IX = value;
                        break;

                    case IndexRegister.IY:
                        IY = value;
                        break;

                    default:
                        throw new ArgumentException($"未定義のレジスタ: {register}");
                }
            }

            public byte GetIndexHigh(IndexRegister register) => GetHigh(GetIndex(register));

            public byte GetIndexLow(IndexRegister register) => GetLow(GetIndex(register));

            public void SetIndexHigh(IndexRegister register, byte value) =>
                SetIndex(register, SetHigh(GetIndex(register), value));

            public void SetIndexLow(IndexRegister register, byte value) =>
                SetIndex(register, SetLow(GetIndex(register), value));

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
        }
    }
}
