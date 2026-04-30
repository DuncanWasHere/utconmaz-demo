using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [RequireComponent(typeof(Computer))]
    public abstract class ComputerScreen : MonoBehaviour {
        [Tooltip("UXML asset used by this screen when it becomes active.")]
        public VisualTreeAsset menuAsset;

        protected Computer computer;

        protected virtual void Awake() {
            computer = GetComponent<Computer>();
        }
    }
}
