using System.Runtime.InteropServices;
using RetroEmu.Core.Z80;
using RetroEmu.Machine.X1;
using SkiaSharp;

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
            var screen = new X1Screen(bus.TextAttribute, bus.TextVram, bus.Cgrom);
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

            screen.Render();

            using var bitmap = new SKBitmap(
                X1Screen.Width,
                X1Screen.Height * 2,
                SKColorType.Bgra8888,
                SKAlphaType.Opaque
            );
            var bitmapSpan = bitmap.GetPixelSpan();
            for (var y = 0; y < X1Screen.Height; y++)
            {
                var srcSpan = MemoryMarshal.AsBytes(screen.Buffer.Slice(y * X1Screen.Width, X1Screen.Width));
                srcSpan.CopyTo(bitmapSpan.Slice(y * 2 * bitmap.RowBytes, bitmap.RowBytes));
                srcSpan.CopyTo(bitmapSpan.Slice(((y * 2) + 1) * bitmap.RowBytes, bitmap.RowBytes));
            }

            var imagePath = Path.Combine(AppContext.BaseDirectory, "screenshot.png");
            using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            using var stream = File.Create(imagePath);
            data.SaveTo(stream);
        }
    }
}
