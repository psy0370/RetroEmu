namespace RetroEmu
{
    namespace Core.Abstraction.Interface
    {
        public interface ICpu
        {
            /// <summary>
            /// CPUをリセットします。
            /// </summary>
            void Reset();

            /// <summary>
            /// CPUの状態を1クロック進めます。
            /// </summary>
            void Tick();
        }
    }
}
