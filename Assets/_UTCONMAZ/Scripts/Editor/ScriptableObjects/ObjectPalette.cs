using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Core {
    [CreateAssetMenu(menuName = "UTCONMAZ/Editor/Object Palette")]
    public sealed class ObjectPalette : ScriptableObject {
        [SerializeField] private List<ObjectPaletteEntry> entries = new();

        public List<ObjectPaletteEntry> Entries => entries;
    }

    [Serializable]
    public sealed class ObjectPaletteEntry {
        public bool enabled = true;
        public string label;
        public GameObject prefab;

        public Vector3 angle;
        public Vector3 angleRandom;

        public float sink = 0f;
        public float sinkRandom = 0f;

        public float scale = 1f;
        public float scaleRandom = 0f;

        public bool conformToSlope = true;

        public string DisplayName {
            get {
                if (!string.IsNullOrWhiteSpace(label)) {
                    return label;
                }

                return prefab != null ? prefab.name : "(Missing Prefab)";
            }
        }
    }
}
