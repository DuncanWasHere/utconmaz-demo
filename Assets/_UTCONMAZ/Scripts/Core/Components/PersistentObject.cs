using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Utconmaz.Core {
    [DisallowMultipleComponent]
    public sealed class PersistentObject : MonoBehaviour {
        [SerializeField, HideInInspector] private string guid;

        [Tooltip("Optional human-readable id for script lookups. Serialized references do not use this.")]
        [SerializeField] private string stringId;

        public string Guid => guid;
        public string StringId => stringId;

        private void Reset() {
            EnsureGuid();
            Register();
        }

        private void Awake() {
            EnsureGuid();
            Register();
        }

        private void OnEnable() {
            EnsureGuid();
            Register();
        }

        private void OnDestroy() {
            PersistentObjectRegistry.Unregister(this);
        }

#if UNITY_EDITOR
        private void OnValidate() {
            EnsureGuid();
            FixPrefabInstanceGuid();
            FixSceneDuplicateGuid();
            Register();
        }
#endif

        public void SetStringId(string id) {
            stringId = id;
            Register();
        }

        private void EnsureGuid() {
            if (!string.IsNullOrWhiteSpace(guid)) {
                return;
            }

            guid = System.Guid.NewGuid().ToString("N");
        }

        private void Register() {
#if UNITY_EDITOR
            if (PrefabUtility.IsPartOfPrefabAsset(this)) {
                return;
            }
#endif

            PersistentObjectRegistry.Register(this);
        }

#if UNITY_EDITOR
        private void FixPrefabInstanceGuid() {
            if (PrefabUtility.IsPartOfPrefabAsset(this)) {
                return;
            }

            PersistentObject prefabSource = PrefabUtility.GetCorrespondingObjectFromSource(this);

            if (prefabSource == null || string.IsNullOrWhiteSpace(prefabSource.guid) || guid != prefabSource.guid) {
                return;
            }

            guid = System.Guid.NewGuid().ToString("N");
            MarkDirty();
        }

        private void FixSceneDuplicateGuid() {
            if (PrefabUtility.IsPartOfPrefabAsset(this) || string.IsNullOrWhiteSpace(guid)) {
                return;
            }

            PersistentObject[] objects = FindObjectsByType<PersistentObject>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            for (int i = 0; i < objects.Length; i++) {
                PersistentObject other = objects[i];

                if (other == null || other == this || other.guid != guid) {
                    continue;
                }

                if (PrefabUtility.IsPartOfPrefabAsset(other)) {
                    continue;
                }

                if (other.gameObject.scene != gameObject.scene) {
                    continue;
                }

                guid = System.Guid.NewGuid().ToString("N");
                MarkDirty();
                return;
            }
        }

        private void MarkDirty() {
            EditorUtility.SetDirty(this);

            if (!Application.isPlaying && gameObject.scene.IsValid()) {
                EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
        }
#endif
    }
}
