using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    [RequireComponent(typeof(UIDocument))]
    public abstract class MenuController : MonoBehaviour {
        [Tooltip("The visual tree asset for this menu.")] [SerializeField]
        private VisualTreeAsset menuAsset;

        protected UIDocument document;

        public VisualTreeAsset MenuAsset => menuAsset;

        private void Awake() {
            document = GetComponent<UIDocument>();
        }

        private void OnEnable() {
            document.visualTreeAsset = menuAsset;
            Initialize();
        }

        private void OnDisable() {
            CleanUp();
        }

        protected virtual void Initialize() { }
        protected virtual void CleanUp() { }
    }
}