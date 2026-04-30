using UnityEngine;

namespace Utconmaz.Items {
    public class WeaponComponent : ItemComponent {
        private const float MaxVisualSwayAngle = 5f;
        private const float VisualSwayFrequency = 1.35f;
        private const float VisualSwaySharpness = 10f;

        [Tooltip("Weapon asset represented by this item instance.")]
        public WeaponItem asset;

        [Tooltip("Transform used as the muzzle for firing traces, projectiles, particles, and audio.")]
        public Transform muzzle;

        [SerializeReference] private LoadedAmmoState loadedAmmo;

        private readonly RaycastHit[] hitBuffer = new RaycastHit[16];

        private AudioSource audioSource;
        private Quaternion baseLocalRotation;
        private Vector2 visualSway;
        private Vector2 visualSwayVelocity;
        private float currentSway;
        private float maxSway;
        private float nextAttackTime;
        private float noiseSeed;

        protected override Item Asset => asset;

        public WeaponItem WeaponAsset => asset;
        public Transform Muzzle => muzzle;
        public LoadedAmmoState LoadedAmmo => loadedAmmo;
        public Item LoadedAmmoItem => loadedAmmo != null ? loadedAmmo.ammoItem : null;
        public int LoadedAmmoCount => loadedAmmo != null ? Mathf.Max(0, loadedAmmo.cartridgeCount) : 0;
        public float CurrentSway => currentSway;
        public float MaxSway => maxSway;

        public bool NeedsAmmo {
            get {
                if (asset == null || !asset.UsesAmmo) {
                    return false;
                }

                return loadedAmmo == null || loadedAmmo.ammoItem == null || loadedAmmo.cartridgeCount <= 0;
            }
        }

        public bool LoadedAmmoIsFull {
            get {
                if (asset == null || !asset.UsesAmmo || loadedAmmo == null || loadedAmmo.ammoItem == null) {
                    return false;
                }

                return loadedAmmo.cartridgeCount >= GetAmmoCapacity(loadedAmmo.ammoItem);
            }
        }

        protected override void Awake() {
            base.Awake();
            audioSource = GetComponent<AudioSource>();
            baseLocalRotation = transform.localRotation;
            noiseSeed = Random.Range(0f, 1000f);
            ClampLoadedAmmo();
        }

        protected override void OnValidate() {
            base.OnValidate();
            ClampLoadedAmmo();
        }

        private void OnEnable() {
            baseLocalRotation = transform.localRotation;
        }

        private void LateUpdate() {
            if (!IsEquippedVisual) {
                return;
            }

            UpdateVisualSway(Time.deltaTime);
        }

        public override ItemStack CreateStack() {
            ItemStack stack = base.CreateStack();
            stack.loadedAmmo = loadedAmmo != null ? loadedAmmo.Clone() : null;
            return stack;
        }

        public override void SetStack(ItemStack stack) {
            base.SetStack(stack);
            loadedAmmo = stack.loadedAmmo != null ? stack.loadedAmmo.Clone() : null;
            ClampLoadedAmmo();
        }

        public bool CanLoadAmmo(Item ammoItem) {
            return asset != null && asset.IsCompatibleAmmo(ammoItem);
        }

        public bool TrySetLoadedAmmo(Item ammoItem, int count, out LoadedAmmoState previousAmmo) {
            previousAmmo = loadedAmmo != null ? loadedAmmo.Clone() : null;

            if (asset == null || !asset.IsCompatibleAmmo(ammoItem)) {
                return false;
            }

            int acceptedCount = Mathf.Clamp(count, 0, GetAmmoCapacity(ammoItem));

            if (acceptedCount <= 0) {
                return false;
            }

            loadedAmmo = new LoadedAmmoState {
                ammoItem = ammoItem,
                cartridgeCount = acceptedCount
            };

            return true;
        }

        public void ClearLoadedAmmo() {
            loadedAmmo = null;
        }

        public bool TryAttack(GameObject attacker, Transform aimTransform, LayerMask hitLayers, out WeaponAttackResult result) {
            result = default;

            if (asset == null) {
                return false;
            }

            if (Time.time < nextAttackTime) {
                return false;
            }

            if (aimTransform == null) {
                Debug.LogError($"WeaponComponent on '{name}' cannot attack because no aim transform was provided.", this);
                return false;
            }

            if (!HasAmmoForAttack()) {
                return false;
            }

            nextAttackTime = Time.time + 1f / Mathf.Max(0.01f, asset.attackSpeed);

            if (asset.weaponType != WeaponType.Melee) {
                SpendAmmo();
            }

            PlayAttackSound();

            if (asset.weaponType == WeaponType.Melee) {
                result = AttackMelee(attacker, aimTransform, hitLayers);
                return true;
            }

            SpawnMuzzleFlash();
            result = AttackHitscan(attacker, aimTransform, hitLayers);
            return true;
        }

        public void SetSway(float sway, float max) {
            maxSway = Mathf.Max(0f, max);
            currentSway = Mathf.Clamp(sway, 0f, maxSway);
        }

        public override bool TryAssignAsset(Item item) {
            if (item is not WeaponItem weaponItem) {
                return false;
            }

            asset = weaponItem;
            ClampLoadedAmmo();
            return true;
        }

        protected override bool CanDirectEquip() {
            return asset != null;
        }

        protected override EquipSlot GetDirectEquipSlot() {
            return EquipSlot.Item;
        }

        private bool HasAmmoForAttack() {
            if (asset == null || !asset.UsesAmmo || asset.weaponType == WeaponType.Melee) {
                return true;
            }

            return loadedAmmo != null &&
                   loadedAmmo.ammoItem != null &&
                   loadedAmmo.cartridgeCount > 0 &&
                   asset.IsCompatibleAmmo(loadedAmmo.ammoItem);
        }

        private void SpendAmmo() {
            if (loadedAmmo == null) {
                return;
            }

            loadedAmmo.cartridgeCount = Mathf.Max(0, loadedAmmo.cartridgeCount - 1);
        }

        private void ClampLoadedAmmo() {
            if (loadedAmmo == null) {
                return;
            }

            if (asset == null || !asset.UsesAmmo || loadedAmmo.ammoItem == null || !asset.IsCompatibleAmmo(loadedAmmo.ammoItem)) {
                loadedAmmo.Clear();
                return;
            }

            loadedAmmo.cartridgeCount = Mathf.Clamp(
                loadedAmmo.cartridgeCount,
                0,
                GetAmmoCapacity(loadedAmmo.ammoItem)
            );

            if (loadedAmmo.cartridgeCount <= 0) {
                loadedAmmo.Clear();
            }
        }

        private int GetAmmoCapacity(Item ammoItem) {
            if (ammoItem is AmmoMagazineItem ammoMagazineItem) {
                return Mathf.Max(1, ammoMagazineItem.capacity);
            }

            return asset != null ? Mathf.Max(1, asset.Capacity) : 1;
        }

        private float GetAttackDamage() {
            float ammoDamage = loadedAmmo != null && loadedAmmo.ammoItem is AmmoItem ammoItem
                ? ammoItem.Damage
                : 0f;

            return asset.damage + ammoDamage;
        }

        private WeaponAttackResult AttackHitscan(GameObject attacker, Transform aimTransform, LayerMask hitLayers) {
            Vector3 origin = aimTransform.position;
            Vector3 direction = GetSwayAdjustedDirection(aimTransform);
            float damage = GetAttackDamage();

            int hitCount = Physics.RaycastNonAlloc(
                origin,
                direction,
                hitBuffer,
                asset.range,
                hitLayers,
                QueryTriggerInteraction.Ignore
            );

            if (!TryGetNearestValidHit(attacker, hitCount, out RaycastHit hit)) {
                return new WeaponAttackResult(false, null, null, origin, direction, default, default, damage);
            }

            return new WeaponAttackResult(
                true,
                hit.collider.gameObject,
                hit.collider,
                origin,
                direction,
                hit.point,
                hit.normal,
                damage
            );
        }

        private WeaponAttackResult AttackMelee(GameObject attacker, Transform aimTransform, LayerMask hitLayers) {
            Vector3 origin = aimTransform.position;
            Vector3 direction = aimTransform.forward;
            float damage = GetAttackDamage();

            int hitCount = Physics.SphereCastNonAlloc(
                origin,
                asset.radius,
                direction,
                hitBuffer,
                asset.range,
                hitLayers,
                QueryTriggerInteraction.Ignore
            );

            if (!TryGetNearestValidHit(attacker, hitCount, out RaycastHit hit)) {
                return new WeaponAttackResult(false, null, null, origin, direction, default, default, damage);
            }

            return new WeaponAttackResult(
                true,
                hit.collider.gameObject,
                hit.collider,
                origin,
                direction,
                hit.point,
                hit.normal,
                damage
            );
        }

        private bool TryGetNearestValidHit(GameObject attacker, int hitCount, out RaycastHit nearestHit) {
            nearestHit = default;
            float nearestDistance = float.PositiveInfinity;
            bool foundHit = false;

            for (int i = 0; i < hitCount; i++) {
                RaycastHit hit = hitBuffer[i];

                if (hit.collider == null) {
                    continue;
                }

                if (attacker != null && hit.collider.transform.IsChildOf(attacker.transform)) {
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

        private Vector3 GetSwayAdjustedDirection(Transform aimTransform) {
            if (currentSway <= 0f || maxSway <= 0f) {
                return aimTransform.forward;
            }

            float normalizedSway = Mathf.Clamp01(currentSway / maxSway);
            float angle = normalizedSway * MaxVisualSwayAngle;
            Vector2 offset = GetNoiseOffset(angle);

            Quaternion rotation = Quaternion.AngleAxis(offset.x, aimTransform.up) *
                                  Quaternion.AngleAxis(-offset.y, aimTransform.right);

            return rotation * aimTransform.forward;
        }

        private void UpdateVisualSway(float deltaTime) {
            float normalizedSway = maxSway > 0f ? Mathf.Clamp01(currentSway / maxSway) : 0f;
            float angle = normalizedSway * MaxVisualSwayAngle;
            Vector2 targetSway = GetNoiseOffset(angle);

            visualSway = Vector2.SmoothDamp(
                visualSway,
                targetSway,
                ref visualSwayVelocity,
                VisualSwaySharpness > 0f ? 1f / VisualSwaySharpness : 0f,
                Mathf.Infinity,
                deltaTime
            );

            Quaternion swayRotation = Quaternion.Euler(-visualSway.y, visualSway.x, 0f);
            transform.localRotation = baseLocalRotation * swayRotation;
        }

        private Vector2 GetNoiseOffset(float angle) {
            if (angle <= 0f) {
                return Vector2.zero;
            }

            float time = Time.time * VisualSwayFrequency;
            float x = Mathf.PerlinNoise(noiseSeed, time) * 2f - 1f;
            float y = Mathf.PerlinNoise(noiseSeed + 37.17f, time) * 2f - 1f;

            Vector2 offset = new(x, y);

            if (offset.sqrMagnitude > 1f) {
                offset.Normalize();
            }

            return offset * angle;
        }

        private void PlayAttackSound() {
            if (audioSource == null || asset.attackSound == null) {
                return;
            }

            audioSource.PlayOneShot(asset.attackSound);
        }

        private void SpawnMuzzleFlash() {
            if (asset.muzzleFlashPrefab == null || muzzle == null) {
                return;
            }

            GameObject muzzleFlashObject = Instantiate(
                asset.muzzleFlashPrefab,
                muzzle.position,
                muzzle.rotation,
                muzzle
            );

            Destroy(muzzleFlashObject, GetEffectLifetime(muzzleFlashObject));
        }

        private static float GetEffectLifetime(GameObject effectObject) {
            ParticleSystem[] particleSystems = effectObject.GetComponentsInChildren<ParticleSystem>();
            float lifetime = 0f;

            for (int i = 0; i < particleSystems.Length; i++) {
                ParticleSystem particleSystem = particleSystems[i];
                ParticleSystem.MainModule mainModule = particleSystem.main;
                lifetime = Mathf.Max(lifetime, mainModule.duration + GetStartLifetimeMaximum(mainModule));
            }

            return lifetime;
        }

        private static float GetStartLifetimeMaximum(ParticleSystem.MainModule mainModule) {
            switch (mainModule.startLifetime.mode) {
                case ParticleSystemCurveMode.Constant:
                    return mainModule.startLifetime.constant;

                case ParticleSystemCurveMode.TwoConstants:
                    return mainModule.startLifetime.constantMax;

                case ParticleSystemCurveMode.Curve:
                    return mainModule.startLifetime.constant;

                case ParticleSystemCurveMode.TwoCurves:
                    return mainModule.startLifetime.constantMax;

                default:
                    return 0f;
            }
        }
    }
}
