namespace RetroEmu
{
    namespace Machine.X1.Hardware
    {
        [Flags]
        public enum X1JoystickButtons
        {
            None = 0,
            Up = 0x01,
            Down = 0x02,
            Left = 0x04,
            Right = 0x08,
            Button1 = 0x20,
            Button2 = 0x40,
        }

        internal class X1Joystick
        {
            private static readonly (X1JoystickButtons Button, byte Mask)[] ButtonMap =
            {
                (X1JoystickButtons.Up, 0x01),
                (X1JoystickButtons.Down, 0x02),
                (X1JoystickButtons.Left, 0x04),
                (X1JoystickButtons.Right, 0x08),
                (X1JoystickButtons.Button1, 0x20),
                (X1JoystickButtons.Button2, 0x40),
            };

            private readonly IX1Input _input;

            internal X1Joystick(IX1Input input)
            {
                _input = input;
            }

            public byte GetJoystickInput(int joystickId)
            {
                var state = _input.GetJoystickInput(joystickId);
                var data = 0xff;
                foreach (var (button, mask) in ButtonMap)
                {
                    if (state.HasFlag(button))
                    {
                        data &= ~mask;
                    }
                }
                return (byte)data;
            }
        }
    }
}
