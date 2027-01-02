using RetroEmu.Machine.X1.Hardware;

namespace RetroEmu
{
    namespace Machine.X1
    {
        public interface IX1Input
        {
            bool IsKeyDown(X1Key key);

            X1JoystickButtons GetJoystickInput(int id);
        }
    }
}
