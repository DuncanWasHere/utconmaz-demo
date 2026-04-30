using UnityEngine;

namespace Utconmaz.Characters {
    public sealed partial class NpcAi {
        public void SetPackage(NpcAiPackage nextPackage) {
            packageInstance?.Stop();

            package = nextPackage;
            BuildPackageInstance();

            packageInstance?.Start();
            ApplyPackageStartFlags();
        }

        private void BuildPackageInstance() {
            packageInstance = package != null ? package.CreateInstance(this) : null;
        }

        private void ApplyPackageStartFlags() {
            ApplyPackagePostureFlags();
            ApplyPackageWeaponFlags();
        }

        private void UpdatePackage() {
            ApplyPackagePostureFlags();

            if (aggressionState != NPCAggressionState.Hostile) {
                ApplyPackageWeaponFlags();
            }

            if (packageInstance == null) {
                StopMoving();
                return;
            }

            packageInstance.Tick(Time.deltaTime);
        }

        private void ApplyPackagePostureFlags() {
            actorMotor.SetCrouched(package != null && package.HasFlag(NpcAiPackageFlags.AlwaysSneak));
        }

        private void ApplyPackageWeaponFlags() {
            actor.TryEquipFirstWeaponFromInventory();
            combatController.SetHolstered(!ShouldPackageKeepWeaponDrawn());
        }

        private bool ShouldPackageKeepWeaponDrawn() {
            return package != null && package.HasFlag(NpcAiPackageFlags.WeaponDrawn);
        }

        private void ApplyCombatWeaponState() {
            actor.TryEquipFirstWeaponFromInventory();
            combatController.SetHolstered(false);
        }

        private void ApplyNonCombatWeaponState() {
            actor.TryEquipFirstWeaponFromInventory();
            combatController.SetHolstered(!ShouldPackageKeepWeaponDrawn());
        }

        private bool ShouldContinuePackageDuringCombat() {
            return package != null && package.HasFlag(NpcAiPackageFlags.ContinueDuringCombat);
        }
    }
}
