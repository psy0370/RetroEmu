namespace RetroEmu
{
    namespace Core.Abstraction.Interface
    {
        public interface IMemoryBus
        {
            /// <summary>
            /// メモリ空間の指定したアドレスから1バイト読み取ります。
            /// </summary>
            /// <param name="address">値を読み取るアドレス</param>
            /// <returns>読み取った値</returns>
            byte ReadByte(ushort address);

            /// <summary>
            /// メモリ空間の指定したアドレスに1バイト書き込みます。
            /// </summary>
            /// <param name="address">値を書き込むアドレス</param>
            /// <param name="value">書き込む値</param>
            void WriteByte(ushort address, byte value);
        }
    }
}
