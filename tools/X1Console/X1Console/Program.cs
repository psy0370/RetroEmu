using RetroEmu.Machine.X1;

namespace X1Console
{
    public class Program
    {
        public static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("BIOS の ROM パスを指定してください。");
                return;
            }

            var biosPath = args[0];
            Console.WriteLine($"BIOS のパス: {biosPath}\n");

            var imagePath = new List<string>();
            if (args.Length > 1)
            {
                for (var i = 0; i < args.Length - 1 && i < 4; i++)
                {
                    imagePath.Add(args[i + 1]);
                    Console.WriteLine($"ドライブ{i}のディスク: {imagePath[i]}\n");
                }
            }

            X1Machine? machine;
            try
            {
                machine = new X1Machine(biosPath, imagePath, Input.IsKeyDown);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{ex.Message}\n{ex.StackTrace}");
                return;
            }

            using var tokenSource = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true; // プロセス即死を防いで finally のカーソル復帰を通す
                tokenSource.Cancel();
            };

            var logPath = Path.Combine(AppContext.BaseDirectory, "iohistory.log");
            using var writer = File.CreateText(logPath);
            writer.AutoFlush = true;
            machine.OnUnhandledIo += t => writer.WriteLine(t);

            var loopTask = Task.Run(() => EmulationLoop(machine, tokenSource.Token));

            while (!tokenSource.IsCancellationRequested)
            {
                try
                {
                    if (Console.KeyAvailable)
                    {
                        var key = Console.ReadKey(intercept: true);
                        if (key.Key == ConsoleKey.Escape)
                        {
                            tokenSource.Cancel();
                            break;
                        }
                    }
                }
                catch (InvalidOperationException)
                {
                    break;
                }

                Thread.Sleep(50);
            }

            loopTask.Wait();
        }

        private static void EmulationLoop(X1Machine machine, CancellationToken token)
        {
            Console.Write("\x1b[?1049h\x1b[?25l\x1b[2J\x1b[H");

            try
            {
                while (!token.IsCancellationRequested)
                {
                    machine.Frame();
                    machine.WaitForNextFrame();
                    Screen.Render(machine.TextVram.Span, machine.CrtcRegister.Span);
                }
            }
            finally
            {
                Console.Write("\x1b[0m\x1b[?25h\x1b[?1049l");
            }
        }
    }
}
