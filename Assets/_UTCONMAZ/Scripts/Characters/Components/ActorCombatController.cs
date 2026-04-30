using System;
using System.Collections.Generic;
using UnityEngine;
using Utconmaz.Core;
using Utconmaz.Items;

namespace Utconmaz.Characters {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ActorStats))]
    public sealed class ActorCombatController : MonoBehaviour {
        private const float QueuedAttackTimeout = 2f;

        [Header("Hit Detection")]
        [Tooltip("Layers that can be hit by attacks.")]
        [SerializeField] private LayerMask hitLayers = ~0;

        [Header("Ammo")]
        [Tooltip("Whether this actor can reload without consuming inventory ammo.")]
        [SerializeField] private bool infiniteAmmo;

        [Tooltip("Whether NPCs reload from infinite reserve by default.")]
        [SerializeField] private bool npcInfiniteAmmo = true;

        [Header("Built-In Weapon")]
        [Tooltip("Fallback weapon used when this actor has no hand item equipped and has readied their built-in weapon.")]
        [SerializeField] private BuiltInWeapon builtInWeapon = new();

        private readonly RaycastHit[] builtInHitBuffer = new RaycastHit[16];

        private Actor actor;
        private ActorStats actorStats;
        private Npc npc;
        private bool holstered = true;
        private float nextBuiltInAttackTime;

        private WeaponComponent reloadingWeaponComponent;
        private float reloadEndTime;

        private bool queuedAttack;
        private bool queuedBuiltInAttack;
        private Transform queuedAimTransform;
        private WeaponComponent queuedWeaponComponent;
        private WeaponItem queuedWeapon;
        private float queuedAttackEndTime;

        public bool IsHolstered => holstered;
        public bool IsWeaponUnholstered => !holstered;
        public BuiltInWeapon BuiltInWeapon => builtInWeapon;
        public bool HasInfiniteAmmo => infiniteAmmo || (npcInfiniteAmmo && npc != null);
        public bool IsReloading => reloadingWeaponComponent != null;

        public event Action<bool> HolsterChanged;

        private void Awake() {
            actor = GetComponent<Actor>();
            actorStats = GetComponent<ActorStats>();
            npc = GetComponent<Npc>();
        }

        private void Update() {
            UpdateReload();
            ExpireQueuedAttack();
        }

        public bool TryAttack(Transform aimTransform) {
            ExpireQueuedAttack();

            if (holstered || IsReloading || queuedAttack) {
                return false;
            }

            WeaponComponent weaponComponent = GetEquippedWeaponComponent();

            if (weaponComponent != null && weaponComponent.WeaponAsset != null) {
                return TryQueueWeaponAttack(weaponComponent, aimTransform);
            }

            if (HasEquippedHandItem()) {
                return false;
            }

            return TryQueueBuiltInAttack(aimTransform);
        }

        public void OnAnimationHit() {
            PerformQueuedAttack();
        }

        public void PerformQueuedAttack() {
            if (!queuedAttack || Time.time > queuedAttackEndTime) {
                ClearQueuedAttack();
                return;
            }

            bool builtInAttack = queuedBuiltInAttack;
            Transform aimTransform = queuedAimTransform;
            WeaponComponent weaponComponent = queuedWeaponComponent;
            WeaponItem weapon = queuedWeapon;

            ClearQueuedAttack();

            if (builtInAttack) {
                PerformBuiltInAttack(aimTransform);
                return;
            }

            PerformWeaponAttack(weaponComponent, weapon, aimTransform);
        }

        public bool CanReloadCurrentWeapon() {
            if (holstered || IsReloading) {
                return false;
            }

            WeaponComponent weaponComponent = GetEquippedWeaponComponent();

            if (weaponComponent == null || weaponComponent.WeaponAsset == null || !weaponComponent.WeaponAsset.UsesAmmo) {
                return false;
            }

            if (weaponComponent.LoadedAmmoIsFull) {
                return false;
            }

            if (HasInfiniteAmmo) {
                return CanReloadFromInfiniteAmmo(weaponComponent);
            }

            return HasReserveAmmo(weaponComponent);
        }

        public bool TryReload() {
            if (!CanReloadCurrentWeapon()) {
                return false;
            }

            WeaponComponent weaponComponent = GetEquippedWeaponComponent();

            reloadingWeaponComponent = weaponComponent;
            reloadEndTime = Time.time + Mathf.Max(0f, weaponComponent.WeaponAsset.reloadTime);

            if (reloadEndTime <= Time.time) {
                FinishReload();
            }

            return true;
        }

        public void SetHolstered(bool value) {
            if (holstered == value) {
                return;
            }

            holstered = value;

            if (holstered) {
                CancelReload();
                ClearQueuedAttack();
            }

            HolsterChanged?.Invoke(holstered);
        }

        public void ToggleHolstered() {
            SetHolstered(!holstered);
        }

        public WeaponItem GetEquippedWeaponAsset() {
            WeaponComponent weaponComponent = GetEquippedWeaponComponent();

            if (weaponComponent != null && weaponComponent.WeaponAsset != null) {
                return weaponComponent.WeaponAsset;
            }

            return actor.TryGetEquippedWeapon(out WeaponItem weapon) ? weapon : null;
        }

        public WeaponItem GetCurrentWeaponAsset() {
            if (holstered) {
                return null;
            }

            return GetEquippedWeaponAsset();
        }

        public WeaponType GetAnimationWeaponType() {
            WeaponItem weapon = GetEquippedWeaponAsset();
            return weapon != null ? weapon.weaponType : builtInWeapon.WeaponType;
        }

        public float GetCurrentAttackRange() {
            if (holstered) {
                return 0.01f;
            }

            WeaponItem weapon = GetEquippedWeaponAsset();

            if (weapon != null) {
                float range = Mathf.Max(0.01f, weapon.range);

                if (weapon.weaponType == WeaponType.Melee) {
                    range += Mathf.Max(0f, weapon.radius);
                }

                return range;
            }

            if (HasEquippedHandItem()) {
                return 0.01f;
            }

            return builtInWeapon.EffectiveRange;
        }

        public bool IsCurrentWeaponMeleeLike() {
            WeaponItem weapon = GetCurrentWeaponAsset();

            if (weapon == null) {
                return true;
            }

            return weapon.weaponType == WeaponType.Melee;
        }

        private bool TryQueueWeaponAttack(WeaponComponent weaponComponent, Transform aimTransform) {
            if (weaponComponent.NeedsAmmo) {
                return false;
            }

            queuedAttack = true;
            queuedBuiltInAttack = false;
            queuedAimTransform = aimTransform;
            queuedWeaponComponent = weaponComponent;
            queuedWeapon = weaponComponent.WeaponAsset;
            queuedAttackEndTime = Time.time + QueuedAttackTimeout;
            return true;
        }

        private bool TryQueueBuiltInAttack(Transform aimTransform) {
            if (Time.time < nextBuiltInAttackTime) {
                return false;
            }

            nextBuiltInAttackTime = Time.time + builtInWeapon.AttackDelay;

            queuedAttack = true;
            queuedBuiltInAttack = true;
            queuedAimTransform = aimTransform;
            queuedWeaponComponent = null;
            queuedWeapon = null;
            queuedAttackEndTime = Time.time + QueuedAttackTimeout;
            return true;
        }

        private void PerformWeaponAttack(WeaponComponent weaponComponent, WeaponItem weapon, Transform aimTransform) {
            if (weaponComponent.NeedsAmmo) {
                return;
            }

            if (!weaponComponent.TryAttack(gameObject, aimTransform, hitLayers, out WeaponAttackResult result)) {
                return;
            }

            SyncWeaponStack(weaponComponent);

            GameplayEvents.Raise(new AttackEvent(gameObject, weapon));
            actorStats.AddWeaponRecoil(weapon);

            if (result.hit) {
                ApplyHit(result, weapon);
            }
        }

        private void PerformBuiltInAttack(Transform aimTransform) {
            Vector3 origin = aimTransform.position;
            Vector3 direction = aimTransform.forward;

            int hitCount = Physics.SphereCastNonAlloc(
                origin,
                builtInWeapon.Radius,
                direction,
                builtInHitBuffer,
                builtInWeapon.Range,
                hitLayers,
                QueryTriggerInteraction.Ignore
            );

            if (TryGetNearestValidBuiltInHit(hitCount, out RaycastHit hit)) {
                ApplyBuiltInHit(hit, direction);
            }

            GameplayEvents.Raise(new AttackEvent(gameObject, null));
            actorStats.AddWeaponRecoil(builtInWeapon.Recoil);
        }

        private void ClearQueuedAttack() {
            queuedAttack = false;
            queuedBuiltInAttack = false;
            queuedAimTransform = null;
            queuedWeaponComponent = null;
            queuedWeapon = null;
            queuedAttackEndTime = 0f;
        }

        private void ExpireQueuedAttack() {
            if (!queuedAttack || Time.time <= queuedAttackEndTime) {
                return;
            }

            ClearQueuedAttack();
        }

        private void UpdateReload() {
            if (reloadingWeaponComponent == null) {
                return;
            }

            if (Time.time < reloadEndTime) {
                return;
            }

            FinishReload();
        }

        private void FinishReload() {
            WeaponComponent weaponComponent = reloadingWeaponComponent;
            reloadingWeaponComponent = null;
            reloadEndTime = 0f;

            if (weaponComponent == null || weaponComponent.WeaponAsset == null) {
                return;
            }

            bool reloaded = HasInfiniteAmmo
                ? TryReloadFromInfiniteAmmo(weaponComponent)
                : TryReloadFromInventory(weaponComponent);

            if (reloaded) {
                SyncWeaponStack(weaponComponent);
            }
        }

        private void CancelReload() {
            reloadingWeaponComponent = null;
            reloadEndTime = 0f;
        }

        private bool TryReloadFromInventory(WeaponComponent weaponComponent) {
            if (!TryTakeReserveAmmo(weaponComponent, out ItemStack ammoStack)) {
                return false;
            }

            Item ammoItem = ammoStack.item;
            int count = GetLoadedCountForStack(ammoStack);

            if (ammoItem is not AmmoMagazineItem) {
                count += weaponComponent.LoadedAmmoItem == ammoItem ? weaponComponent.LoadedAmmoCount : 0;
            }

            if (!weaponComponent.TrySetLoadedAmmo(ammoItem, count, out LoadedAmmoState previousAmmo)) {
                actor.Inventory.Add(ammoStack);
                return false;
            }

            ReturnPreviousMagazine(previousAmmo);
            return true;
        }

        private bool TryReloadFromInfiniteAmmo(WeaponComponent weaponComponent) {
            Item ammoItem = weaponComponent.LoadedAmmoItem;

            if (ammoItem == null && !TryFindInfiniteAmmoItem(weaponComponent, out ammoItem)) {
                return false;
            }

            int count = GetAmmoCapacity(weaponComponent, ammoItem);

            if (!weaponComponent.TrySetLoadedAmmo(ammoItem, count, out _)) {
                return false;
            }

            return true;
        }

        private bool CanReloadFromInfiniteAmmo(WeaponComponent weaponComponent) {
            if (weaponComponent.LoadedAmmoItem != null) {
                return true;
            }

            return TryFindInfiniteAmmoItem(weaponComponent, out _);
        }

        private bool TryFindInfiniteAmmoItem(WeaponComponent weaponComponent, out Item ammoItem) {
            ammoItem = null;

            if (weaponComponent == null || weaponComponent.WeaponAsset == null) {
                return false;
            }

            if (TryFindReserveAmmoItem(weaponComponent, out ammoItem)) {
                return true;
            }

            IReadOnlyList<ScriptableObject> compatibleAmmoItems = weaponComponent.WeaponAsset.CompatibleAmmoItems;

            for (int i = 0; i < compatibleAmmoItems.Count; i++) {
                if (compatibleAmmoItems[i] is not Item compatibleAmmoItem) {
                    continue;
                }

                ammoItem = compatibleAmmoItem;
                return true;
            }

            return false;
        }

        private bool HasReserveAmmo(WeaponComponent weaponComponent) {
            if (actor.Inventory == null || actor.Inventory.InventoryData == null) {
                return false;
            }

            IReadOnlyList<InventoryEntry> entries = actor.Inventory.InventoryData.Entries;

            for (int i = 0; i < entries.Count; i++) {
                InventoryEntry entry = entries[i];

                if (entry == null || !entry.stack.IsValid || entry.stack.item == null) {
                    continue;
                }

                if (!weaponComponent.CanLoadAmmo(entry.stack.item)) {
                    continue;
                }

                if (entry.stack.item is AmmoMagazineItem && GetLoadedCountForStack(entry.stack) <= 0) {
                    continue;
                }

                return true;
            }

            return false;
        }

        private bool TryFindReserveAmmoItem(WeaponComponent weaponComponent, out Item ammoItem) {
            ammoItem = null;

            if (actor.Inventory == null || actor.Inventory.InventoryData == null) {
                return false;
            }

            IReadOnlyList<InventoryEntry> entries = actor.Inventory.InventoryData.Entries;

            for (int i = 0; i < entries.Count; i++) {
                InventoryEntry entry = entries[i];

                if (entry == null || !entry.stack.IsValid || entry.stack.item == null) {
                    continue;
                }

                if (!weaponComponent.CanLoadAmmo(entry.stack.item)) {
                    continue;
                }

                ammoItem = entry.stack.item;
                return true;
            }

            return false;
        }

        private bool TryTakeReserveAmmo(WeaponComponent weaponComponent, out ItemStack ammoStack) {
            ammoStack = default;

            if (actor.Inventory == null || actor.Inventory.InventoryData == null) {
                return false;
            }

            if (weaponComponent.LoadedAmmoItem is AmmoMagazineItem) {
                return TryTakeBestReserveMagazine(weaponComponent, out ammoStack);
            }

            if (weaponComponent.LoadedAmmoItem != null) {
                return TryTakeLooseAmmo(weaponComponent, weaponComponent.LoadedAmmoItem, out ammoStack);
            }

            return TryTakeAnyReserveAmmo(weaponComponent, out ammoStack);
        }

        private bool TryTakeBestReserveMagazine(WeaponComponent weaponComponent, out ItemStack ammoStack) {
            ammoStack = default;

            IReadOnlyList<InventoryEntry> entries = actor.Inventory.InventoryData.Entries;
            Item loadedAmmoItem = weaponComponent.LoadedAmmoItem;
            int bestIndex = -1;
            int bestCount = -1;

            for (int i = 0; i < entries.Count; i++) {
                InventoryEntry entry = entries[i];

                if (entry == null || !entry.stack.IsValid || entry.stack.item != loadedAmmoItem) {
                    continue;
                }

                if (!weaponComponent.CanLoadAmmo(entry.stack.item)) {
                    continue;
                }

                int count = GetLoadedCountForStack(entry.stack);

                if (count <= bestCount) {
                    continue;
                }

                bestIndex = i;
                bestCount = count;
            }

            if (bestIndex < 0 || bestCount <= 0) {
                return false;
            }

            ammoStack = entries[bestIndex].stack.Clone();
            actor.Inventory.RemoveAt(bestIndex);
            return true;
        }

        private bool TryTakeLooseAmmo(WeaponComponent weaponComponent, Item requiredAmmoItem, out ItemStack ammoStack) {
            ammoStack = default;

            int needed = Mathf.Max(0, weaponComponent.WeaponAsset.Capacity - weaponComponent.LoadedAmmoCount);

            if (needed <= 0) {
                return false;
            }

            int removed = actor.Inventory.Remove(requiredAmmoItem, needed);

            if (removed <= 0) {
                return false;
            }

            ammoStack = new ItemStack(requiredAmmoItem, removed);
            return true;
        }

        private bool TryTakeAnyReserveAmmo(WeaponComponent weaponComponent, out ItemStack ammoStack) {
            ammoStack = default;

            IReadOnlyList<InventoryEntry> entries = actor.Inventory.InventoryData.Entries;

            for (int i = entries.Count - 1; i >= 0; i--) {
                InventoryEntry entry = entries[i];

                if (entry == null || !entry.stack.IsValid || entry.stack.item == null) {
                    continue;
                }

                if (!weaponComponent.CanLoadAmmo(entry.stack.item)) {
                    continue;
                }

                if (entry.stack.item is AmmoMagazineItem) {
                    int count = GetLoadedCountForStack(entry.stack);

                    if (count <= 0) {
                        continue;
                    }

                    ammoStack = entry.stack.Clone();
                    actor.Inventory.RemoveAt(i);
                    return true;
                }

                int needed = Mathf.Max(1, weaponComponent.WeaponAsset.Capacity);
                int removed = actor.Inventory.Remove(entry.stack.item, needed);

                if (removed <= 0) {
                    continue;
                }

                ammoStack = new ItemStack(entry.stack.item, removed);
                return true;
            }

            return false;
        }

        private void ReturnPreviousMagazine(LoadedAmmoState previousAmmo) {
            if (previousAmmo == null || previousAmmo.ammoItem is not AmmoMagazineItem magazineItem) {
                return;
            }

            ItemStack magazineStack = new(magazineItem, 1) {
                loadedAmmo = new LoadedAmmoState {
                    ammoItem = magazineItem,
                    cartridgeCount = Mathf.Max(0, previousAmmo.cartridgeCount)
                }
            };

            if (!actor.Inventory.TryAddToFirstAvailable(magazineStack)) {
                Debug.LogWarning($"ActorCombatController on '{name}' could not return the previous magazine to inventory while reloading.", this);
            }
        }

        private static int GetLoadedCountForStack(ItemStack stack) {
            if (stack.item is AmmoMagazineItem) {
                return stack.loadedAmmo != null ? Mathf.Max(0, stack.loadedAmmo.cartridgeCount) : 0;
            }

            return Mathf.Max(1, stack.quantity);
        }

        private static int GetAmmoCapacity(WeaponComponent weaponComponent, Item ammoItem) {
            if (ammoItem is AmmoMagazineItem ammoMagazineItem) {
                return Mathf.Max(1, ammoMagazineItem.capacity);
            }

            return weaponComponent != null && weaponComponent.WeaponAsset != null
                ? Mathf.Max(1, weaponComponent.WeaponAsset.Capacity)
                : 1;
        }

        private void SyncWeaponStack(WeaponComponent weaponComponent) {
            if (actor == null || actor.Equipment == null || weaponComponent == null) {
                return;
            }

            actor.Equipment.TrySetHandItem(weaponComponent.CreateStack());
        }

        private void ApplyBuiltInHit(RaycastHit hit, Vector3 direction) {
            Health health = hit.collider.GetComponentInParent<Health>();
            Actor victim = health != null ? health.GetComponentInParent<Actor>() : null;
            float previousHealth = health != null ? health.CurrentHealth : 0f;

            if (health != null) {
                health.Damage(builtInWeapon.Damage);
            }

            GameObject target = health != null ? health.gameObject : hit.collider.gameObject;

            GameplayEvents.Raise(new HitEvent(
                gameObject,
                target,
                hit.collider,
                hit.point,
                hit.normal,
                direction,
                builtInWeapon.Damage,
                ImpactDecalMode.None
            ));

            if (victim == null || victim == actor || victim.IsDead || previousHealth <= 0f || health.CurrentHealth > 0f) {
                return;
            }

            GameplayEvents.Raise(new MurderEvent(
                actor,
                victim,
                gameObject,
                victim.gameObject,
                null,
                hit.point,
                direction,
                builtInWeapon.Damage
            ));
        }

        private void ApplyHit(WeaponAttackResult result, WeaponItem weapon) {
            Health health = result.hitObject.GetComponentInParent<Health>();
            Actor victim = health != null ? health.GetComponentInParent<Actor>() : null;
            float previousHealth = health != null ? health.CurrentHealth : 0f;

            if (health != null) {
                health.Damage(result.damage);
            }

            GameObject target = health != null ? health.gameObject : result.hitObject;

            GameplayEvents.Raise(new HitEvent(
                gameObject,
                target,
                result.collider,
                result.point,
                result.normal,
                result.direction,
                result.damage,
                GetWeaponDecalMode(weapon.weaponType)
            ));

            if (victim == null || victim == actor || victim.IsDead || previousHealth <= 0f || health.CurrentHealth > 0f) {
                return;
            }

            GameplayEvents.Raise(new MurderEvent(
                actor,
                victim,
                gameObject,
                victim.gameObject,
                weapon,
                result.point,
                result.direction,
                result.damage
            ));
        }

        private static ImpactDecalMode GetWeaponDecalMode(WeaponType weaponType) {
            switch (weaponType) {
                case WeaponType.Unarmed:
                    return ImpactDecalMode.None;

                case WeaponType.Melee:
                    return ImpactDecalMode.Slash;

                case WeaponType.Pistol:
                case WeaponType.Revolver:
                case WeaponType.Rifle:
                    return ImpactDecalMode.Bullet;

                default:
                    throw new ArgumentOutOfRangeException(nameof(weaponType), weaponType, "Unhandled weapon type for impact decal mode.");
            }
        }

        private WeaponComponent GetEquippedWeaponComponent() {
            WeaponComponent[] weaponComponents = GetComponentsInChildren<WeaponComponent>(true);

            for (int i = 0; i < weaponComponents.Length; i++) {
                if (weaponComponents[i].IsEquippedVisual) {
                    return weaponComponents[i];
                }
            }

            return null;
        }

        private bool HasEquippedHandItem() {
            if (!actor.Equipment.TryGetHandItem(out ItemStack handStack)) {
                return false;
            }

            return handStack.IsValid;
        }

        private bool TryGetNearestValidBuiltInHit(int hitCount, out RaycastHit nearestHit) {
            nearestHit = default;
            float nearestDistance = float.PositiveInfinity;
            bool foundHit = false;

            for (int i = 0; i < hitCount; i++) {
                RaycastHit hit = builtInHitBuffer[i];

                if (hit.collider == null) {
                    continue;
                }

                if (hit.collider.transform.IsChildOf(transform)) {
                    continue;
                }

                if (hit.distance >= nearestDistance) {
                    continue;
                }

                nearestHit = hit;
                nearestDistance = hit.distance;
                foundHit = true;
            }

            return foundHit;
        }
    }
}
