using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GardenFight.Runtime
{
    /// <summary>Entrée unifiée souris/tactile, compatible Input System et ancien Input Manager.</summary>
    public static class PointerInput
    {
        public static bool Pressed(out Vector2 position)
        {
#if ENABLE_INPUT_SYSTEM
            var p = Pointer.current;
            if (p != null && p.press.wasPressedThisFrame) { position = p.position.ReadValue(); return true; }
            position = default; return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0)) { position = Input.mousePosition; return true; }
            position = default; return false;
#else
            position = default; return false;
#endif
        }

        public static bool ReloadKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F5);
#else
            return false;
#endif
        }
    }
}
