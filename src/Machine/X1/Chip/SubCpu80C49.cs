using RetroEmu.Machine.X1.Hardware;

namespace RetroEmu
{
    namespace Machine.X1.Chip
    {
        internal class SubCpu80C49
        {
            private enum RxState
            {
                Command,
                Argument,
            }

            public event Action<bool>? InterruptLineChanged;

            public bool InterruptRequested { get; private set; }

            public byte? KeyInputInterruptVector { get; private set; } = null;

            public bool PossibleReceiveData => _outQueue.Count == 0;

            private readonly Queue<byte> _outQueue = [];

            private readonly byte[,] _timer = new byte[,]
            {
                    { 0x00, 0x00, 0xff, 0xff, 0x0f, 0xff },
                    { 0x00, 0x00, 0xff, 0xff, 0x0f, 0xff },
                    { 0x00, 0x00, 0xff, 0xff, 0x0f, 0xff },
                    { 0x00, 0x00, 0xff, 0xff, 0x0f, 0xff },
                    { 0x00, 0x00, 0xff, 0xff, 0x0f, 0xff },
                    { 0x00, 0x00, 0xff, 0xff, 0x0f, 0xff },
                    { 0x00, 0x00, 0xff, 0xff, 0x0f, 0xff },
                    { 0x00, 0x00, 0xff, 0xff, 0x0f, 0xff },
            };

            private readonly Dictionary<byte, int> _commandTable = new()
            {
                [0x00] = 0, // ダミー
                [0xd0] = 6, // タイマー0セット
                [0xd1] = 6, // タイマー1セット
                [0xd2] = 6, // タイマー2セット
                [0xd3] = 6, // タイマー3セット
                [0xd4] = 6, // タイマー4セット
                [0xd5] = 6, // タイマー5セット
                [0xd6] = 6, // タイマー6セット
                [0xd7] = 6, // タイマー7セット
                [0xd8] = 0, // タイマー0読み出し
                [0xd9] = 0, // タイマー1読み出し
                [0xda] = 0, // タイマー2読み出し
                [0xdb] = 0, // タイマー3読み出し
                [0xdc] = 0, // タイマー4読み出し
                [0xdd] = 0, // タイマー5読み出し
                [0xde] = 0, // タイマー6読み出し
                [0xdf] = 0, // タイマー7読み出し
                [0xe3] = 0, // ゲームキーデータ読み出し
                [0xe4] = 1, // キー入力割り込みベクタセット
                [0xe6] = 0, // キーデータ読み出し
                [0xe7] = 1, // TVコントロール
                [0xe8] = 0, // TVコントロール読み出し
                [0xe9] = 1, // カセットデッキコントロール
                [0xea] = 0, // カセットデッキ状態読み出し
                [0xeb] = 0, // カセットセンサー読み出し
                [0xec] = 3, // カレンダーセット
                [0xed] = 0, // カレンダー読み出し
                [0xee] = 3, // 時計セット
                [0xef] = 0, // 時計読み出し
            };

            private readonly X1Keyboard _keyboard;

            private RxState _rxState = RxState.Command;

            private byte _activeCommand = 0x00;

            private int _requiredLength = 0;

            private int _receivedLength = 0;

            private byte[] _argumentBuffer = new byte[6];

            internal SubCpu80C49(X1Keyboard keyboard)
            {
                _keyboard = keyboard;
                keyboard.KeyInputInterrupt += UpdateInterruptRequest;
            }

            public byte AcknowledgeInterrupt()
            {
                if (InterruptRequested)
                {
                    QueueKeyData();
                    UpdateInterruptRequest();
                    return KeyInputInterruptVector ?? 0xff;
                }

                return 0xff;
            }

            public void WritePort1900(byte value) => ProcessInputData(value);

            public byte ReadPort1900()
            {
                if (_outQueue.TryDequeue(out var value))
                {
                    UpdateInterruptRequest();
                    return value;
                }
                return 0xff;
            }

            private static DateTimeOffset GetNow() => new(DateTime.Now);

            private static byte ConvertBcd(int value) => (byte)(((value / 10) << 4) | (value % 10));

            private void ProcessInputData(byte value)
            {
                if (_rxState == RxState.Argument)
                {
                    _argumentBuffer[_receivedLength] = value;
                    if (++_receivedLength == _requiredLength)
                    {
                        _rxState = RxState.Command;
                        _receivedLength = 0;
                        ExecuteCommand();
                    }
                    return;
                }
                if (_commandTable.TryGetValue(value, out var required))
                {
                    _activeCommand = value;
                    if (required > 0)
                    {
                        _requiredLength = required;
                        _rxState = RxState.Argument;
                    }
                    else
                    {
                        ExecuteCommand();
                    }
                    return;
                }

                Console.WriteLine($"Unknown SubCPU cmd: 0x{value:X2}");
            }

            private void ExecuteCommand()
            {
                switch (_activeCommand)
                {
                    case 0xd8:
                    case 0xd9:
                    case 0xda:
                    case 0xdb:
                    case 0xdc:
                    case 0xdd:
                    case 0xde:
                    case 0xdf:
                        QueueTimer(_activeCommand - 0xd8);
                        break;

                    case 0xe3:
                        QueueGameKeyData();
                        break;

                    case 0xe4:
                        SetKeyInputInterruptVector();
                        break;

                    case 0xe6:
                        QueueKeyData();
                        break;

                    case 0xe8:
                        _outQueue.Enqueue(0x04);
                        break;

                    case 0xeb:
                        QueueCassettSensor();
                        break;

                    case 0xec:
                        SetCalendar();
                        break;

                    case 0xed:
                        QueueCalendar();
                        break;

                    case 0xee:
                        SetTime();
                        break;

                    case 0xef:
                        QueueTime();
                        break;
                }

                UpdateInterruptRequest();
            }

            private void QueueTimer(int no)
            {
                for (var i = 0; i < 6; i++)
                {
                    _outQueue.Enqueue(_timer[no, i]);
                }
            }

            private void QueueGameKeyData()
            {
                // モードB未実装のため、現在は00H×3を固定で返却
                _outQueue.Enqueue(0x00);
                _outQueue.Enqueue(0x00);
                _outQueue.Enqueue(0x00);
            }

            // キーデータ
            // 1バイト目 = ファンクション部（ASCII が取得できない場合は常に 0xff）
            // D7 D6 D5 D4 D3 D2 D1 D0
            //  T  P  R  G  L  K  S  C
            // T テンキー部の入力           0:有/1:無
            // P キー入力                   0:有/1:無
            // R リピート機能の有無         0:有/1:無
            // G [GRPH] キーの入力          0:有/1:無
            // L [CAPS LOCK] キーの入力     0:有/1:無
            // K [カナ] キーの入力          0:有/1:無
            // S [SHIFT] キーの入力         0:有/1:無
            // C [CTRL] キーの入力          0:有/1:無
            //
            // 2バイト目 = ASCII コード
            // ASCII コードを算出する修飾キーの優先順位
            // CTRL > GRAPH(+SHIFT) > カナ(+SHIFT) > CPAS･SHIFT
            private void QueueKeyData()
            {
                var (function, ascii) = _keyboard.ReadKeyData();

                _outQueue.Enqueue(function);
                _outQueue.Enqueue(ascii);
            }

            private void SetKeyInputInterruptVector()
            {
                KeyInputInterruptVector = _argumentBuffer[0] == 0x00 ? null : _argumentBuffer[0];
                _keyboard.SetKeyEventQueueEnabled(KeyInputInterruptVector is not null);
            }

            // カセットセンスデータ
            // D7 D6 D5 D4 D3 D2 D1 D0
            //                 │  │  └ 0: テープ停止中
            //                 │  │    1: テープ回転中
            //                 │  └─── 0: テープがセットされていない
            //                 │       1: テープがセットされている
            //                 └────── 0: 録音防止用のツメを折っていない
            //                         1: 録音防止用のツメを折ってある
            private void QueueCassettSensor()
            {
                var cassettSensor = 0x00;

                _outQueue.Enqueue((byte)cassettSensor);
            }

            // カレンダーデータ
            // 1バイト目 = 年
            // D7 D6 D5 D4 D3 D2 D1 D0
            // └─────────┘ └─────────┘
            //   10の位       1の位
            //
            // 2バイト目 = 月（1H:1月～cH:12月）、曜日（0H:日～6H:土）
            // D7 D6 D5 D4 D3 D2 D1 D0
            // └─────────┘ ☒ └──────┘
            //     月           曜日
            //
            // 3バイト目 = 日
            // D7 D6 D5 D4 D3 D2 D1 D0
            // └─────────┘ └─────────┘
            //   10の位       1の位
            private void SetCalendar()
            {
                // TimeProviderを導入するまではセットしない
            }

            private void QueueCalendar()
            {
                var date = GetNow();
                _outQueue.Enqueue(ConvertBcd(date.Year % 100));
                _outQueue.Enqueue((byte)((date.Month << 4) | (int)date.DayOfWeek));
                _outQueue.Enqueue(ConvertBcd(date.Day));
            }

            // 時計データ
            // 1バイト目 = 時
            // D7 D6 D5 D4 D3 D2 D1 D0
            // └─────────┘ └─────────┘
            //   10の位       1の位
            //
            // 2バイト目 = 分
            // D7 D6 D5 D4 D3 D2 D1 D0
            // ☒ └──────┘ └─────────┘
            //     10の位     1の位
            //
            // 3バイト目 = 秒
            // D7 D6 D5 D4 D3 D2 D1 D0
            // ☒ └──────┘ └─────────┘
            //     10の位     1の位
            private void SetTime()
            {
                // TimeProviderを導入するまではセットしない
            }

            private void QueueTime()
            {
                var date = GetNow();
                _outQueue.Enqueue(ConvertBcd(date.Hour));
                _outQueue.Enqueue(ConvertBcd(date.Minute));
                _outQueue.Enqueue(ConvertBcd(date.Second));
            }

            private void UpdateInterruptRequest() =>
                SetInterruptRequested(
                    KeyInputInterruptVector is not null && _outQueue.Count == 0 && _keyboard.HasKeyEvent()
                );

            private void SetInterruptRequested(bool value)
            {
                if (value != InterruptRequested)
                {
                    InterruptRequested = value;
                    InterruptLineChanged?.Invoke(value);
                }
            }
        }
    }
}
