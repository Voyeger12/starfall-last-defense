using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Starfall
{
    /// <summary>Optional input source that replaces the keyboard (used by the automated test pilot).</summary>
    public interface IInputOverride
    {
        float Move { get; }
        float MoveY { get; }
        bool Fire { get; }
        bool DashPressed { get; }
        bool SurgePressed { get; }
    }

    public enum Bind { Left, Right, Fire, Dash, Surge, Pause, Up, Down }

    /// <summary>
    /// Gameplay input facade on top of the new Input System. Keyboard keys are rebindable;
    /// arrow keys and the gamepad always work as fixed secondary bindings.
    /// </summary>
    public static class GameInput
    {
        public static IInputOverride Override;

        public static readonly int[] DefaultKeys = { (int)Key.A, (int)Key.D, (int)Key.Space, (int)Key.LeftShift, (int)Key.E, (int)Key.Escape, (int)Key.W, (int)Key.S };
        public static readonly string[] BindNames = { "MOVE LEFT", "MOVE RIGHT", "MOVE UP", "MOVE DOWN", "FIRE", "DASH", "AEGIS SURGE", "PAUSE" };
        /// <summary>Order of the rows on the controls screen.</summary>
        public static readonly Bind[] BindOrder = { Bind.Left, Bind.Right, Bind.Up, Bind.Down, Bind.Fire, Bind.Dash, Bind.Surge, Bind.Pause };

        public static Key KeyFor(Bind b)
        {
            var keys = SaveSystem.Settings.keys;
            int i = (int)b;
            return keys != null && i < keys.Length ? (Key)keys[i] : (Key)DefaultKeys[i];
        }

        static KeyControl Ctrl(Keyboard kb, Bind b)
        {
            Key k = KeyFor(b);
            if (k == Key.None) return null;
            try { return kb[k]; }
            catch { return null; }
        }

        static bool Held(Keyboard kb, Bind b) { var c = Ctrl(kb, b); return c != null && c.isPressed; }
        static bool Pressed(Keyboard kb, Bind b) { var c = Ctrl(kb, b); return c != null && c.wasPressedThisFrame; }

        public static string KeyName(Bind b)
        {
            var kb = Keyboard.current;
            var k = KeyFor(b);
            if (kb != null)
            {
                try
                {
                    string n = kb[k].displayName;
                    if (!string.IsNullOrEmpty(n)) return n.ToUpperInvariant();
                }
                catch { }
            }
            return k.ToString().ToUpperInvariant();
        }

        public static float Move
        {
            get
            {
                if (Override != null) return Override.Move;
                float x = 0f;
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (Held(kb, Bind.Left) || kb.leftArrowKey.isPressed) x -= 1f;
                    if (Held(kb, Bind.Right) || kb.rightArrowKey.isPressed) x += 1f;
                }
                var gp = Gamepad.current;
                if (gp != null)
                {
                    float s = gp.leftStick.x.ReadValue();
                    if (Mathf.Abs(s) > 0.2f) x += s;
                    if (gp.dpad.left.isPressed) x -= 1f;
                    if (gp.dpad.right.isPressed) x += 1f;
                }
                return Mathf.Clamp(x, -1f, 1f);
            }
        }

        /// <summary>Vertical strafing inside the flight corridor (W/S, arrows, stick).</summary>
        public static float MoveY
        {
            get
            {
                if (Override != null) return Override.MoveY;
                float y = 0f;
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (Held(kb, Bind.Down) || kb.downArrowKey.isPressed) y -= 1f;
                    if (Held(kb, Bind.Up) || kb.upArrowKey.isPressed) y += 1f;
                }
                var gp = Gamepad.current;
                if (gp != null)
                {
                    float s = gp.leftStick.y.ReadValue();
                    if (Mathf.Abs(s) > 0.3f) y += s;
                    if (gp.dpad.down.isPressed) y -= 1f;
                    if (gp.dpad.up.isPressed) y += 1f;
                }
                return Mathf.Clamp(y, -1f, 1f);
            }
        }

        public static bool Fire
        {
            get
            {
                if (Override != null) return Override.Fire;
                if (SaveSystem.Settings.autoFire) return true;
                var kb = Keyboard.current;
                var gp = Gamepad.current;
                return (kb != null && Held(kb, Bind.Fire)) || (gp != null && (gp.buttonSouth.isPressed || gp.rightTrigger.isPressed));
            }
        }

        public static bool DashPressed
        {
            get
            {
                if (Override != null) return Override.DashPressed;
                var kb = Keyboard.current;
                var gp = Gamepad.current;
                return (kb != null && (Pressed(kb, Bind.Dash) || kb.rightShiftKey.wasPressedThisFrame))
                       || (gp != null && (gp.buttonEast.wasPressedThisFrame || gp.leftShoulder.wasPressedThisFrame || gp.rightShoulder.wasPressedThisFrame));
            }
        }

        public static bool SurgePressed
        {
            get
            {
                if (Override != null) return Override.SurgePressed;
                var kb = Keyboard.current;
                var gp = Gamepad.current;
                return (kb != null && Pressed(kb, Bind.Surge)) || (gp != null && (gp.buttonNorth.wasPressedThisFrame || gp.leftTrigger.wasPressedThisFrame));
            }
        }

        public static bool PausePressed
        {
            get
            {
                var kb = Keyboard.current;
                var gp = Gamepad.current;
                return (kb != null && (Pressed(kb, Bind.Pause) || kb.escapeKey.wasPressedThisFrame)) || (gp != null && gp.startButton.wasPressedThisFrame);
            }
        }

        // ---- menu navigation (fixed keys) --------------------------------------------
        public static bool UiUp => P(k => k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame, g => g.dpad.up.wasPressedThisFrame || g.leftStick.up.wasPressedThisFrame);
        public static bool UiDown => P(k => k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame, g => g.dpad.down.wasPressedThisFrame || g.leftStick.down.wasPressedThisFrame);
        public static bool UiLeft => P(k => k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame, g => g.dpad.left.wasPressedThisFrame || g.leftStick.left.wasPressedThisFrame);
        public static bool UiRight => P(k => k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame, g => g.dpad.right.wasPressedThisFrame || g.leftStick.right.wasPressedThisFrame);
        public static bool UiSubmit => P(k => k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame, g => g.buttonSouth.wasPressedThisFrame);
        public static bool UiBack => P(k => k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame, g => g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame);

        static bool P(System.Func<Keyboard, bool> kbf, System.Func<Gamepad, bool> gpf)
        {
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            return (kb != null && kbf(kb)) || (gp != null && gpf(gp));
        }
    }
}
