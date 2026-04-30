using UnityEngine;
using UnityEngine.InputSystem;

namespace Utconmaz.Core {
    public static class Controls {
        // Player
        public static InputActionMap playerActionMap = InputSystem.actions.FindActionMap("Player");
        public static InputAction moveAction = InputSystem.actions.FindAction("Player/Move");
        public static InputAction lookAction = InputSystem.actions.FindAction("Player/Look");
        public static InputAction jumpAction = InputSystem.actions.FindAction("Player/Jump");
        public static InputAction crouchAction = InputSystem.actions.FindAction("Player/Crouch");
        public static InputAction attackAction = InputSystem.actions.FindAction("Player/Attack");
        public static InputAction aimAction = InputSystem.actions.FindAction("Player/AimWeapon");
        public static InputAction reloadAction = InputSystem.actions.FindAction("Player/ReloadWeapon");
        public static InputAction holsterAction = InputSystem.actions.FindAction("Player/Holster");

        // UI
        public static InputActionMap uiActionMap = InputSystem.actions.FindActionMap("UI");
        public static InputAction pauseAction = InputSystem.actions.FindAction("UI/Pause");
        public static InputAction inventoryAction = InputSystem.actions.FindAction("UI/Inventory");
        public static InputAction submitAction = InputSystem.actions.FindAction("UI/Submit");
        public static InputAction scrollWheelAction = InputSystem.actions.FindAction("UI/Scrollwheel");
        public static InputAction dropItemAction = InputSystem.actions.FindAction("UI/DropItem");

        public static void ShowCursor() {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public static void HideCursor() {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}