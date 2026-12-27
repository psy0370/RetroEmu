using System.Diagnostics;
using RetroEmu.Core.Z80;

namespace Zexall
{
    public class Program
    {
        private const ushort ComLoadAddress = 0x0100;

        public static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("ZEXDOC/ZEXALL のパスを指定してください。");
                return;
            }

            var zexComPath = args[0];
            Console.WriteLine($"ZEXDOC/ZEXALL のパス: {args[0]}\n");

            try
            {
                var bus = new Bus(ComLoadAddress, zexComPath);
                bus.WriteByte(0x0005, 0xc9); // BDOSの呼び出しを戻す
                bus.WriteByte(0x0006, 0x00); // SPの値
                bus.WriteByte(0x0007, 0xfe);

                var cpu = new Z80Cpu(bus, bus);
                cpu.Reset();
                cpu.State.PC = 0x0100;

                var tickCount = 0L;
                var maxTickCount = 100000000000L;
                var isCompleteAtZero = false;
                var sw = Stopwatch.StartNew();

                while (tickCount <= maxTickCount)
                {
                    if (cpu.State.MachineCycle == MachineCycleKind.OpCodeFetch && cpu.State.ElapsedTStates == 0)
                    {
                        if (cpu.State.PC == 0x0000)
                        {
                            isCompleteAtZero = true;
                            break;
                        }
                        if (cpu.State.PC == 0x0005)
                        {
                            if (cpu.State.C == 0x02)
                            {
                                Console.Write((char)cpu.State.E);
                            }
                            else if (cpu.State.C == 0x09)
                            {
                                var addr = cpu.State.DE;
                                while (bus.ReadByte(addr++) is not (byte)'$' and var c)
                                {
                                    Console.Write((char)c);
                                }
                            }
                            else
                            {
                                Console.WriteLine($"未対応のBDOS呼び出し C=0x{cpu.State.C:X2}");
                            }
                        }
                    }

                    cpu.Tick();
                    tickCount++;
                }

                sw.Stop();
                Console.WriteLine($"0000番地で終了したか： {(isCompleteAtZero ? "はい" : "いいえ")}");
                Console.WriteLine($"実行 Tick 回数      ： {tickCount} 回");
                Console.WriteLine(
                    $"経過時間            ： {sw.Elapsed:hh\\:mm\\:ss\\.fff} ({sw.Elapsed.TotalMilliseconds:F3} ms)"
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }
        }
    }
}
