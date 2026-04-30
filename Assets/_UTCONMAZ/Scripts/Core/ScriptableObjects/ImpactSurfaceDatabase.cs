using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Core {
    [CreateAssetMenu(menuName = "UTCONMAZ/Core/Impact Surface Database")]
    public sealed class ImpactSurfaceDatabase : ScriptableObject {
        [SerializeField] private ImpactSurface fallbackSurface;
        [SerializeField] private List<ImpactSurface> surfaces = new();

        public ImpactSurface GetSurface(Collider collider) {
            if (collider == null) {
                return fallbackSurface;
            }

            ImpactSurfaceOverride surfaceOverride = collider.GetComponentInParent<ImpactSurfaceOverride>();

            if (surfaceOverride != null && surfaceOverride.Surface != null) {
                return surfaceOverride.Surface;
            }

            PhysicsMaterial material = collider.sharedMaterial;

            for (int i = 0; i < surfaces.Count; i++) {
                ImpactSurface surface = surfaces[i];

                if (surface != null && surface.physicsMaterial == material) {
                    return surface;
                }
            }

            return fallbackSurface;
        }
    }
}
