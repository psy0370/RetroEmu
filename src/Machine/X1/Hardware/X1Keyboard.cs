namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        public enum X1Key : int
        {
            None,

            // ファンクション
            F1,
            F2,
            F3,
            F4,
            F5,
            RollUp,
            RollDown,
            Help,
            Copy,
            Rew,
            Stop,
            Fast,

            // 特殊・修飾
            Escape,
            Tab,
            Control,
            Shift,
            Break,
            DelIns,
            Return,
            Graph,
            CapsLock,
            Space,
            Kana,
            Xfer,

            // フルキー部
            D0,                 // 0
            D1,                 // 1 / !
            D2,                 // 2 / "
            D3,                 // 3 / #
            D4,                 // 4 / $
            D5,                 // 5 / %
            D6,                 // 6 / &
            D7,                 // 7 / '
            D8,                 // 8 / (
            D9,                 // 9 / )
            A,                  // a / A
            B,                  // b / B
            C,                  // c / C
            D,                  // d / D
            E,                  // e / E
            F,                  // f / F
            G,                  // g / G
            H,                  // h / H
            I,                  // i / I
            J,                  // j / J
            K,                  // k / K
            L,                  // l / L
            M,                  // m / M
            N,                  // n / N
            O,                  // o / O
            P,                  // p / P
            Q,                  // q / Q
            R,                  // r / R
            S,                  // s / S
            T,                  // t / T
            U,                  // u / U
            V,                  // v / V
            W,                  // w / W
            X,                  // x / X
            Y,                  // y / Y
            Z,                  // z / Z
            Minus,              // - / =
            Caret,              // ^ / ~
            Yen,                // \ / |
            At,                 // @ / `
            LeftBracket,        // [ / {
            Semicolon,          // ; / +
            Colon,              // : / *
            RightBracket,       // ] / }
            Comma,              // , / <
            Period,             // . / >
            Slash,              // / / ?
            Underscore,         // _ (ロ)

            // テンキー部
            NumPad0,            // 0
            NumPad1,            // 1
            NumPad2,            // 2
            NumPad3,            // 3
            NumPad4,            // 4
            NumPad5,            // 5
            NumPad6,            // 6
            NumPad7,            // 7
            NumPad8,            // 8
            NumPad9,            // 9
            HomeClr,            // CLR HOME
            Divide,             // /
            Multiply,           // *
            Subtract,           // -
            Add,                // +
            Equal,              // =
            Separator,          // ,
            Decimal,            // .
            Left,               // ←
            Up,                 // ↑
            Right,              // →
            Down,               // ↓
        }

        internal class X1Keyboard
        {
            private const int RepeatDelayFrames = 33;

            private const int RepeatIntervalFrames = 4;

            private const int KeyEventQueueCapacity = 8;

            public event Action? KeyInputInterrupt;

            private record struct KeyMapEntry(
                X1Key X1Key,
                byte Normal,
                byte Shifted,
                byte Ctrl,
                byte Kana,
                byte ShiftedKana,
                byte Graph,
                bool IsTenKey = false,
                bool IsFunc = false,
                bool IsCapsTarget = false
            );

            private static readonly KeyMapEntry[] KeyTable =
            {
                new(X1Key.F1, 0x71, 0x76, 0x71, 0x71, 0x76, 0x71, IsFunc: true),
                new(X1Key.F2, 0x72, 0x77, 0x72, 0x72, 0x77, 0x72, IsFunc: true),
                new(X1Key.F3, 0x73, 0x78, 0x73, 0x73, 0x78, 0x73, IsFunc: true),
                new(X1Key.F4, 0x74, 0x79, 0x74, 0x74, 0x79, 0x74, IsFunc: true),
                new(X1Key.F5, 0x75, 0x7a, 0x75, 0x75, 0x7a, 0x75, IsFunc: true),
                new(X1Key.RollUp, 0xec, 0xec, 0xec, 0xec, 0xec, 0xec),
                new(X1Key.RollDown, 0xeb, 0xeb, 0xeb, 0xeb, 0xeb, 0xeb),
                new(X1Key.Help, 0xe2, 0xe2, 0xe2, 0xe2, 0xe2, 0xe2),
                new(X1Key.Copy, 0xe1, 0xe1, 0xe1, 0xe1, 0xe1, 0xe1),
                new(X1Key.Rew, 0xc4, 0xc6, 0xc4, 0xc4, 0xc6, 0xc4),
                new(X1Key.Stop, 0xc1, 0xc0, 0xc1, 0xc1, 0xc0, 0xc1),
                new(X1Key.Fast, 0xc3, 0xc5, 0xc3, 0xc3, 0xc5, 0xc3),
                new(X1Key.Escape, 0x1b, 0x1b, 0x1b, 0x1b, 0x1b, 0x1b),
                new(X1Key.Tab, 0x09, 0x09, 0x09, 0x09, 0x09, 0x09),
                new(X1Key.Break, 0x13, 0x03, 0x13, 0x13, 0x03, 0x13),
                new(X1Key.DelIns, 0x08, 0x12, 0x00, 0x08, 0x12, 0x08),
                new(X1Key.Return, 0x0d, 0x0d, 0x0d, 0x0d, 0x0d, 0x0d),
                new(X1Key.Space, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20),
                new(X1Key.Xfer, 0xe8, 0xe8, 0xe8, 0xe8, 0xe8, 0xe8),
                new(X1Key.D0, 0x30, 0x30, 0x30, 0xdc, 0xa6, 0xfa),
                new(X1Key.D1, 0x31, 0x21, 0x31, 0xc7, 0xc7, 0xf1),
                new(X1Key.D2, 0x32, 0x22, 0x32, 0xcc, 0xcc, 0xf2),
                new(X1Key.D3, 0x33, 0x23, 0x33, 0xb1, 0xa7, 0xf3),
                new(X1Key.D4, 0x34, 0x24, 0x34, 0xb3, 0xa9, 0xf4),
                new(X1Key.D5, 0x35, 0x25, 0x35, 0xb4, 0xaa, 0xf5),
                new(X1Key.D6, 0x36, 0x26, 0x36, 0xb5, 0xab, 0xf6),
                new(X1Key.D7, 0x37, 0x27, 0x37, 0xd4, 0xac, 0xf7),
                new(X1Key.D8, 0x38, 0x28, 0x38, 0xd5, 0xad, 0xf8),
                new(X1Key.D9, 0x39, 0x29, 0x39, 0xd6, 0xae, 0xf9),
                new(X1Key.A, 0x61, 0x41, 0x01, 0xc1, 0xc1, 0x7f, IsCapsTarget: true),
                new(X1Key.B, 0x62, 0x42, 0x02, 0xba, 0xba, 0x84, IsCapsTarget: true),
                new(X1Key.C, 0x63, 0x43, 0x03, 0xbf, 0xbf, 0x82, IsCapsTarget: true),
                new(X1Key.D, 0x64, 0x44, 0x04, 0xbc, 0xbc, 0xea, IsCapsTarget: true),
                new(X1Key.E, 0x65, 0x45, 0x05, 0xb2, 0xa8, 0xe2, IsCapsTarget: true),
                new(X1Key.F, 0x66, 0x46, 0x06, 0xca, 0xca, 0xeb, IsCapsTarget: true),
                new(X1Key.G, 0x67, 0x47, 0x07, 0xb7, 0xb7, 0xec, IsCapsTarget: true),
                new(X1Key.H, 0x68, 0x48, 0x08, 0xb8, 0xb8, 0xed, IsCapsTarget: true),
                new(X1Key.I, 0x69, 0x49, 0x09, 0xc6, 0xc6, 0xe7, IsCapsTarget: true),
                new(X1Key.J, 0x6a, 0x4a, 0x0a, 0xcf, 0xcf, 0xee, IsCapsTarget: true),
                new(X1Key.K, 0x6b, 0x4b, 0x0b, 0xc9, 0xc9, 0xef, IsCapsTarget: true),
                new(X1Key.L, 0x6c, 0x4c, 0x0c, 0xd8, 0xd8, 0x8e, IsCapsTarget: true),
                new(X1Key.M, 0x6d, 0x4d, 0x0d, 0xd3, 0xd3, 0x86, IsCapsTarget: true),
                new(X1Key.N, 0x6e, 0x4e, 0x0e, 0xd0, 0xd0, 0x85, IsCapsTarget: true),
                new(X1Key.O, 0x6f, 0x4f, 0x0f, 0xd7, 0xd7, 0xf0, IsCapsTarget: true),
                new(X1Key.P, 0x70, 0x50, 0x10, 0xbe, 0xbe, 0x8d, IsCapsTarget: true),
                new(X1Key.Q, 0x71, 0x51, 0x11, 0xc0, 0xc0, 0xe0, IsCapsTarget: true),
                new(X1Key.R, 0x72, 0x52, 0x12, 0xbd, 0xbd, 0xe3, IsCapsTarget: true),
                new(X1Key.S, 0x73, 0x53, 0x13, 0xc4, 0xc4, 0xe9, IsCapsTarget: true),
                new(X1Key.T, 0x74, 0x54, 0x14, 0xb6, 0xb6, 0xe4, IsCapsTarget: true),
                new(X1Key.U, 0x75, 0x55, 0x15, 0xc5, 0xc5, 0xe6, IsCapsTarget: true),
                new(X1Key.V, 0x76, 0x56, 0x16, 0xcb, 0xcb, 0x83, IsCapsTarget: true),
                new(X1Key.W, 0x77, 0x57, 0x17, 0xc3, 0xc3, 0xe1, IsCapsTarget: true),
                new(X1Key.X, 0x78, 0x58, 0x18, 0xbb, 0xbb, 0x81, IsCapsTarget: true),
                new(X1Key.Y, 0x79, 0x59, 0x19, 0xdd, 0xdd, 0xe5, IsCapsTarget: true),
                new(X1Key.Z, 0x7a, 0x5a, 0x1a, 0xc2, 0xaf, 0x80, IsCapsTarget: true),
                new(X1Key.Minus, 0x2d, 0x3d, 0x1f, 0xce, 0xce, 0x8c),
                new(X1Key.Caret, 0x5e, 0x7e, 0x1e, 0xcd, 0xcd, 0x8b),
                new(X1Key.Yen, 0x5c, 0x7c, 0x1c, 0xb0, 0xb0, 0xfb),
                new(X1Key.At, 0x40, 0x60, 0x00, 0xde, 0xde, 0x8a),
                new(X1Key.LeftBracket, 0x5b, 0x7b, 0x1b, 0xdf, 0xa2, 0xfc),
                new(X1Key.Semicolon, 0x3b, 0x2b, 0x3b, 0xda, 0xda, 0x89),
                new(X1Key.Colon, 0x3a, 0x2a, 0x3a, 0xb9, 0xb9, 0xfd),
                new(X1Key.RightBracket, 0x5d, 0x7d, 0x1d, 0xd1, 0xa3, 0xe8),
                new(X1Key.Comma, 0x2c, 0x3c, 0x00, 0xc8, 0xa4, 0x87),
                new(X1Key.Period, 0x2e, 0x3e, 0x00, 0xd9, 0xa1, 0x88),
                new(X1Key.Slash, 0x2f, 0x3f, 0x2f, 0xd2, 0xa5, 0xfe),
                new(X1Key.Underscore, 0x5f, 0x5f, 0x1f, 0xdb, 0xa0, 0xff),
                new(X1Key.NumPad0, 0x30, 0x30, 0x30, 0x30, 0x30, 0x8f, IsTenKey: true),
                new(X1Key.NumPad1, 0x31, 0x31, 0x31, 0x31, 0x31, 0x99, IsTenKey: true),
                new(X1Key.NumPad2, 0x32, 0x32, 0x32, 0x32, 0x32, 0x92, IsTenKey: true),
                new(X1Key.NumPad3, 0x33, 0x33, 0x33, 0x33, 0x33, 0x98, IsTenKey: true),
                new(X1Key.NumPad4, 0x34, 0x34, 0x34, 0x34, 0x34, 0x95, IsTenKey: true),
                new(X1Key.NumPad5, 0x35, 0x35, 0x35, 0x35, 0x35, 0x96, IsTenKey: true),
                new(X1Key.NumPad6, 0x36, 0x36, 0x36, 0x36, 0x36, 0x94, IsTenKey: true),
                new(X1Key.NumPad7, 0x37, 0x37, 0x37, 0x37, 0x37, 0x9a, IsTenKey: true),
                new(X1Key.NumPad8, 0x38, 0x38, 0x38, 0x38, 0x38, 0x93, IsTenKey: true),
                new(X1Key.NumPad9, 0x39, 0x39, 0x39, 0x39, 0x39, 0x97, IsTenKey: true),
                new(X1Key.HomeClr, 0x0b, 0x0c, 0x0b, 0x0b, 0x0c, 0x0b, IsTenKey: true),
                new(X1Key.Divide, 0x2f, 0x2f, 0x2f, 0x2f, 0x2f, 0x9e, IsTenKey: true),
                new(X1Key.Multiply, 0x2a, 0x2a, 0x2a, 0x2a, 0x2a, 0x9b, IsTenKey: true),
                new(X1Key.Subtract, 0x2d, 0x2d, 0x2d, 0x2d, 0x2d, 0x9c, IsTenKey: true),
                new(X1Key.Add, 0x2b, 0x2b, 0x2b, 0x2b, 0x2b, 0x9d, IsTenKey: true),
                new(X1Key.Separator, 0x2c, 0x2c, 0x2c, 0x2c, 0x2c, 0x91, IsTenKey: true),
                new(X1Key.Decimal, 0x2e, 0x2e, 0x2e, 0x2e, 0x2e, 0x9f, IsTenKey: true),
                new(X1Key.Left, 0x1d, 0x1d, 0x1d, 0x1d, 0x1d, 0x1d),
                new(X1Key.Up, 0x1e, 0x1e, 0x1e, 0x1e, 0x1e, 0x1e),
                new(X1Key.Right, 0x1c, 0x1c, 0x1c, 0x1c, 0x1c, 0x1c),
                new(X1Key.Down, 0x1f, 0x1f, 0x1f, 0x1f, 0x1f, 0x1f),
            };

            private readonly IX1Input _input;

            private readonly List<KeyMapEntry> _capturePressedKey = [];

            private readonly Lock _lock = new();

            private readonly HashSet<X1Key> _ignoredKeys = [];

            private readonly Queue<(byte Function, byte Ascii)> _keyEventQueue = new(KeyEventQueueCapacity);

            private bool _isKeyEventQueueEnabled;

            private byte _currentFunction = 0xff;

            private byte _currentAscii;

            private X1Key _lastPressedKey = X1Key.None;

            private bool _wasCapsKeyDown;

            private bool _wasKanaKeyDown;

            private bool _isCapsLock;

            private bool _isKanaLock;

            private int _frameCounter;

            private bool _isRepeating;

            internal X1Keyboard(IX1Input input)
            {
                _input = input;
            }

            public void PollKeys()
            {
                var isCapsKeyDown = _input.IsKeyDown(X1Key.CapsLock);
                if (isCapsKeyDown && !_wasCapsKeyDown)
                {
                    _isCapsLock = !_isCapsLock;
                }
                _wasCapsKeyDown = isCapsKeyDown;

                var isKanaKeyDown = _input.IsKeyDown(X1Key.Kana);
                if (isKanaKeyDown && !_wasKanaKeyDown)
                {
                    _isKanaLock = !_isKanaLock;
                }
                _wasKanaKeyDown = isKanaKeyDown;

                var isShift = _input.IsKeyDown(X1Key.Shift);
                var isCtrl = _input.IsKeyDown(X1Key.Control);
                var isGraph = _input.IsKeyDown(X1Key.Graph);
                var isTenKey = false;
                var isFunc = false;

                byte func = 0xff;
                byte ascii = 0x00;
                var detectedKey = X1Key.None;
                var hasValidKey = false;

                _capturePressedKey.RemoveAll(k => !_input.IsKeyDown(k.X1Key));
                var heldBefore = _capturePressedKey.Select(k => k.X1Key).ToHashSet();

                foreach (var entry in KeyTable)
                {
                    if (_input.IsKeyDown(entry.X1Key) && !_capturePressedKey.Contains(entry))
                    {
                        _capturePressedKey.Add(entry);
                    }
                }

                _ignoredKeys.RemoveWhere(k => !_capturePressedKey.Any(p => p.X1Key == k));

                if (_lastPressedKey != X1Key.None && !_capturePressedKey.Any(p => p.X1Key == _lastPressedKey))
                {
                    foreach (var entry in _capturePressedKey)
                    {
                        if (heldBefore.Contains(entry.X1Key))
                        {
                            _ignoredKeys.Add(entry.X1Key);
                        }
                    }
                }

                var validPressedKeys = _capturePressedKey
                    .Where(k => !_ignoredKeys.Contains(k.X1Key))
                    .ToList();

                if (validPressedKeys.Count > 0)
                {
                    var lastKeyEntry = validPressedKeys[^1];
                    detectedKey = lastKeyEntry.X1Key;
                    isTenKey = lastKeyEntry.IsTenKey;
                    isFunc = lastKeyEntry.IsFunc;
                    var isShifted = lastKeyEntry.IsCapsTarget ? (isShift ^ _isCapsLock) : isShift;

                    if (isCtrl && (lastKeyEntry.Ctrl != 0x00 || detectedKey == X1Key.D2))
                    {
                        ascii = lastKeyEntry.Ctrl;
                    }
                    else if (isGraph && lastKeyEntry.Graph != 0x00)
                    {
                        ascii = lastKeyEntry.Graph;
                    }
                    else if (_isKanaLock && isShift && lastKeyEntry.ShiftedKana != 0x00)
                    {
                        ascii = lastKeyEntry.ShiftedKana;
                    }
                    else if (_isKanaLock && lastKeyEntry.Kana != 0x00)
                    {
                        ascii = lastKeyEntry.Kana;
                    }
                    else if (isShifted)
                    {
                        ascii = lastKeyEntry.Shifted;
                    }
                    else
                    {
                        ascii = lastKeyEntry.Normal;
                    }

                    hasValidKey = detectedKey != X1Key.None &&
                        (ascii != 0x00 || (isCtrl && detectedKey == X1Key.D2));
                }

                var isInterruptNeeded = false;
                var isEventQueued = false;
                lock (_lock)
                {
                    if (!hasValidKey)
                    {
                        if (_lastPressedKey != X1Key.None)
                        {
                            isInterruptNeeded = true;
                        }
                        _frameCounter = 0;
                        _isRepeating = false;
                        func = 0xff;
                        ascii = 0x00;
                        detectedKey = X1Key.None;
                    }
                    else if (_lastPressedKey != detectedKey)
                    {
                        _frameCounter = 0;
                        _isRepeating = false;
                        isInterruptNeeded = true;
                    }
                    else if (!isFunc)
                    {
                        _frameCounter++;

                        if (!_isRepeating)
                        {
                            if (_frameCounter >= RepeatDelayFrames)
                            {
                                _isRepeating = true;
                                _frameCounter = 0;
                                isInterruptNeeded = true;
                            }
                        }
                        else
                        {
                            if (_frameCounter >= RepeatIntervalFrames)
                            {
                                _frameCounter = 0;
                                isInterruptNeeded = true;
                            }
                        }
                    }

                    if (hasValidKey)
                    {
                        // bit 6：キー入力 ⇒ 有で固定
                        func &= 0xbf;
                        // bit 7：テンキー部の入力
                        if (isTenKey || isFunc)
                        {
                            func &= 0x7f;
                        }
                        // bit 5：リピート機能の有無
                        if (_isRepeating)
                        {
                            func &= 0xdf;
                        }
                        // bit 4：[GRPH] キーの入力
                        if (isGraph)
                        {
                            func &= 0xef;
                        }
                        // bit 3：[CAPS LOCK] キーの入力
                        if (_isCapsLock)
                        {
                            func &= 0xf7;
                        }
                        // bit 2：[カナ] キーの入力
                        if (_isKanaLock)
                        {
                            func &= 0xfb;
                        }
                        // bit 1：[SHIFT] キーの入力
                        if (isShift)
                        {
                            func &= 0xfd;
                        }
                        // [CTRL] キーの入力
                        if (isCtrl)
                        {
                            func &= 0xfe;
                        }
                    }

                    _lastPressedKey = detectedKey;
                    _currentFunction = func;
                    _currentAscii = ascii;

                    if (isInterruptNeeded && _isKeyEventQueueEnabled && _keyEventQueue.Count < KeyEventQueueCapacity)
                    {
                        _keyEventQueue.Enqueue((func, ascii));
                        isEventQueued = true;
                    }
                }

                if (isEventQueued)
                {
                    KeyInputInterrupt?.Invoke();
                }
            }

            public void SetKeyEventQueueEnabled(bool enabled)
            {
                lock (_lock)
                {
                    if (_isKeyEventQueueEnabled != enabled)
                    {
                        _isKeyEventQueueEnabled = enabled;
                        _keyEventQueue.Clear();
                    }
                }
            }

            public bool HasKeyEvent()
            {
                lock (_lock)
                {
                    return _keyEventQueue.Count > 0;
                }
            }

            public (byte Function, byte Ascii) ReadKeyData()
            {
                lock (_lock)
                {
                    return _keyEventQueue.TryDequeue(out var keyEvent) ? keyEvent : (_currentFunction, _currentAscii);
                }
            }
        }
    }
}
