using System.Runtime.InteropServices;
using RetroEmu.Core.Abstraction.Interface;
using RetroEmu.Machine.X1.Chip;
using RetroEmu.Machine.X1.Hardware;

namespace RetroEmu
{
    namespace Machine.X1
    {
        internal class X1Bus : IMemoryBus, IIoBus
        {
            public event Action<ushort, char, byte?>? OnUnhandledIo;

            private static readonly GramPlane[] DualWritePlanes =
            [
                GramPlane.Blue | GramPlane.Red | GramPlane.Green,
                GramPlane.Red | GramPlane.Green,
                GramPlane.Blue | GramPlane.Green,
                GramPlane.Blue | GramPlane.Red,
            ];

            private readonly byte[] _memory = new byte[ushort.MaxValue + 1];

            private readonly Func<ushort, byte>[] _ioRead = new Func<ushort, byte>[ushort.MaxValue + 1];

            private readonly Action<ushort, byte>[] _ioWrite = new Action<ushort, byte>[ushort.MaxValue + 1];

            private readonly Dictionary<(ushort Port, char Direction), (int Count, byte? LastData)> _ioHistory = [];

            private readonly X1Rom _x1Rom;

            private readonly X1Palette _x1Palette;

            private readonly X1Pcg _x1Pcg;

            private readonly X1Text _x1Text;

            private readonly X1Gram _x1Gram;

            private readonly X1Fdd _x1Fdd;

            private readonly SubCpu80C49 _subCpu80c49;

            private readonly Ppi8255 _ppi8255;

            private readonly FdcMb8877 _fdcMb8877;

            private readonly CrtcHd46505SP _crtcHd46505SP;

            private readonly PsgAy38910 _psgAy38910;

            private bool _isIplSelected = true;

            private bool _isKanjiSelected;

            private byte _kanjiAddressHigh;

            private byte _kanjiAddressLow;

            private bool _gramDualAccess;

            internal X1Bus(
                X1Rom x1Rom,
                X1Palette x1Palette,
                X1Pcg x1Pcg,
                X1Text x1Text,
                X1Gram x1Gram,
                X1Fdd x1Fdd,
                SubCpu80C49 subCpu80c49,
                Ppi8255 ppi8255,
                FdcMb8877 fdcMb8877,
                CrtcHd46505SP crtcHd46505SP,
                PsgAy38910 psgAy38910
            )
            {
                _x1Rom = x1Rom;
                _x1Palette = x1Palette;
                _x1Pcg = x1Pcg;
                _x1Text = x1Text;
                _x1Gram = x1Gram;
                _x1Fdd = x1Fdd;
                _subCpu80c49 = subCpu80c49;
                _ppi8255 = ppi8255;
                _fdcMb8877 = fdcMb8877;
                _crtcHd46505SP = crtcHd46505SP;
                _psgAy38910 = psgAy38910;
                RegisterInternalIoProcess();

                _ppi8255.GramDualAccessEnabled += () => _gramDualAccess = true;
                _ppi8255.GetPossibleReceiveData = () => _subCpu80c49.PossibleReceiveData;
                _ppi8255.GetIplSelected = () => _isIplSelected;
            }

            /// <inheritdoc/>
            public byte ReadByte(ushort address) =>
                (_isIplSelected && address <= 0x7fff) ? _x1Rom.ReadIpl((ushort)(address & 0x0fff)) : _memory[address];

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

            private static (GramPlane Planes, ushort Offset) GetGramPlane(ushort port)
            {
                var mode = port >> 14;
                var planes = DualWritePlanes[mode];

                return (planes, (ushort)(port & 0x3fff));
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
                // 外部ROM・漢字ROM
                RegisterIoProcess(
                    0x0e80,
                    read: p =>
                    {
                        if (_isKanjiSelected)
                        {
                            if (_kanjiAddressHigh == 0x00)
                            {
                                var address = 0;
                                if (_kanjiAddressLow <= 0x28)
                                {
                                    address = 0x0100 + ((_kanjiAddressLow - 0x21) * 0x0600);
                                }
                                else
                                {
                                    address = 0x4000 + ((_kanjiAddressLow - 0x30) * 0x0600);
                                }
                                return (byte)((address & 0xffff) >> 8);
                            }
                            return _x1Rom.ReadKanji((ushort)((_kanjiAddressHigh << 8) | _kanjiAddressLow));
                        }
                        return 0xff;
                    },
                    write: (p, v) => _kanjiAddressLow = v
                );
                RegisterIoProcess(
                    0x0e81,
                    read: p =>
                    {
                        if (_isKanjiSelected)
                        {
                            if (_kanjiAddressHigh == 0x00)
                            {
                                return 0x00;
                            }
                            var glyph = _x1Rom.ReadKanji(
                                (ushort)((_kanjiAddressHigh << 8) | _kanjiAddressLow),
                                isRight: true
                            );
                            _kanjiAddressLow++;
                            return glyph;
                        }
                        return 0xff;
                    },
                    write: (p, v) => _kanjiAddressHigh = v
                );
                RegisterIoProcess(0x0e82, write: (p, v) => _isKanjiSelected = (v & 0x01) != 0);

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
                RegisterIoProcess(0x0ffc, write: (p, v) => _x1Fdd.WritePort0ffc(v));

                // Palette
                RegisterIoProcess(0x1000, 0x10ff, write: (p, v) => _x1Palette.Write(GraphicPalette.Blue, v));
                RegisterIoProcess(0x1100, 0x11ff, write: (p, v) => _x1Palette.Write(GraphicPalette.Red, v));
                RegisterIoProcess(0x1200, 0x12ff, write: (p, v) => _x1Palette.Write(GraphicPalette.Green, v));
                RegisterIoProcess(0x1300, 0x13ff, write: (p, v) => _x1Palette.WritePriority(v));

                // CGROM
                RegisterIoProcess(0x1400, 0x14ff, read: p => _x1Pcg.Read(p));
                RegisterIoProcess(0x1500, 0x17ff, p => _x1Pcg.Read(p), (p, v) => _x1Pcg.Write(p, v));

                // CRTC
                for (var port = 0x1800; port <= 0x18ff; port += 0x10)
                {
                    RegisterIoProcess(
                        (ushort)port,
                        write: (p, v) => _crtcHd46505SP.WritePort1800(v)
                    );
                    RegisterIoProcess(
                        (ushort)(port + 1),
                        read: p => _crtcHd46505SP.ReadPort1801(),
                        write: (p, v) => _crtcHd46505SP.WritePort1801(v)
                    );
                }

                // Sub CPU
                RegisterIoProcess(
                    0x1900,
                    0x19ff,
                    p => _subCpu80c49.ReadPort1900(),
                    (p, v) => _subCpu80c49.WritePort1900(v)
                );

                // PPI
                for (var port = 0x1a00; port <= 0x1aff; port += 4)
                {
                    RegisterIoProcess(
                        (ushort)port,
                        read: p => _ppi8255.ReadPort1a00(),
                        write: (p, v) => _ppi8255.WritePort1a00(v)
                    );
                    RegisterIoProcess((ushort)(port + 1), read: p => _ppi8255.ReadPort1a01());
                    RegisterIoProcess(
                        (ushort)(port + 2),
                        read: p => _ppi8255.ReadPort1a02(),
                        write: (p, v) => _ppi8255.WritePort1a02(v)
                    );
                    RegisterIoProcess((ushort)(port + 3), write: (p, v) => _ppi8255.WritePort1a03(v));
                }

                // PSG
                RegisterIoProcess(
                    0x1b00,
                    0x1bff,
                    p => _psgAy38910.ReadPort1b00(),
                    (p, v) => _psgAy38910.WritePort1b00(v)
                );
                RegisterIoProcess(0x1c00, 0x1cff, write: (p, v) => _psgAy38910.WritePort1c00(v));

                // IPL Rom
                RegisterIoProcess(0x1d00, 0x1dff, write: (p, v) => _isIplSelected = true);
                RegisterIoProcess(
                    0x1e00,
                    0x1eff,
                    p =>
                    {
                        _isIplSelected = false;
                        return 0xff;
                    },
                    (p, v) => _isIplSelected = false
                );

                // Text
                RegisterIoProcess(
                    0x2000,
                    0x2fff,
                    p => _x1Text.ReadAttribute(p),
                    (p, v) => _x1Text.WriteAttribute(p, v)
                );
                RegisterIoProcess(
                    0x3000,
                    0x3fff,
                    p => _x1Text.ReadText(p),
                    (p, v) => _x1Text.WriteText(p, v)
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
