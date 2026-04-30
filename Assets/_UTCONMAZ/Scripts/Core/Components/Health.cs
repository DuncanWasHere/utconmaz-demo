using System;
using UnityEngine;

namespace Utconmaz.Core {
    public class Health : MonoBehaviour {
        [Header("Health")]
        [Tooltip("Current health. Clamped between 0 and maximum health.")]
        [SerializeField] private float currentHealth = 100f;

        [Tooltip("Maximum health.")]
        [SerializeField] private float maxHealth = 100f;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float NormalizedHealth => maxHealth <= 0f ? 0f : Mathf.Clamp01(currentHealth / maxHealth);
        public bool IsDead => currentHealth <= 0f;

        public event Action Changed;
        public event Action Died;

        private void Awake() {
            maxHealth = Mathf.Max(1f, maxHealth);
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        }

        private void OnValidate() {
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        }

        public void SetMaxHealth(float value, bool preserveRatio = true) {
            float previousMax = maxHealth;
            float previousRatio = previousMax <= 0f ? 1f : currentHealth / previousMax;

            maxHealth = Mathf.Max(1f, value);

            currentHealth = preserveRatio
                ? maxHealth * previousRatio
                : Mathf.Min(currentHealth, maxHealth);

            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            Changed?.Invoke();

            if (currentHealth <= 0f) {
                Died?.Invoke();
            }
        }

        public void SetCurrentHealth(float value) {
            bool wasAlive = currentHealth > 0f;

            currentHealth = Mathf.Clamp(value, 0f, maxHealth);
            Changed?.Invoke();

            if (wasAlive && currentHealth <= 0f) {
                Died?.Invoke();
            }
        }

        public void Damage(float amount) {
            if (amount <= 0f) {
                return;
            }

            SetCurrentHealth(currentHealth - amount);
        }

        public void Heal(float amount) {
            if (amount <= 0f) {
                return;
            }

            SetCurrentHealth(currentHealth + amount);
        }
    }
}
