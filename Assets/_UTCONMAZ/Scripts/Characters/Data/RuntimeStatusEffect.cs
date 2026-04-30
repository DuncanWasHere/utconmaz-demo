using UnityEngine;

namespace Utconmaz.Characters {
    public sealed class RuntimeStatusEffect {
        public StatusEffect Asset { get; }
        public float ElapsedTime { get; private set; }
        public int Stacks { get; private set; }

        public bool IsInfinite => Asset.durationMode == StatusEffectDurationMode.Infinite;
        public float Duration => IsInfinite ? 0f : Mathf.Max(0f, Asset.duration);
        public float RemainingTime => IsInfinite ? float.PositiveInfinity : Mathf.Max(0f, Duration - ElapsedTime);

        public float NormalizedTimeRemaining =>
            IsInfinite || Duration <= 0f ? 1f : Mathf.Clamp01(RemainingTime / Duration);

        public bool IsExpired => !IsInfinite && ElapsedTime >= Duration;

        public RuntimeStatusEffect(StatusEffect asset) {
            Asset = asset;
            ElapsedTime = 0f;
            Stacks = 1;
        }

        public void Tick(ActorStats actor, float deltaTime) {
            if (!IsInfinite) {
                ElapsedTime += Mathf.Max(0f, deltaTime);
            }

            Asset.OnTick(actor, this, deltaTime);
        }

        public void Refresh() {
            ElapsedTime = 0f;
        }

        public void AddStack() {
            Stacks = Mathf.Min(Stacks + 1, Mathf.Max(1, Asset.maxStacks));
            Refresh();
        }
    }
}
