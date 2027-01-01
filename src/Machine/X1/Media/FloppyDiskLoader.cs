namespace RetroEmu
{
    namespace Machine.X1.Media
    {
        internal static class FloppyDiskLoader
        {
            public static IFloppyDisk Load(string path) => Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".2d" => new FloppyDisk2D(path),
                ".d88" or ".d77" => new FloppyDiskD88(path),
                _ => throw new NotSupportedException($"対応していない形式のファイルです。\n{path}"),
            };
        }
    }
}
