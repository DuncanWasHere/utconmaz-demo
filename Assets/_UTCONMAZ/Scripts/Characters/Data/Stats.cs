using System;
using UnityEngine;

namespace Utconmaz.Characters {
    [Serializable]
    public sealed class ActorStatsOld : ISerializationCallbackReceiver {
        [SerializeField] private int[] values;

        public ActorStatsOld() {
            EnsureSized();
        }

        public int[] RawValues {
            get {
                EnsureSized();
                return values;
            }
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize() {
            EnsureSized();
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize() {
            EnsureSized();
        }

        public int Get(StatId id) {
            EnsureSized();
            return values[(int)id];
        }

        public void Set(StatId id, int value) {
            EnsureSized();
            values[(int)id] = value;
        }

        public void Add(StatId id, int delta) {
            Set(id, Get(id) + delta);
        }

        public void EnsureSized() {
            var n = Enum.GetValues(typeof(StatId)).Length;
            if (values == null || values.Length != n) {
                var newArr = new int[n];
                if (values != null) {
                    var copy = Mathf.Min(values.Length, n);
                    Array.Copy(values, newArr, copy);
                }

                values = newArr;
            }
        }
    }
}