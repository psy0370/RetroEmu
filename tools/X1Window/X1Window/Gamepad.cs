using RetroEmu.Machine.X1.Hardware;
using SDL3;

namespace X1Window
{
    public class Gamepad
    {
        private const short StickDeadzone = 8000;

        private static readonly nint[] Handles = new nint[2];

        public static void HandleEvent(ref SDL.Event e)
        {
            if (e.Type == (uint)SDL.EventType.GamepadAdded)
            {
                var instanceId = e.GDevice.Which;
                for (var i = 0; i < Handles.Length; i++)
                {
                    if (Handles[i] == nint.Zero)
                    {
                        var gamepad = SDL.OpenGamepad(instanceId);
                        if (gamepad != nint.Zero)
                        {
                            Handles[i] = gamepad;
                            break;
                        }
                    }
                }
            }
            else if (e.Type == (uint)SDL.EventType.GamepadRemoved)
            {
                var instanceId = e.GDevice.Which;
                for (var i = 0; i < Handles.Length; i++)
                {
                    if (Handles[i] != nint.Zero && SDL.GetGamepadID(Handles[i]) == instanceId)
                    {
                        SDL.CloseGamepad(Handles[i]);
                        Handles[i] = nint.Zero;
                        break;
                    }
                }
            }
        }

        public static void ReleaseGamepad()
        {
            for (var i = 0; i < Handles.Length; i++)
            {
                if (Handles[i] != nint.Zero)
                {
                    SDL.CloseGamepad(Handles[i]);
                    Handles[i] = nint.Zero;
                }
            }
        }

        public static X1JoystickButtons GetGamepadState(int id)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(id, 0, nameof(id));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(id, 1, nameof(id));

            var state = X1JoystickButtons.None;

            var handle = Handles[id];
            if (handle != nint.Zero)
            {
                var stickX = SDL.GetGamepadAxis(handle, SDL.GamepadAxis.LeftX);
                var stickY = SDL.GetGamepadAxis(handle, SDL.GamepadAxis.LeftY);
                if (SDL.GetGamepadButton(handle, SDL.GamepadButton.DPadUp) || stickY < -StickDeadzone)
                {
                    state |= X1JoystickButtons.Up;
                }
                if (SDL.GetGamepadButton(handle, SDL.GamepadButton.DPadDown) || stickY > StickDeadzone)
                {
                    state |= X1JoystickButtons.Down;
                }
                if (SDL.GetGamepadButton(handle, SDL.GamepadButton.DPadLeft) || stickX < -StickDeadzone)
                {
                    state |= X1JoystickButtons.Left;
                }
                if (SDL.GetGamepadButton(handle, SDL.GamepadButton.DPadRight) || stickX > StickDeadzone)
                {
                    state |= X1JoystickButtons.Right;
                }
                if (SDL.GetGamepadButton(handle, SDL.GamepadButton.South) ||
                    SDL.GetGamepadButton(handle, SDL.GamepadButton.West))
                {
                    state |= X1JoystickButtons.Button1;
                }
                if (SDL.GetGamepadButton(handle, SDL.GamepadButton.East) ||
                    SDL.GetGamepadButton(handle, SDL.GamepadButton.North))
                {
                    state |= X1JoystickButtons.Button2;
                }
            }

            return state;
        }
    }
}
