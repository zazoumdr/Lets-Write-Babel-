using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Babel
{
    /// <summary>
    /// Reads the keyboard and mouse through whichever input system the project uses:
    /// the Input System package (Unity 6 default) or the old Input Manager.
    /// Keys: WASD (ZQSD on AZERTY) or arrows to move, Shift to run, mouse to look, E to interact, Esc for the menu.
    /// While sitting at your desk, every letter you type is written into the book.
    /// </summary>
    public static class InputShim
    {
        /// <summary>True while a menu is open: the player stops moving and looking.</summary>
        public static bool UIOpen;

#if ENABLE_INPUT_SYSTEM
        public static Vector2 Move()
        {
            // The Input System reads key positions: on an AZERTY keyboard, ZQSD works as WASD.
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        public static Vector2 Look()
        {
            var m = Mouse.current;
            return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f;
        }

        public static bool Sprint() { var k = Keyboard.current; return k != null && k.leftShiftKey.isPressed; }
        public static bool InteractPressed() { var k = Keyboard.current; return k != null && k.eKey.wasPressedThisFrame; }
        public static bool InteractHeld() { var k = Keyboard.current; return k != null && k.eKey.isPressed; }
        public static bool EscapePressed() { var k = Keyboard.current; return k != null && k.escapeKey.wasPressedThisFrame; }
        public static bool ClickPressed() { var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame; }

        static readonly System.Text.StringBuilder typed = new System.Text.StringBuilder();
        static Keyboard listening;
        static int typedFrame = -1;
        static string typedThisFrame = "";

        /// <summary>The characters typed on the keyboard this frame (letters, space, punctuation).</summary>
        public static string TypedText()
        {
            var k = Keyboard.current;
            if (k != listening)
            {
                if (listening != null) listening.onTextInput -= OnText;
                listening = k;
                if (k != null) k.onTextInput += OnText;
            }
            if (typedFrame != Time.frameCount)
            {
                typedFrame = Time.frameCount;
                typedThisFrame = typed.ToString();
                typed.Length = 0;
            }
            return typedThisFrame;
        }

        static void OnText(char c) { typed.Append(c); }
#else
        public static Vector2 Move()
        {
            // WASD and ZQSD (AZERTY) both work: the old Input Manager reads key labels, not positions.
            float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        public static Vector2 Look() { return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")); }
        public static bool Sprint() { return Input.GetKey(KeyCode.LeftShift); }
        public static bool InteractPressed() { return Input.GetKeyDown(KeyCode.E); }
        public static bool InteractHeld() { return Input.GetKey(KeyCode.E); }
        public static bool EscapePressed() { return Input.GetKeyDown(KeyCode.Escape); }
        public static bool ClickPressed() { return Input.GetMouseButtonDown(0); }

        /// <summary>The characters typed on the keyboard this frame (letters, space, punctuation).</summary>
        public static string TypedText() { return Input.inputString; }
#endif
    }
}
