namespace RetroEmu
{
    namespace Core.Z80
    {
        public partial class Z80Cpu
        {
            private void HandleUnimplementedOpcode(byte opcode)
            {
                throw new NotSupportedException($"未対応のオペコード 0x{opcode:X2}");
            }
        }
    }
}
