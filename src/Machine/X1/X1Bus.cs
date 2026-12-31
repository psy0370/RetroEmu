using System.Runtime.InteropServices;
using System.Security.Cryptography;
using RetroEmu.Core.Abstraction.Interface;
using RetroEmu.Machine.X1.Chip;
using RetroEmu.Machine.X1.Hardware;

namespace RetroEmu
{
    namespace Machine.X1
    {
        public class X1Bus : IMemoryBus, IIoBus
        {
            public event Action<ushort, char, byte?>? OnUnhandledIo;

            public ReadOnlyMemory<byte> CrtcRegister => _crtcHd46505SP.R;

            public ReadOnlyMemory<byte> Cgrom => _cgrom;

            private const string IplRomName = "IPLROM.X1";

            private const string IplRomHash = "e6295a523008688421991b651ab61de392b28c67bec9efbf040b0004e4b70a2a";

            private const string FontRomName = "CGROM.X1";

            private const string FontRomHash = "2ce875255d64002589831e68825fbb36b7827be538dd030ffabb907b3c07610b";

            private static readonly GramPlane[] DualWritePlanes =
            [
                GramPlane.Blue | GramPlane.Red | GramPlane.Green,
                GramPlane.Red | GramPlane.Green,
                GramPlane.Blue | GramPlane.Green,
                GramPlane.Blue | GramPlane.Red,
            ];

            private readonly byte[] _ipl = new byte[4096];

            private readonly byte[] _cgrom = new byte[2048];

            private readonly byte[] _memory = new byte[ushort.MaxValue + 1];

            private readonly Func<ushort, byte>[] _ioRead = new Func<ushort, byte>[ushort.MaxValue + 1];

            private readonly Action<ushort, byte>[] _ioWrite = new Action<ushort, byte>[ushort.MaxValue + 1];

            private readonly Dictionary<(ushort Port, char Direction), (int Count, byte? LastData)> _ioHistory = [];

            private readonly X1Palette _x1Palette;

            private readonly X1Text _x1Text;

            private readonly X1Gram _x1Gram;

            private readonly SubCpu80C49 _subCpu80c49;

            private readonly Ppi8255 _ppi8255;

            private readonly FdcMb8877 _fdcMb8877;

            private readonly CrtcHd46505SP _crtcHd46505SP;

            private bool _isIplSelected = true;

            private bool _gramDualAccess;

            public X1Bus(
                string romPath,
                X1Palette x1Palette,
                X1Text x1Text,
                X1Gram x1Gram,
                SubCpu80C49 subCpu80c49,
                Ppi8255 ppi8255,
                FdcMb8877 fdcMb8877,
                CrtcHd46505SP crtcHd46505SP
            )
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(romPath);

                var iplPath = Path.Combine(romPath, IplRomName);
                var fontPath = Path.Combine(romPath, FontRomName);

                LoadRomFile(_ipl, iplPath, IplRomHash);
                LoadRomFile(_cgrom, fontPath, FontRomHash);

                _x1Palette = x1Palette;
                _x1Text = x1Text;
                _x1Gram = x1Gram;
                _subCpu80c49 = subCpu80c49;
                _ppi8255 = ppi8255;
                _fdcMb8877 = fdcMb8877;
                _crtcHd46505SP = crtcHd46505SP;
                RegisterInternalIoProcess();

                _ppi8255.GramDualAccessEnabled += () => _gramDualAccess = true;
                _ppi8255.GetPossibleReceiveData = () => _subCpu80c49.PossibleReceiveData;
                _ppi8255.GetIplSelected = () => _isIplSelected;
                _ppi8255.GetCrtcRegister = () => _crtcHd46505SP.R.Span;
            }

            /// <inheritdoc/>
            public byte ReadByte(ushort address) =>
                (_isIplSelected && address <= 0x7fff) ? _ipl[address & 0x0fff] : _memory[address];

            /// <inheritdoc/>
            public void WriteByte(ushort address, byte value) => _memory[address] = value;

            /// <inheritdoc/>
            public byte ReadIo(ushort port)
            {
                _gramDualAccess = false;

                if (_ioRead[port] is null)
                {
                    AddIoHistory(port, 'r', null);
                    return 0xff;
                }
                return _ioRead[port].Invoke(port);
            }

            /// <inheritdoc/>
            public void WriteIo(ushort port, byte value)
            {
                if (_gramDualAccess)
                {
                    var (planes, offset) = GetGramPlane(port);
                    _x1Gram.Write(planes, offset, value);
                    return;
                }

                if (_ioWrite[port] is null)
                {
                    AddIoHistory(port, 'w', value);
                    return;
                }
                _ioWrite[port].Invoke(port, value);
            }

            private static (GramPlane Planes, ushort Offset) GetGramPlane(ushort port)
            {
                var mode = port >> 14;
                var planes = DualWritePlanes[mode];

                return (planes, (ushort)(port & 0x3fff));
            }

            /// <summary>
            /// IPL選択時にM1サイクルに挿入するウェイトを供給します。
            /// </summary>
            /// <returns>IPL選択時に1、それ以外で0</returns>
            public int GetM1WaitStates() => _isIplSelected ? 1 : 0;

            /// <summary>
            /// ポート番号の入出力処理を登録します。
            /// </summary>
            /// <param name="startPort">開始ポート番号</param>
            /// <param name="endPort">終了ポート番号</param>
            /// <param name="read">登録する入力処理</param>
            /// <param name="write">登録する出力処理</param>
            public void RegisterIoProcess(
                ushort startPort,
                ushort? endPort = null,
                Func<ushort, byte>? read = null,
                Action<ushort, byte>? write = null
            )
            {
                for (int port = startPort; port <= (endPort ?? startPort); port++)
                {
                    if (read is not null)
                    {
                        _ioRead[port] = read;
                    }
                    if (write is not null)
                    {
                        _ioWrite[port] = write;
                    }
                }
            }

            private static void LoadRomFile(byte[] buffer, string romFilePath, string hash)
            {
                var fileInfo = new FileInfo(romFilePath);

                if (!fileInfo.Exists)
                {
                    throw new InvalidDataException($"ファイルが見つかりません。\n{romFilePath}");
                }
                if (fileInfo.Length != buffer.Length)
                {
                    throw new InvalidDataException($"ファイルサイズが異なります。\n{romFilePath}");
                }

                using var stream = fileInfo.OpenRead();
                stream.ReadExactly(buffer);

                var actualHash = Convert.ToHexString(SHA256.HashData(buffer));
                if (!string.Equals(actualHash, hash, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException(
                        $"ファイルのハッシュ値が異なります。\n{romFilePath}\n{hash} => {actualHash}"
                    );
                }
            }

            private void AddIoHistory(ushort port, char direction, byte? data)
            {
                ref var record = ref CollectionsMarshal.GetValueRefOrAddDefault(
                    _ioHistory,
                    (port, direction),
                    out var exists
                );

                if (exists)
                {
                    record.Count++;
                }
                else
                {
                    record.Count = 1;
                }

                record.LastData = data;

                OnUnhandledIo?.Invoke(port, direction, data);
            }

            private void RegisterInternalIoProcess()
            {
                // FDC
                RegisterIoProcess(
                    0x0ff8,
                    read: p => _fdcMb8877.ReadPort0ff8(),
                    write: (p, v) => _fdcMb8877.WritePort0ff8(v)
                );
                RegisterIoProcess(
                    0x0ff9,
                    read: p => _fdcMb8877.ReadPort0ff9(),
                    write: (p, v) => _fdcMb8877.WritePort0ff9(v)
                );
                RegisterIoProcess(
                    0x0ffa,
                    read: p => _fdcMb8877.ReadPort0ffa(),
                    write: (p, v) => _fdcMb8877.WritePort0ffa(v)
                );
                RegisterIoProcess(
                    0x0ffb,
                    read: p => _fdcMb8877.ReadPort0ffb(),
                    write: (p, v) => _fdcMb8877.WritePort0ffb(v)
                );
                RegisterIoProcess(0x0ffc, write: (p, v) => _fdcMb8877.WritePort0ffc(v));

                // Palette
                RegisterIoProcess(
                    0x1000,
                    0x10ff,
                    write: (p, v) => _x1Palette.Write(GraphicPalette.Blue, v)
                );
                RegisterIoProcess(
                    0x1100,
                    0x11ff,
                    write: (p, v) => _x1Palette.Write(GraphicPalette.Red, v)
                );
                RegisterIoProcess(
                    0x1200,
                    0x12ff,
                    write: (p, v) => _x1Palette.Write(GraphicPalette.Green, v)
                );

                // CRTC
                RegisterIoProcess(
                    0x1800,
                    write: (p, v) => _crtcHd46505SP.WritePort1800(v)
                );
                RegisterIoProcess(
                    0x1801,
                    read: p => _crtcHd46505SP.ReadPort1801(),
                    write: (p, v) => _crtcHd46505SP.WritePort1801(v)
                );

                // Sub CPU
                RegisterIoProcess(
                    0x1900,
                    read: p => _subCpu80c49.ReadPort1900(),
                    write: (p, v) => _subCpu80c49.WritePort1900(v)
                );

                // PPI
                RegisterIoProcess(
                    0x1a00,
                    read: p => _ppi8255.ReadPort1a00(),
                    write: (p, v) => _ppi8255.WritePort1a00(v)
                );
                RegisterIoProcess(0x1a01, read: p => _ppi8255.ReadPort1a01());
                RegisterIoProcess(
                    0x1a02,
                    read: p => _ppi8255.ReadPort1a02(),
                    write: (p, v) => _ppi8255.WritePort1a02(v)
                );
                RegisterIoProcess(0x1a03, write: (p, v) => _ppi8255.WritePort1a03(v));

                // IPL Rom
                RegisterIoProcess(0x1d00, 0x1dff, write: (p, v) => _isIplSelected = true);
                RegisterIoProcess(0x1e00, 0x1eff, write: (p, v) => _isIplSelected = false);

                // Text
                RegisterIoProcess(
                    0x2000,
                    0x2fff,
                    p => _x1Text.ReadAttribute((ushort)(p - 0x2000)),
                    (p, v) => _x1Text.WriteAttribute((ushort)(p - 0x2000), v)
                );
                RegisterIoProcess(
                    0x3000,
                    0x3fff,
                    p => _x1Text.ReadText((ushort)(p - 0x3000)),
                    (p, v) => _x1Text.WriteText((ushort)(p - 0x3000), v)
                );

                // Graphic
                RegisterIoProcess(
                    0x4000,
                    0x7fff,
                    p => _x1Gram.Read(GramPlane.Blue, (ushort)(p & 0x3fff)),
                    (p, v) => _x1Gram.Write(GramPlane.Blue, (ushort)(p & 0x3fff), v)
                );
                RegisterIoProcess(
                    0x8000,
                    0xbfff,
                    p => _x1Gram.Read(GramPlane.Red, (ushort)(p & 0x3fff)),
                    (p, v) => _x1Gram.Write(GramPlane.Red, (ushort)(p & 0x3fff), v)
                );
                RegisterIoProcess(
                    0xc000,
                    0xffff,
                    p => _x1Gram.Read(GramPlane.Green, (ushort)(p & 0x3fff)),
                    (p, v) => _x1Gram.Write(GramPlane.Green, (ushort)(p & 0x3fff), v)
                );
            }
        }
    }
}
