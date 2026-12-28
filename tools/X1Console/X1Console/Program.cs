using RetroEmu.Core.Z80;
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

            var bus = new X1Bus(biosPath);
            var cpu = new Z80Cpu(bus, bus)
            {
                FetchM1WaitStates = bus.GetM1WaitStates,
            };
            cpu.Reset();

            var logPath = Path.Combine(AppContext.BaseDirectory, "iohistory.log");
            using var writer = File.CreateText(logPath);
            bus.OnUnhandledIo = (p, d, v) => writer.WriteLine($"{cpu.State.PC:X4}:{p:X4}:{d}:{v:X2}");
            for (var i = 0; i <= 50000000; i++)
            {
                cpu.Tick();
            }
            writer.Flush();

            var text = System.Text.Encoding.ASCII.GetString([.. bus.TextVram]).Chunk(40).Take(25);
            foreach (var line in text)
            {
                Console.WriteLine(line);
            }
        }
    }
}
