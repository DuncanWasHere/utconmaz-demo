using UnityEngine;

namespace Utconmaz.Computers {
    [CreateAssetMenu(menuName = "UTCONMAZ/Computers/ComputerWorld")]
    public sealed class ComputerWorld : ScriptableObject {
        [Tooltip("Root computer device used as the starting point for topology generation.")]
        public ComputerDevice rootDevice;
    }
}