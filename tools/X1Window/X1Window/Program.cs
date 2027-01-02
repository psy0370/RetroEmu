using System.Diagnostics;
using System.Runtime.InteropServices;
using RetroEmu.Machine.X1;
using SDL3;

namespace X1Window
{
    public class Program
    {
        private const int WindowWidth = 1280;

        private const int WindowHeight = 800;

        private const int ScreenWidth = 640;

        private const int ScreenHeight = 200;

        private const int SampleRate = 44100; // TODO：環境設定UIを追加したら、X1machineに渡して共通化を図る

        private static bool _initialized;

        private static nint _window;

        private static nint _renderer;

        private static nint _texture;

        private static nint _audio;

        public static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Debug.WriteLine("BIOS の ROM パスを指定してください。");
                return;
            }

            var biosPath = args[0];
            Debug.WriteLine($"BIOS のパス: {biosPath}");

            var imagePath = new List<string>();
            if (args.Length > 1)
            {
                for (var i = 0; i < args.Length - 1 && i < 4; i++)
                {
                    imagePath.Add(args[i + 1]);
                    Debug.WriteLine($"ドライブ{i}のディスク: {imagePath[i]}");
                }
            }

            try
            {
                if (!InitializeWindow())
                {
                    return;
                }

                Emulation(biosPath, imagePath);
            }
            finally
            {
                Gamepad.ReleaseGamepad();
                if (_audio != nint.Zero)
                {
                    SDL.DestroyAudioStream(_audio);
                }
                if (_texture != nint.Zero)
                {
                    SDL.DestroyTexture(_texture);
                }
                if (_renderer != nint.Zero)
                {
                    SDL.DestroyRenderer(_renderer);
                }
                if (_window != nint.Zero)
                {
                    SDL.DestroyWindow(_window);
                }
                if (_initialized)
                {
                    SDL.Quit();
                }
            }
        }

        private static bool InitializeWindow()
        {
            if (!SDL.Init(SDL.InitFlags.Video | SDL.InitFlags.Audio | SDL.InitFlags.Gamepad))
            {
                Debug.WriteLine($"SDL.Init失敗: {SDL.GetError()}");
                return false;
            }
            _initialized = true;

            if (!SDL.CreateWindowAndRenderer(
                "X1 Window",
                WindowWidth,
                WindowHeight,
                SDL.WindowFlags.Resizable,
                out _window,
                out _renderer))
            {
                Debug.WriteLine($"SDL.CreateWindowAndRenderer失敗: {SDL.GetError()}");
                SDL.Quit();
                return false;
            }
            SDL.SetDefaultTextureScaleMode(_renderer, SDL.ScaleMode.Nearest);
            var aspect = (float)WindowWidth / WindowHeight;
            SDL.SetWindowAspectRatio(_window, aspect, aspect);

            _texture = SDL.CreateTexture(
                _renderer,
                SDL.PixelFormat.ARGB8888,
                SDL.TextureAccess.Streaming,
                ScreenWidth,
                ScreenHeight
            );

            var spec = new SDL.AudioSpec
            {
                Format = SDL.AudioFormat.AudioS16LE,
                Channels = 1,
                Freq = SampleRate,
            };
            _audio = SDL.OpenAudioDeviceStream(SDL.AudioDeviceDefaultPlayback, in spec, null, nint.Zero);
            if (_audio == nint.Zero)
            {
                throw new InvalidOperationException($"音声デバイスを開けません。{SDL.GetError()}");
            }
            Push(new short[SampleRate / 60]);
            SDL.ResumeAudioStreamDevice(_audio);

            return true;
        }

        private static void Emulation(string biosPath, List<string> imagePath)
        {
            X1Machine? machine;
            try
            {
                machine = new X1Machine(biosPath, imagePath, new Input());
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"{ex.Message}\n{ex.StackTrace}");
                return;
            }

            var logPath = Path.Combine(AppContext.BaseDirectory, "iohistory.log");
            using var writer = File.CreateText(logPath);
            writer.AutoFlush = true;
            machine.OnUnhandledIo += t => writer.WriteLine(t);

            var pitch = ScreenWidth * sizeof(uint);
            MemoryMarshal.TryGetArray(machine.RenderringBuffer, out var segment);
            var bufferHandle = GCHandle.Alloc(segment.Array, GCHandleType.Pinned);
            var pixelsPtr = bufferHandle.AddrOfPinnedObject();

            var fpsTimestamp = Stopwatch.GetTimestamp();
            var fpsFrames = 0;

            var running = true;
            while (running)
            {
                while (SDL.PollEvent(out var e))
                {
                    Gamepad.HandleEvent(ref e);
                    if ((SDL.EventType)e.Type == SDL.EventType.Quit)
                    {
                        running = false;
                    }
                }

                machine.Frame();
                machine.WaitForNextFrame();

                SDL.UpdateTexture(_texture, nint.Zero, pixelsPtr, pitch);

                SDL.RenderClear(_renderer);
                SDL.RenderTexture(_renderer, _texture, nint.Zero, nint.Zero);
                SDL.RenderPresent(_renderer);
                Push(machine.AudioBuffer.Span);

                fpsFrames++;
                var elapsed = Stopwatch.GetElapsedTime(fpsTimestamp).TotalSeconds;
                if (elapsed >= 1.0)
                {
                    SDL.SetWindowTitle(_window, $"X1 Window - {fpsFrames / elapsed:F2} fps");
                    fpsTimestamp = Stopwatch.GetTimestamp();
                    fpsFrames = 0;
                }
            }
        }

        private static void Push(ReadOnlySpan<short> samples)
        {
            var bytes = MemoryMarshal.AsBytes(samples);
            SDL.PutAudioStreamData(_audio, bytes, bytes.Length);
        }
    }
}
