using RetroEmu.Machine.X1.Hardware;

namespace RetroEmu
{
    namespace Machine.X1.Chip
    {
        internal class PsgAy38910
        {
            // レジスタ表
            //
            // R   レジスタ機能       D7  D6  D5  D4  D3  D2  D1  D0
            // R0  チャンネルA周波数  └─────────下位8ビット────────┘
            // R1                      ☒  ☒  ☒  ☒  └─上位4ビット┘
            // R2  チャンネルB周波数  └─────────下位8ビット────────┘
            // R3                      ☒  ☒  ☒  ☒  └─上位4ビット┘
            // R4  チャンネルC周波数  └─────────下位8ビット────────┘
            // R5                      ☒  ☒  ☒  ☒  └─上位4ビット┘
            // R6  ノイズ周波数        ☒  ☒  ☒  └─────5ビット────┘
            // R7  チャンネル選択     IN/OUT   ノイズ   トーン
            //                        IOB IOA  C   B   A   C   B   A
            // R8  チャンネルA音量     ☒  ☒  ☒   M  └───4ビット──┘
            // R9  チャンネルB音量     ☒  ☒  ☒   M  └───4ビット──┘
            // R10 チャンネルC音量     ☒  ☒  ☒   M  └───4ビット──┘
            // R11 エンベロープ周期   └─────────下位8ビット────────┘
            // R12                    └─────────上位8ビット────────┘
            // R13 エンベロープ形状    ☒  ☒  ☒  ☒  └───4ビット──┘
            // R14 JOY 1 (IOA)        └───────────8ビット──────────┘
            // R15 JOY 2 (IOB)        └───────────8ビット──────────┘

            private const int MaxWritesPerFrame = 8192;

            private static readonly byte[] RegisterMask = [
                0xff, 0x0f, 0xff, 0x0f, 0xff, 0x0f, 0x1f, 0xff,
                0x1f, 0x1f, 0x1f, 0xff, 0xff, 0x0f, 0xff, 0xff,
            ];

            private readonly byte[] _registers = new byte[RegisterMask.Length];

            private readonly List<RegisterWriteEntry> _registerWriteEntries = new(MaxWritesPerFrame);

            private readonly X1Clock _x1Clock;

            private byte _addressLatch;

            private long _frameBaseTick;

            internal PsgAy38910(X1Clock x1Clock)
            {
                _x1Clock = x1Clock;
            }

            public void WritePort1b00(byte value)
            {
                var data = (byte)(value & RegisterMask[_addressLatch]);
                _registers[_addressLatch] = data;
                if (_registerWriteEntries.Count < MaxWritesPerFrame)
                {
                    _registerWriteEntries.Add(
                        new RegisterWriteEntry(_x1Clock.TotalTicks - _frameBaseTick, _addressLatch, data)
                    );
                }
            }

            public byte ReadPort1b00()
            {
                if (_addressLatch <= 13)
                {
                    return _registers[_addressLatch];
                }

                // ジョイスティックの入力を返却 仮で0xffを固定で戻す
                return 0xff;
            }

            public void WritePort1c00(byte value) => _addressLatch = (byte)(value & 0x0f);

            public void GenerateSamples()
            {
                // 1フレーム分の音声を生成する処理を書く
                _registerWriteEntries.Clear();
                _frameBaseTick = _x1Clock.TotalTicks;
            }

            private readonly record struct RegisterWriteEntry(long Tick, byte Address, byte Value);
        }
    }
}
