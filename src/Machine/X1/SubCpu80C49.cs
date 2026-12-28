namespace RetroEmu
{
    namespace Machine.X1
    {
        public class SubCpu80C49
        {
            private readonly Queue<byte> _inQueue = [];
            private readonly Queue<byte> _outQueue = [];

            public void WritePort1900(byte val)
            {
                _inQueue.Enqueue(val);
                ProcessCommands();
            }

            public byte ReadPort1900()
            {
                if (_outQueue.TryDequeue(out var value))
                {
                    return value;
                }
                return 0xff;
            }

            public byte ReadPort1a01() => (byte)(_outQueue.Count > 0 ? 0x00 : 0x20);

            private void ProcessCommands()
            {
                while (_inQueue.Count > 0)
                {
                    var cmd = _inQueue.Peek();
                    _inQueue.Dequeue();

                    switch (cmd)
                    {
                        case 0xe6:
                            QueueKeyData();
                            break;

                        case 0xe8:
                            _outQueue.Enqueue(0x04);
                            break;

                        case 0xeb:
                            QueueCassettSensor();
                            break;

                        default:
                            Console.WriteLine($"Unknown SubCPU cmd: 0x{cmd:X2}");
                            break;
                    }
                }
            }

            private void QueueKeyData()
            {
                // ファンクション部のデータ（入力ありで0、なしで1）
                // D7 D6 D5 D4 D3 D2 D1 D0
                //  T  P  R  G  L  K  S  C
                // T テンキー部の入力
                // P キー入力
                // R リピート機能の有無
                // G [GRPH] キーの入力
                // L [CAPS LOCK] キーの入力
                // K [カナ] キーの入力
                // S [SHIFT] キーの入力
                // C [CTRL] キーの入力
                var function = 0xff; // ファンクション部
                var ascii = 0x00; // ASCII コード

                _outQueue.Enqueue((byte)function);
                _outQueue.Enqueue((byte)ascii);
            }

            private void QueueCassettSensor()
            {
                // カセットセンスデータ
                // D7 D6 D5 D4 D3 D2 D1 D0
                //                 │  │  └ 0: テープ停止中
                //                 │  │    1: テープ回転中
                //                 │  └─── 0: テープがセットされていない
                //                 │       1: テープがセットされている
                //                 └────── 0: 録音防止用のツメを折っていない
                //                         1: 録音防止用のツメを折ってある
                var cassettSensor = 0x00;

                _outQueue.Enqueue((byte)cassettSensor);
            }
        }
    }
}
