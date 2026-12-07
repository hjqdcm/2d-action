using UnityEngine;
using UnityEngine.InputSystem;

namespace SlashDemo
{
    // Uses the project's already enabled Input System; no project input setting changes.
    public static class DemoInput
    {
        public static Vector2 Move => ReadMove(false);

        internal static Vector2 ReadMove(bool swapWasd)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return Vector2.zero;
            bool right = (swapWasd ? keyboard.aKey : keyboard.dKey).isPressed || keyboard.rightArrowKey.isPressed;
            bool left = (swapWasd ? keyboard.dKey : keyboard.aKey).isPressed || keyboard.leftArrowKey.isPressed;
            bool up = (swapWasd ? keyboard.sKey : keyboard.wKey).isPressed || keyboard.upArrowKey.isPressed;
            bool down = (swapWasd ? keyboard.wKey : keyboard.sKey).isPressed || keyboard.downArrowKey.isPressed;
            return Vector2.ClampMagnitude(new Vector2((right ? 1 : 0) - (left ? 1 : 0), (up ? 1 : 0) - (down ? 1 : 0)), 1);
        }
        public static bool AttackHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool AttackPressed => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool HeavyHeld => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static bool HeavyPressed => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        public static bool HeavyReleased => Mouse.current != null && Mouse.current.rightButton.wasReleasedThisFrame;
        public static bool DashPressed => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        public static bool DashHeld => Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
        public static bool PausePressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        public static bool TuningPressed => Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame;
        public static bool SkillPressed => Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
        public static bool SkillHeld => Keyboard.current != null && Keyboard.current.qKey.isPressed;
        public static bool UltimatePressed => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
        public static bool InteractPressed => Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        public static bool CharacterPanelPressed => Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
        public static int PotionSlotPressed
        {
            get
            {
                var keyboard = Keyboard.current;
                if (keyboard == null) return -1;
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return 0;
                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return 1;
                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) return 2;
                return -1;
            }
        }
        public static bool GameplayHeld => AttackHeld || HeavyHeld || DashHeld || SkillHeld
            || (Keyboard.current != null && (Keyboard.current.fKey.isPressed || Keyboard.current.rKey.isPressed));
        public static bool MouseAvailable => Mouse.current != null;
        public static Vector2 Pointer => Mouse.current == null ? Vector2.zero : Mouse.current.position.ReadValue();
    }
}
