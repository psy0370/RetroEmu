namespace RetroEmu
{
    namespace Core.Abstraction.Interface
    {
        public interface IIoBus
        {
            /// <summary>
            /// I/Oの指定したポート番号から1バイト読み取ります。
            /// </summary>
            /// <param name="port">値を読み取るポート番号</param>
            /// <returns>読み取った値</returns>
            byte ReadIo(ushort port);

            /// <summary>
            /// I/Oの指定したポート番号に1バイト書き込みます。
            /// </summary>
            /// <param name="port">値を書き込むポート番号</param>
            /// <param name="value">書き込む値</param>
            void WriteIo(ushort port, byte value);
        }
    }
}
