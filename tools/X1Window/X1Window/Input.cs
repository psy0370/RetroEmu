using RetroEmu.Machine.X1;
using RetroEmu.Machine.X1.Hardware;

namespace X1Window
{
    public class Input : IX1Input
    {
        public bool IsKeyDown(X1Key key) => Keyboard.IsKeyDown(key);

        public X1JoystickButtons GetJoystickInput(int id) => Gamepad.GetGamepadState(id);
    }
}
