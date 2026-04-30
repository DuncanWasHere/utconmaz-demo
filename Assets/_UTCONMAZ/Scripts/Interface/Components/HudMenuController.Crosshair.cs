using UnityEngine;
using UnityEngine.UIElements;
using Utconmaz.Items;

namespace Utconmaz.Interface {
    public partial class HudMenuController {
        partial void InitializeHudCrosshair() {
            UpdateHudCrosshair();
        }

        partial void UpdateHudCrosshair() {
            if (crosshair == null) {
                return;
            }

            if (equipment == null) {
                crosshair.style.display = DisplayStyle.None;
                return;
            }

            crosshair.style.display = DisplayStyle.Flex;

            WeaponComponent weaponComponent = GetEquippedWeaponComponent();

            if (actorStats != null) {
                Transform aimTransform = viewCamera != null ? viewCamera.transform : playerObject.transform;
                actorStats.UpdateWeaponSway(weaponComponent, aimTransform, Time.deltaTime);
            }

            float sway = weaponComponent != null
                ? weaponComponent.CurrentSway
                : placeholderWeaponSpread;

            float maxSway = weaponComponent != null
                ? weaponComponent.MaxSway
                : placeholderWeaponMaxSpread;

            crosshair.SetSpread(sway, maxSway);
        }

        partial void CleanUpHudCrosshair() { }

        private WeaponComponent GetEquippedWeaponComponent() {
            if (playerObject == null) {
                return null;
            }

            WeaponComponent[] weaponComponents = playerObject.GetComponentsInChildren<WeaponComponent>(true);

            for (int i = 0; i < weaponComponents.Length; i++) {
                if (weaponComponents[i].IsEquippedVisual) {
                    return weaponComponents[i];
                }
            }

            return null;
        }
    }
}
