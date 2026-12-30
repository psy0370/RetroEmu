namespace X1Console
{
    public static class Screen
    {
        public static void Render(ReadOnlySpan<byte> vram, ReadOnlySpan<byte> crtcRegister)
        {
            // ビットマップレンダリングをPNG保存していた時のサンプル

            // screen.Render();

            // using var bitmap = new SKBitmap(
            //     X1Screen.Width,
            //     X1Screen.Height * 2,
            //     SKColorType.Bgra8888,
            //     SKAlphaType.Opaque
            // );
            // var bitmapSpan = bitmap.GetPixelSpan();
            // for (var y = 0; y < X1Screen.Height; y++)
            // {
            //     var srcSpan = MemoryMarshal.AsBytes(screen.Buffer.Slice(y * X1Screen.Width, X1Screen.Width));
            //     srcSpan.CopyTo(bitmapSpan.Slice(y * 2 * bitmap.RowBytes, bitmap.RowBytes));
            //     srcSpan.CopyTo(bitmapSpan.Slice(((y * 2) + 1) * bitmap.RowBytes, bitmap.RowBytes));
            // }

            // var imagePath = Path.Combine(AppContext.BaseDirectory, "screenshot.png");
            // using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            // using var stream = File.Create(imagePath);
            // data.SaveTo(stream);

            Console.SetCursorPosition(0, 0);
            for (var row = 0; row < crtcRegister[6]; row++)
            {
                var line = vram.Slice(row * crtcRegister[1], crtcRegister[1]);
                foreach (var chr in line)
                {
                    Console.Write(chr is >= 0x20 and < 0x7f ? (char)chr : ' ');
                }
                Console.WriteLine();
            }
        }
    }
}
