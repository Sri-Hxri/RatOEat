using UnityEngine;
using UnityEngine.InputSystem;

namespace RatOEat
{
    /// <summary>Thin wrapper over the Input System: mouse, keyboard and gamepad all work at once.</summary>
    public static class Controls
    {
        public enum Scheme { Mouse, Keys, Pad }
        public static Scheme Active = Scheme.Mouse;
        static Vector2 lastMouse;

        public static void Tick()
        {
            var m = Mouse.current;
            if (m != null)
            {
                var p = m.position.ReadValue();
                if ((p - lastMouse).sqrMagnitude > 9f || m.leftButton.wasPressedThisFrame) Active = Scheme.Mouse;
                lastMouse = p;
            }
            var k = Keyboard.current;
            if (k != null && KeyMove(k).sqrMagnitude > 0.01f) Active = Scheme.Keys;
            var g = Gamepad.current;
            if (g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.1f || g.rightStick.ReadValue().sqrMagnitude > 0.1f)) Active = Scheme.Pad;
        }

        static Vector2 KeyMove(Keyboard k)
        {
            Vector2 v = Vector2.zero;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
            return v;
        }

        public static Vector2 MouseScreen => Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f);

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (Keyboard.current != null) v += KeyMove(Keyboard.current);
                var g = Gamepad.current;
                if (g != null) { var s = g.leftStick.ReadValue(); if (s.sqrMagnitude > 0.04f) v += s; }
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 PadAim
        {
            get
            {
                var g = Gamepad.current;
                if (g == null) return Vector2.zero;
                var s = g.rightStick.ReadValue();
                return s.sqrMagnitude > 0.09f ? s : Vector2.zero;
            }
        }

        public static bool Dash =>
            (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.leftShiftKey.wasPressedThisFrame)) ||
            (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) ||
            (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.rightTrigger.wasPressedThisFrame));

        public static bool Pause =>
            (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame)) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        public static bool Confirm =>
            (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        public static bool Back =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

        public static bool Retry => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
    }
}
