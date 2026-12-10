using UnityEngine;
using UnityEngine.InputSystem;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Lớp đọc Input độc lập cho PC (Bàn phím + Chuột) qua Unity Input System.
    /// Được tách riêng để có thể gắn thêm cảm ứng Mobile hoặc Gamepad về sau.
    /// </summary>
    public static class PlayerInputReader
    {
        public static bool IsAnyMenuOpen { get; set; }
        public static Vector2 TouchMoveOverride { get; set; }

        public static Vector2 GetMoveInput()
        {
            if (IsAnyMenuOpen) return Vector2.zero;
            if (TouchMoveOverride.sqrMagnitude > 0.01f)
                return TouchMoveOverride.sqrMagnitude > 1f ? TouchMoveOverride.normalized : TouchMoveOverride;
            if (Keyboard.current == null) return Vector2.zero;
            float x = 0f;
            float y = 0f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
            var v = new Vector2(x, y);
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        public static bool IsSprintHeld() => !IsAnyMenuOpen && Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;

        public static bool GetDodgePressed() => !IsAnyMenuOpen && Keyboard.current != null &&
            (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.leftShiftKey.wasPressedThisFrame);

        public static bool GetBlockHeld() => !IsAnyMenuOpen && Keyboard.current != null && Keyboard.current.fKey.isPressed;
        public static bool GetBlockPressed() => !IsAnyMenuOpen && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;

        public static bool GetLightAttackPressed() => !IsAnyMenuOpen && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool GetHeavyAttackPressed() => !IsAnyMenuOpen && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;

        public static bool GetLockOnPressed()
        {
            if (IsAnyMenuOpen) return false;
            bool tab = Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
            bool mid = Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame;
            return tab || mid;
        }

        public static int GetSkillSlotPressed()
        {
            if (IsAnyMenuOpen || Keyboard.current == null) return -1;
            if (Keyboard.current.digit1Key.wasPressedThisFrame) return 0;
            if (Keyboard.current.digit2Key.wasPressedThisFrame) return 1;
            if (Keyboard.current.digit3Key.wasPressedThisFrame) return 2;
            if (Keyboard.current.digit4Key.wasPressedThisFrame) return 3;
            return -1;
        }

        public static bool GetPotionPressed() => !IsAnyMenuOpen && Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
        public static bool GetInteractPressed() => !IsAnyMenuOpen && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

        public static Vector2 GetCameraDelta()
        {
            if (IsAnyMenuOpen || Mouse.current == null) return Vector2.zero;
            return Mouse.current.delta.ReadValue();
        }

        public static float GetCameraZoomDelta()
        {
            if (IsAnyMenuOpen || Mouse.current == null) return 0f;
            return Mouse.current.scroll.ReadValue().y;
        }

        public static bool IsCursorAltHeld() => Keyboard.current != null && Keyboard.current.leftAltKey.isPressed;

        public static bool WasKeyPressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    }
}
