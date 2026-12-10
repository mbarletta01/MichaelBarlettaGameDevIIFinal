using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GarlicGame.Tests
{
    /// <summary>A pretend gamepad for play-mode tests. Buttons stay down until released, like a real thumb.</summary>
    public class FuzzPad
    {
        public Gamepad Device { get; }
        private GamepadState state;

        public FuzzPad() => Device = InputSystem.AddDevice<Gamepad>("FuzzPad");

        public void Remove() => InputSystem.RemoveDevice(Device);

        /// <summary>Face buttons, shoulders, d-pad. Triggers: SetTrigger.</summary>
        public void Set(GamepadButton button, bool down)
        {
            state = state.WithButton(button, down);
            Send();
        }

        public void SetTrigger(bool left, bool down)
        {
            if (left) state.leftTrigger = down ? 1f : 0f;
            else state.rightTrigger = down ? 1f : 0f;
            Send();
        }

        public void Stick(Vector2 direction)
        {
            state.leftStick = Vector2.ClampMagnitude(direction, 1f);
            Send();
        }

        public void ReleaseAll()
        {
            state = new GamepadState();
            Send();
        }

        private void Send() => InputSystem.QueueStateEvent(Device, state);
    }
}
