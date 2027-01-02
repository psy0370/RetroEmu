using RetroEmu.Machine.X1.Hardware;
using SDL3;

namespace X1Window
{
    public static class Keyboard
    {
        private record struct KeyMapEntry(X1Key X1Key, SDL.Scancode? Scancode);

        private static readonly KeyMapEntry[] KeyTable =
        {
            // ファンクション
            new(X1Key.F1, SDL.Scancode.F1),
            new(X1Key.F2, SDL.Scancode.F2),
            new(X1Key.F3, SDL.Scancode.F3),
            new(X1Key.F4, SDL.Scancode.F4),
            new(X1Key.F5, SDL.Scancode.F5),
            new(X1Key.RollUp, SDL.Scancode.Pageup),
            new(X1Key.RollDown, SDL.Scancode.Pagedown),
            new(X1Key.Help, SDL.Scancode.F7),
            new(X1Key.Copy, SDL.Scancode.F8),
            new(X1Key.Rew, SDL.Scancode.F10),
            new(X1Key.Stop, SDL.Scancode.F11),
            new(X1Key.Fast, SDL.Scancode.F12),

            // 特殊・修飾
            new(X1Key.Escape, SDL.Scancode.Escape),
            new(X1Key.Tab, SDL.Scancode.Tab),
            new(X1Key.Control, SDL.Scancode.LCtrl),
            new(X1Key.Shift, SDL.Scancode.LShift),
            new(X1Key.Break, SDL.Scancode.Backspace),
            new(X1Key.DelIns, SDL.Scancode.Delete),
            new(X1Key.Return, SDL.Scancode.Return),
            new(X1Key.Graph, SDL.Scancode.LAlt),
            new(X1Key.CapsLock, SDL.Scancode.Capslock),
            new(X1Key.Space, SDL.Scancode.Space),
            new(X1Key.Kana, SDL.Scancode.RAlt),
            new(X1Key.Xfer, null),

            // フルキー部
            new(X1Key.D0, SDL.Scancode.Alpha0),                 // 0
            new(X1Key.D1, SDL.Scancode.Alpha1),                 // 1 / !
            new(X1Key.D2, SDL.Scancode.Alpha2),                 // 2 / "
            new(X1Key.D3, SDL.Scancode.Alpha3),                 // 3 / #
            new(X1Key.D4, SDL.Scancode.Alpha4),                 // 4 / $
            new(X1Key.D5, SDL.Scancode.Alpha5),                 // 5 / %
            new(X1Key.D6, SDL.Scancode.Alpha6),                 // 6 / &
            new(X1Key.D7, SDL.Scancode.Alpha7),                 // 7 / '
            new(X1Key.D8, SDL.Scancode.Alpha8),                 // 8 / (
            new(X1Key.D9, SDL.Scancode.Alpha9),                 // 9 / )
            new(X1Key.A, SDL.Scancode.A),                       // a / A
            new(X1Key.B, SDL.Scancode.B),                       // b / B
            new(X1Key.C, SDL.Scancode.C),                       // c / C
            new(X1Key.D, SDL.Scancode.D),                       // d / D
            new(X1Key.E, SDL.Scancode.E),                       // e / E
            new(X1Key.F, SDL.Scancode.F),                       // f / F
            new(X1Key.G, SDL.Scancode.G),                       // g / G
            new(X1Key.H, SDL.Scancode.H),                       // h / H
            new(X1Key.I, SDL.Scancode.I),                       // i / I
            new(X1Key.J, SDL.Scancode.J),                       // j / J
            new(X1Key.K, SDL.Scancode.K),                       // k / K
            new(X1Key.L, SDL.Scancode.L),                       // l / L
            new(X1Key.M, SDL.Scancode.M),                       // m / M
            new(X1Key.N, SDL.Scancode.N),                       // n / N
            new(X1Key.O, SDL.Scancode.O),                       // o / O
            new(X1Key.P, SDL.Scancode.P),                       // p / P
            new(X1Key.Q, SDL.Scancode.Q),                       // q / Q
            new(X1Key.R, SDL.Scancode.R),                       // r / R
            new(X1Key.S, SDL.Scancode.S),                       // s / S
            new(X1Key.T, SDL.Scancode.T),                       // t / T
            new(X1Key.U, SDL.Scancode.U),                       // u / U
            new(X1Key.V, SDL.Scancode.V),                       // v / V
            new(X1Key.W, SDL.Scancode.W),                       // w / W
            new(X1Key.X, SDL.Scancode.X),                       // x / X
            new(X1Key.Y, SDL.Scancode.Y),                       // y / Y
            new(X1Key.Z, SDL.Scancode.Z),                       // z / Z
            new(X1Key.Minus, SDL.Scancode.Minus),               // - / =
            new(X1Key.Caret, SDL.Scancode.Equals),              // ^ / ~
            new(X1Key.Yen, SDL.Scancode.Backslash),             // \ / |
            new(X1Key.At, SDL.Scancode.Scrolllock),             // @ / `
            new(X1Key.LeftBracket, SDL.Scancode.Leftbracket),   // [ / {
            new(X1Key.Semicolon, SDL.Scancode.Semicolon),       // ; / +
            new(X1Key.Colon, SDL.Scancode.Apostrophe),          // : / *
            new(X1Key.RightBracket, SDL.Scancode.Rightbracket), // ] / }
            new(X1Key.Comma, SDL.Scancode.Comma),               // , / <
            new(X1Key.Period, SDL.Scancode.Period),             // . / >
            new(X1Key.Slash, SDL.Scancode.Slash),               // / / ?
            new(X1Key.Underscore, SDL.Scancode.RShift),         // _ (ロ)

            // テンキー部
            new(X1Key.NumPad0, SDL.Scancode.Kp0),               // 0
            new(X1Key.NumPad1, SDL.Scancode.Kp1),               // 1
            new(X1Key.NumPad2, SDL.Scancode.Kp2),               // 2
            new(X1Key.NumPad3, SDL.Scancode.Kp3),               // 3
            new(X1Key.NumPad4, SDL.Scancode.Kp4),               // 4
            new(X1Key.NumPad5, SDL.Scancode.Kp5),               // 5
            new(X1Key.NumPad6, SDL.Scancode.Kp6),               // 6
            new(X1Key.NumPad7, SDL.Scancode.Kp7),               // 7
            new(X1Key.NumPad8, SDL.Scancode.Kp8),               // 8
            new(X1Key.NumPad9, SDL.Scancode.Kp9),               // 9
            new(X1Key.HomeClr, SDL.Scancode.NumLockClear),      // CLR HOME
            new(X1Key.Divide, SDL.Scancode.KpDivide),           // /
            new(X1Key.Multiply, SDL.Scancode.KpMultiply),       // *
            new(X1Key.Subtract, SDL.Scancode.KpMinus),          // -
            new(X1Key.Add, SDL.Scancode.KpPlus),                // +
            new(X1Key.Equal, null),                             // =
            new(X1Key.Separator, null),                         // ,
            new(X1Key.Decimal, SDL.Scancode.KpPeriod),          // .
            new(X1Key.Left, SDL.Scancode.Left),                 // ←
            new(X1Key.Up, SDL.Scancode.Up),                     // ↑
            new(X1Key.Right, SDL.Scancode.Right),               // →
            new(X1Key.Down, SDL.Scancode.Down),                 // ↓
        };

        private static readonly Dictionary<X1Key, SDL.Scancode> KeyMap = KeyTable
             .Where(x => x.Scancode.HasValue)
             .ToDictionary(x => x.X1Key, x => x.Scancode!.Value);

        public static bool IsKeyDown(X1Key key)
        {
            if (!KeyMap.TryGetValue(key, out var scancode))
            {
                return false;
            }
            var state = SDL.GetKeyboardState(out _);
            return state[(int)scancode];
        }
    }
}
