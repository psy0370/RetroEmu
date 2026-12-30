using System.Runtime.InteropServices;
using RetroEmu.Machine.X1.Hardware;

namespace X1Console
{
    public static class Input
    {
        public enum VirtualKeys : int
        {
            LButton = 0x01,
            RButton = 0x02,
            Cancel = 0x03,
            MButton = 0x04,
            XButton1 = 0x05,
            XButton2 = 0x06,
            Back = 0x08,
            Tab = 0x09,
            Clear = 0x0c,
            Return = 0x0d,
            Shift = 0x10,
            Control = 0x11,
            Menu = 0x12,
            Pause = 0x13,
            Capital = 0x14,
            Kana = 0x15,
            ImeOn = 0x16,
            Kanji = 0x19,
            ImeOff = 0x1a,
            Escape = 0x1b,
            Convert = 0x1c,
            NonConvert = 0x1d,
            Accept = 0x1e,
            ModeChange = 0x1f,
            Space = 0x20,
            Prior = 0x21,
            Next = 0x22,
            End = 0x23,
            Home = 0x24,
            Left = 0x25,
            Up = 0x26,
            Right = 0x27,
            Down = 0x28,
            Select = 0x29,
            Print = 0x2a,
            Execute = 0x2b,
            Snapshot = 0x2c,
            Insert = 0x2d,
            Delete = 0x2e,
            Help = 0x2f,
            D0 = 0x30,
            D1 = 0x31,
            D2 = 0x32,
            D3 = 0x33,
            D4 = 0x34,
            D5 = 0x35,
            D6 = 0x36,
            D7 = 0x37,
            D8 = 0x38,
            D9 = 0x39,
            A = 0x41,
            B = 0x42,
            C = 0x43,
            D = 0x44,
            E = 0x45,
            F = 0x46,
            G = 0x47,
            H = 0x48,
            I = 0x49,
            J = 0x4a,
            K = 0x4b,
            L = 0x4c,
            M = 0x4d,
            N = 0x4e,
            O = 0x4f,
            P = 0x50,
            Q = 0x51,
            R = 0x52,
            S = 0x53,
            T = 0x54,
            U = 0x55,
            V = 0x56,
            W = 0x57,
            X = 0x58,
            Y = 0x59,
            Z = 0x5a,
            LWin = 0x5b,
            RWin = 0x5c,
            Apps = 0x5d,
            Sleep = 0x5f,
            NumPad0 = 0x60,
            NumPad1 = 0x61,
            NumPad2 = 0x62,
            NumPad3 = 0x63,
            NumPad4 = 0x64,
            NumPad5 = 0x65,
            NumPad6 = 0x66,
            NumPad7 = 0x67,
            NumPad8 = 0x68,
            NumPad9 = 0x69,
            Multiply = 0x6a,
            Add = 0x6b,
            Separator = 0x6c,
            Subtract = 0x6d,
            Decimal = 0x6e,
            Divide = 0x6f,
            F1 = 0x70,
            F2 = 0x71,
            F3 = 0x72,
            F4 = 0x73,
            F5 = 0x74,
            F6 = 0x75,
            F7 = 0x76,
            F8 = 0x77,
            F9 = 0x78,
            F10 = 0x79,
            F11 = 0x7a,
            F12 = 0x7b,
            F13 = 0x7c,
            F14 = 0x7d,
            F15 = 0x7e,
            F16 = 0x7f,
            F17 = 0x80,
            F18 = 0x81,
            F19 = 0x82,
            F20 = 0x83,
            F21 = 0x84,
            F22 = 0x85,
            F23 = 0x86,
            F24 = 0x87,
            NumLock = 0x90,
            Scroll = 0x91,
            LShift = 0xa0,
            RShift = 0xa1,
            LControl = 0xa2,
            RControl = 0xa3,
            LMenu = 0xa4,
            RMenu = 0xa5,
            BrowserBack = 0xa6,
            BrowserForward = 0xa7,
            BrowserRefresh = 0xa8,
            BrowserStop = 0xa9,
            BrowserSearch = 0xaa,
            BrowserFavorites = 0xab,
            BrowserHome = 0xac,
            VolumeMute = 0xad,
            VolumeDown = 0xae,
            VolumeUp = 0xaf,
            MediaNextTrack = 0xb0,
            MediaPrevTrack = 0xb1,
            MediaStop = 0xb2,
            MediaPlayPause = 0xb3,
            LaunchMail = 0xb4,
            LaunchMediaSelect = 0xb5,
            LaunchApp1 = 0xb6,
            LaunchApp2 = 0xb7,
            Oem1 = 0xba,
            OemPlus = 0xbb,
            OemComma = 0xbc,
            OemMinus = 0xbd,
            OemPeriod = 0xbe,
            Oem2 = 0xbf,
            Oem3 = 0xc0,
            Oem4 = 0xdb,
            Oem5 = 0xdc,
            Oem6 = 0xdd,
            Oem7 = 0xde,
            Oem8 = 0xdf,
            Oem102 = 0xe2,
            ProcessKey = 0xe5,
            Packet = 0xe7,
            OemAttn = 0xf0,
            OemFinish = 0xf1,
            OemCopy = 0xf2,
            OemAuto = 0xf3,
            OemEnlw = 0xf4,
            OemBacktab = 0xf5,
        }

        private record struct KeyMapEntry(X1Key X1Key, VirtualKeys? VKey);

        private static readonly KeyMapEntry[] KeyTable =
        {
            // ファンクション
            new(X1Key.F1, VirtualKeys.F1),
            new(X1Key.F2, VirtualKeys.F2),
            new(X1Key.F3, VirtualKeys.F3),
            new(X1Key.F4, VirtualKeys.F4),
            new(X1Key.F5, VirtualKeys.F5),
            new(X1Key.RollUp, VirtualKeys.Prior),
            new(X1Key.RollDown, VirtualKeys.Next),
            new(X1Key.Help, VirtualKeys.F7),
            new(X1Key.Copy, VirtualKeys.F8),
            new(X1Key.Rew, VirtualKeys.F10),
            new(X1Key.Stop, VirtualKeys.F11),
            new(X1Key.Fast, VirtualKeys.F12),

            // 特殊・修飾
            new(X1Key.Escape, VirtualKeys.Escape),
            new(X1Key.Tab, VirtualKeys.Tab),
            new(X1Key.Control, VirtualKeys.Control),
            new(X1Key.Shift, VirtualKeys.LShift),
            new(X1Key.Break, VirtualKeys.Back),
            new(X1Key.DelIns, VirtualKeys.Delete),
            new(X1Key.Return, VirtualKeys.Return),
            new(X1Key.Graph, VirtualKeys.LMenu),
            new(X1Key.CapsLock, VirtualKeys.Capital),
            new(X1Key.Space, VirtualKeys.Space),
            new(X1Key.Kana, VirtualKeys.RMenu),
            new(X1Key.Xfer, null),

            // フルキー部
            new(X1Key.D0, VirtualKeys.D0),              // 0
            new(X1Key.D1, VirtualKeys.D1),              // 1 / !
            new(X1Key.D2, VirtualKeys.D2),              // 2 / "
            new(X1Key.D3, VirtualKeys.D3),              // 3 / #
            new(X1Key.D4, VirtualKeys.D4),              // 4 / $
            new(X1Key.D5, VirtualKeys.D5),              // 5 / %
            new(X1Key.D6, VirtualKeys.D6),              // 6 / &
            new(X1Key.D7, VirtualKeys.D7),              // 7 / '
            new(X1Key.D8, VirtualKeys.D8),              // 8 / (
            new(X1Key.D9, VirtualKeys.D9),              // 9 / )
            new(X1Key.A, VirtualKeys.A),                // a / A
            new(X1Key.B, VirtualKeys.B),                // b / B
            new(X1Key.C, VirtualKeys.C),                // c / C
            new(X1Key.D, VirtualKeys.D),                // d / D
            new(X1Key.E, VirtualKeys.E),                // e / E
            new(X1Key.F, VirtualKeys.F),                // f / F
            new(X1Key.G, VirtualKeys.G),                // g / G
            new(X1Key.H, VirtualKeys.H),                // h / H
            new(X1Key.I, VirtualKeys.I),                // i / I
            new(X1Key.J, VirtualKeys.J),                // j / J
            new(X1Key.K, VirtualKeys.K),                // k / K
            new(X1Key.L, VirtualKeys.L),                // l / L
            new(X1Key.M, VirtualKeys.M),                // m / M
            new(X1Key.N, VirtualKeys.N),                // n / N
            new(X1Key.O, VirtualKeys.O),                // o / O
            new(X1Key.P, VirtualKeys.P),                // p / P
            new(X1Key.Q, VirtualKeys.Q),                // q / Q
            new(X1Key.R, VirtualKeys.R),                // r / R
            new(X1Key.S, VirtualKeys.S),                // s / S
            new(X1Key.T, VirtualKeys.T),                // t / T
            new(X1Key.U, VirtualKeys.U),                // u / U
            new(X1Key.V, VirtualKeys.V),                // v / V
            new(X1Key.W, VirtualKeys.W),                // w / W
            new(X1Key.X, VirtualKeys.X),                // x / X
            new(X1Key.Y, VirtualKeys.Y),                // y / Y
            new(X1Key.Z, VirtualKeys.Z),                // z / Z
            new(X1Key.Minus, VirtualKeys.OemMinus),     // - / =
            new(X1Key.Caret, VirtualKeys.OemPlus),      // ^ / ~
            new(X1Key.Yen, VirtualKeys.Oem5),           // \ / |
            new(X1Key.At, VirtualKeys.Scroll),          // @ / `
            new(X1Key.LeftBracket, VirtualKeys.Oem4),   // [ / {
            new(X1Key.Semicolon, VirtualKeys.Oem1),     // ; / +
            new(X1Key.Colon, VirtualKeys.Oem7),         // : / *
            new(X1Key.RightBracket, VirtualKeys.Oem6),  // ] / }
            new(X1Key.Comma, VirtualKeys.OemComma),     // , / <
            new(X1Key.Period, VirtualKeys.OemPeriod),   // . / >
            new(X1Key.Slash, VirtualKeys.Oem2),         // / / ?
            new(X1Key.Underscore, VirtualKeys.RShift),   // _ (ロ)

            // テンキー部
            new(X1Key.NumPad0, VirtualKeys.NumPad0),    // 0
            new(X1Key.NumPad1, VirtualKeys.NumPad1),    // 1
            new(X1Key.NumPad2, VirtualKeys.NumPad2),    // 2
            new(X1Key.NumPad3, VirtualKeys.NumPad3),    // 3
            new(X1Key.NumPad4, VirtualKeys.NumPad4),    // 4
            new(X1Key.NumPad5, VirtualKeys.NumPad5),    // 5
            new(X1Key.NumPad6, VirtualKeys.NumPad6),    // 6
            new(X1Key.NumPad7, VirtualKeys.NumPad7),    // 7
            new(X1Key.NumPad8, VirtualKeys.NumPad8),    // 8
            new(X1Key.NumPad9, VirtualKeys.NumPad9),    // 9
            new(X1Key.HomeClr, VirtualKeys.NumLock),    // CLR HOME
            new(X1Key.Divide, VirtualKeys.Divide),      // /
            new(X1Key.Multiply, VirtualKeys.Multiply),  // *
            new(X1Key.Subtract, VirtualKeys.Subtract),  // -
            new(X1Key.Add, VirtualKeys.Add),            // +
            new(X1Key.Equal, null),                     // =
            new(X1Key.Separator, null),                 // ,
            new(X1Key.Decimal, VirtualKeys.Decimal),    // .
            new(X1Key.Left, VirtualKeys.Left),          // ←
            new(X1Key.Up, VirtualKeys.Up),              // ↑
            new(X1Key.Right, VirtualKeys.Right),        // →
            new(X1Key.Down, VirtualKeys.Down),          // ↓
        };

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        public static bool IsKeyDown(X1Key key)
        {
            var vKey = KeyTable.Where(x => x.X1Key == key).Select(x => x.VKey).First();
            return vKey is { } vk && (GetAsyncKeyState((int)vk) & 0x8000) != 0;
        }
    }
}
