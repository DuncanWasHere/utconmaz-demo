using UnityEngine;
using Utconmaz.Characters;

namespace Utconmaz.Interface {
    public partial class HudMenuController {
        private ActorStats actorStats;
        private bool warnedMissingActorStats;

        partial void InitializeHudAttributes() {
            warnedMissingActorStats = false;
            ResolveHudAttributeReferences();
        }

        partial void ResolveHudAttributeReferences() {
            if (playerObject == null || actorStats != null) {
                return;
            }

            actorStats = playerObject.GetComponentInChildren<ActorStats>();

            if (actorStats == null && !warnedMissingActorStats) {
                Debug.LogWarning(
                    $"HudMenuController: Player '{playerObject.name}' has no ActorStats component. HUD meters are using placeholder values.",
                    playerObject);
                warnedMissingActorStats = true;
            }
        }

        partial void UpdateHudAttributes() {
            if (healthMeter == null || staminaMeter == null) {
                return;
            }

            if (actorStats == null) {
                healthMeter.SetValue(placeholderHealth, placeholderMaxHealth, placeholderHealth);
                staminaMeter.SetValue(placeholderStamina, placeholderMaxStamina, placeholderStamina);
                return;
            }

            float health = actorStats.GetValue(StatId.Health);
            float maxHealth = actorStats.GetValue(StatId.MaxHealth);
            float stamina = actorStats.GetValue(StatId.Stamina);
            float maxStamina = actorStats.GetValue(StatId.MaxStamina);

            healthMeter.SetValue(health, maxHealth, health);
            staminaMeter.SetValue(stamina, maxStamina, stamina);
        }

        partial void CleanUpHudAttributes() {
            actorStats = null;
            warnedMissingActorStats = false;
        }
    }
}
