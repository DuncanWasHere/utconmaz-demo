using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Core {
    [CreateAssetMenu(menuName = "UTCONMAZ/Core/Asset List")]
    public sealed class AssetList : ScriptableObject {
        [SerializeField] private List<ScriptableObject> assets = new();

        public IReadOnlyList<ScriptableObject> Assets => assets;

        public int Count => assets.Count;

        public ScriptableObject this[int index] => assets[index];

        public bool Contains(ScriptableObject asset) {
            return asset != null && assets.Contains(asset);
        }

        public bool TryGet<T>(int index, out T asset) where T : ScriptableObject {
            asset = null;

            if (index < 0 || index >= assets.Count) {
                return false;
            }

            asset = assets[index] as T;
            return asset != null;
        }

        public void GetAssets<T>(List<T> results) where T : ScriptableObject {
            results.Clear();

            for (int i = 0; i < assets.Count; i++) {
                if (assets[i] is T asset) {
                    results.Add(asset);
                }
            }
        }
    }
}
