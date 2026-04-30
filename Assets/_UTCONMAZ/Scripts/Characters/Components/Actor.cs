using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using Utconmaz.Core;
using Utconmaz.Items;

namespace Utconmaz.Characters {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(ActorStats))]
    [RequireComponent(typeof(Inventory))]
    [RequireComponent(typeof(Equipment))]
    [RequireComponent(typeof(ActorCombatController))]
    [RequireComponent(typeof(ActorMotor))]
    public class Actor : MonoBehaviour {
        [Tooltip("Gender used by dialogue, barks, and game logic.")]
        [SerializeField] private Gender gender = Gender.Female;

        [Tooltip("Factions this actor belongs to.")]
        [SerializeField] private List<Faction> factions = new();

        [Header("Knockdown")]
        [Tooltip("Whether this actor can enter ragdoll without dying.")]
        [SerializeField] private bool knockdownsEnabled = true;

        private ActorCombatController combatController;
        private ActorMotor motor;
        private ActorStats stats;
        private Equipment equipment;
        private Health health;
        private Inventory inventory;
        private bool dead;

        public Gender Gender => gender;
        public IReadOnlyList<Faction> Factions => factions;

        public ActorStats Stats {
            get {
                EnsureComponents();
                return stats;
            }
        }

        public Inventory Inventory {
            get {
                EnsureComponents();
                return inventory;
            }
        }

        public Equipment Equipment {
            get {
                EnsureComponents();
                return equipment;
            }
        }

        public ActorCombatController CombatController {
            get {
                EnsureComponents();
                return combatController;
            }
        }

        public ActorMotor Motor {
            get {
                EnsureComponents();
                return motor;
            }
        }

        public Health Health {
            get {
                EnsureComponents();
                return health;
            }
        }

        public bool IsDead => dead;
        public bool KnockdownsEnabled => knockdownsEnabled;

        public event Action<Actor> Died;
        public event Action<Actor> KnockedDown;

        protected virtual void Awake() {
            EnsureComponents();
        }

        protected virtual void Update() {
            EnsureComponents();

            if (dead || stats.GetValue(StatId.Health) > 0f) {
                return;
            }

            Kill();
        }

        public void SetKnockdownsEnabled(bool enabled) {
            knockdownsEnabled = enabled;
        }

        public bool AddFaction(Faction faction) {
            if (faction == null || factions.Contains(faction)) {
                return false;
            }

            factions.Add(faction);
            return true;
        }

        public bool RemoveFaction(Faction faction) {
            if (faction == null) {
                return false;
            }

            return factions.Remove(faction);
        }

        public bool IsInFaction(Faction faction) {
            return faction != null && factions.Contains(faction);
        }

        public void ClearFactions() {
            factions.Clear();
        }

        public bool KnockDown() {
            EnsureComponents();

            if (dead || !knockdownsEnabled || motor.MotorState == ActorMotorState.Ragdoll) {
                return false;
            }

            motor.SetMotorState(ActorMotorState.Ragdoll);
            KnockedDown?.Invoke(this);
            return true;
        }

        public void RestoreLocomotion() {
            EnsureComponents();

            if (dead) {
                return;
            }

            motor.SetMotorState(ActorMotorState.Locomotion);
        }

        public void SetScriptedMovement() {
            EnsureComponents();

            if (dead) {
                return;
            }

            motor.SetMotorState(ActorMotorState.Scripted);
        }

        public void Kill() {
            EnsureComponents();

            if (dead) {
                return;
            }

            dead = true;
            stats.SetBaseValue(StatId.Health, 0f);

            GameplayEvents.Raise(new DeathEvent(this, gameObject));
            Died?.Invoke(this);
        }

        public bool TryEquipFirstWeaponFromInventory() {
            EnsureComponents();

            if (equipment.TryGetHandItem(out ItemStack equippedStack) && equippedStack.IsValid) {
                return equippedStack.item is WeaponItem;
            }

            inventory.InitializeIfNeeded();

            if (inventory.InventoryData == null || inventory.InventoryData.Entries == null) {
                return false;
            }

            IReadOnlyList<InventoryEntry> entries = inventory.InventoryData.Entries;

            for (int i = 0; i < entries.Count; i++) {
                InventoryEntry entry = entries[i];

                if (entry == null || !entry.stack.IsValid || entry.stack.item is not WeaponItem) {
                    continue;
                }

                ItemStack stack = entry.stack;
                stack.quantity = 1;

                ItemStack? displacedStack = equipment.EquipHand(stack);

                if (displacedStack.HasValue && displacedStack.Value.IsValid) {
                    Debug.LogWarning("Actor '" + name + "' displaced an equipped hand item while auto-equipping a weapon.", this);
                    inventory.Add(displacedStack.Value);
                }

                inventory.Remove(stack.item, 1, stack.condition);
                return true;
            }

            return false;
        }

        public bool TryGetEquippedWeapon(out WeaponItem weapon) {
            EnsureComponents();

            weapon = null;

            if (!equipment.TryGetHandItem(out ItemStack handStack) || !handStack.IsValid) {
                return false;
            }

            weapon = handStack.item as WeaponItem;
            return weapon != null;
        }

        private void EnsureComponents() {
            health ??= GetComponent<Health>();
            stats ??= GetComponent<ActorStats>();
            inventory ??= GetComponent<Inventory>();
            equipment ??= GetComponent<Equipment>();
            combatController ??= GetComponent<ActorCombatController>();
            motor ??= GetComponent<ActorMotor>();
        }
    }
}
