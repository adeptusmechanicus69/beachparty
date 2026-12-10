using UnityEngine;
using UnityEngine.InputSystem;

namespace Polymorph
{
    /// <summary>Reads the new Input System once per frame. Keyboard + mouse, gamepad optional.</summary>
    public class InputReader
    {
        public Vector2 Move;
        public Vector2 MouseWorld;
        public bool Fire;
        public bool Special;
        public int Swap = -1;      // 0..2 direct, 10 = next, 11 = prev, -1 = none
        public bool Confirm;
        public bool Pause;
        public bool Ultimate;
        public int Buy = -1;       // shop item 0..3 (keys 4 5 6 7)

        public void Read(Camera cam)
        {
            Move = Vector2.zero; Special = false; Swap = -1; Confirm = false; Pause = false; Fire = false; Ultimate = false; Buy = -1;
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k != null)
            {
                Settings.Load();
                bool Held(int a) => k[Settings.Keys[a]].isPressed;
                bool Tap(int a) => k[Settings.Keys[a]].wasPressedThisFrame;
                if (Held(Settings.Up) || k.upArrowKey.isPressed) Move.y += 1f;
                if (Held(Settings.Down) || k.downArrowKey.isPressed) Move.y -= 1f;
                if (Held(Settings.Left) || k.leftArrowKey.isPressed) Move.x -= 1f;
                if (Held(Settings.Right) || k.rightArrowKey.isPressed) Move.x += 1f;
                if (Tap(Settings.Form1)) Swap = 0;
                if (Tap(Settings.Form2)) Swap = 1;
                if (Tap(Settings.Form3)) Swap = 2;
                if (k.digit4Key.wasPressedThisFrame) Buy = 0;
                if (k.digit5Key.wasPressedThisFrame) Buy = 1;
                if (k.digit6Key.wasPressedThisFrame) Buy = 2;
                if (k.digit7Key.wasPressedThisFrame) Buy = 3;
                if (Tap(Settings.PrevForm)) Swap = 10;
                if (Tap(Settings.NextForm)) Swap = 11;
                if (Tap(Settings.Special)) Special = true;
                if (k.enterKey.wasPressedThisFrame) Confirm = true;
                if (Tap(Settings.Overdrive)) Ultimate = true;
                if (k.escapeKey.wasPressedThisFrame || Tap(Settings.Pause)) Pause = true;
            }
            if (m != null)
            {
                if (cam != null)
                {
                    Vector3 sp = m.position.ReadValue();
                    sp.z = -cam.transform.position.z;
                    MouseWorld = cam.ScreenToWorldPoint(sp);
                }
                Fire = m.leftButton.isPressed;
                if (m.rightButton.wasPressedThisFrame) Special = true;
                if (m.middleButton.wasPressedThisFrame) Ultimate = true;
                float wheel = m.scroll.ReadValue().y;
                if (wheel < 0f) Swap = 10; else if (wheel > 0f) Swap = 11;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                var ls = pad.leftStick.ReadValue();
                if (ls.sqrMagnitude > 0.04f) Move = ls;
                if (pad.rightShoulder.wasPressedThisFrame) Swap = 10;
                if (pad.leftShoulder.wasPressedThisFrame) Swap = 11;
                if (pad.buttonSouth.wasPressedThisFrame) Special = true;
                if (pad.rightTrigger.isPressed) Fire = true;
                if (pad.startButton.wasPressedThisFrame) Pause = true;
                if (pad.buttonNorth.wasPressedThisFrame) Ultimate = true;
            }
            if (Move.sqrMagnitude > 1f) Move.Normalize();
        }
    }
}
