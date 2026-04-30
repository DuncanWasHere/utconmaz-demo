using UnityEngine;

namespace Utconmaz.Core {
    public sealed class ImpactSurfaceOverride : MonoBehaviour {
        [SerializeField] [Tooltip("Impact surface used by this object and its child colliders.")]
        private ImpactSurface surface;

        public ImpactSurface Surface => surface;
    }
}
