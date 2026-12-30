using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>Mouse and keyboard, with gamepad sticks as a bonus.</summary>
    public sealed class DeviceInput : IPlayerIntentSource
    {
        private const float MouseScale = .09f;
        private const float StickScale = 150f;

        public PlayerIntent Read()
        {
            var intent = new PlayerIntent();
            if (_deaf && (_deaf = AnythingHeld())) return intent;
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            if (keys != null)
            {
                intent.Move = new Vector2(Axis(keys.aKey.isPressed, keys.dKey.isPressed), Axis(keys.sKey.isPressed, keys.wKey.isPressed));
                intent.Run = keys.leftShiftKey.isPressed;
                intent.Thrust = keys.fKey.wasPressedThisFrame;
                intent.Dodge = keys.spaceKey.wasPressedThisFrame;
                intent.Kick = keys.qKey.wasPressedThisFrame;
                intent.ToggleSword = keys.rKey.wasPressedThisFrame;
                intent.Whistle = keys.cKey.wasPressedThisFrame; // the thrust has the F
                intent.Bow = keys.tKey.wasPressedThisFrame;
                intent.Bag = keys.bKey.wasPressedThisFrame;
                intent.Talk = keys.eKey.wasPressedThisFrame;
                intent.HoldsTalk = keys.eKey.isPressed;
                intent.Skip = keys.spaceKey.wasPressedThisFrame;
                intent.Stoop = keys.leftCtrlKey.wasPressedThisFrame;
            }
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                intent.Look = mouse.delta.ReadValue() * (MouseScale * Saved.Mouse);
                intent.Grip = mouse.leftButton.isPressed;
                intent.Feint = mouse.rightButton.wasPressedThisFrame;
                intent.HoldsBack = mouse.rightButton.isPressed;
                intent.Thrust |= mouse.middleButton.wasPressedThisFrame;
                intent.Skip |= mouse.leftButton.wasPressedThisFrame;
            }
            if (pad != null)
            {
                intent.Move += pad.leftStick.ReadValue();
                intent.Look += pad.rightStick.ReadValue() * (StickScale * Time.unscaledDeltaTime);
                intent.Run |= pad.leftStickButton.isPressed || pad.leftTrigger.isPressed;
                intent.Grip |= pad.rightShoulder.isPressed;
                intent.Thrust |= pad.rightTrigger.wasPressedThisFrame;
                intent.Feint |= pad.leftShoulder.wasPressedThisFrame;
                intent.HoldsBack |= pad.leftShoulder.isPressed;
                intent.Dodge |= pad.buttonEast.wasPressedThisFrame;
                intent.Kick |= pad.rightStickButton.wasPressedThisFrame;
                intent.ToggleSword |= pad.buttonNorth.wasPressedThisFrame;
                intent.Whistle |= pad.dpad.up.wasPressedThisFrame;
                intent.Bow |= pad.dpad.right.wasPressedThisFrame;
                intent.Bag |= pad.dpad.left.wasPressedThisFrame;
                intent.Stoop |= pad.dpad.down.wasPressedThisFrame;
                intent.Talk |= pad.buttonWest.wasPressedThisFrame;
                intent.HoldsTalk |= pad.buttonWest.isPressed;
                intent.Skip |= pad.buttonSouth.wasPressedThisFrame;
            }
            intent.Move = Vector2.ClampMagnitude(intent.Move, 1f);
            return intent;
        }

        private static bool _deaf;

        /// <summary>The click or key that closed a menu is no cut and no dodge: nothing is heard until it is let go.</summary>
        public static void WaitForRelease() => _deaf = true;

        private static bool AnythingHeld()
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            return mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed) || pad != null && (pad.buttonSouth.isPressed || pad.buttonEast.isPressed)
                || keys != null && (keys.spaceKey.isPressed || keys.enterKey.isPressed || keys.escapeKey.isPressed);
        }

        private static float Axis(bool negative, bool positive) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
