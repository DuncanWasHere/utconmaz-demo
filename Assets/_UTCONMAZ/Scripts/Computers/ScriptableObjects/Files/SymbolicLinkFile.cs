using UnityEngine;

namespace Utconmaz.Computers {
    [CreateAssetMenu(fileName = "SymbolicLinkFile", menuName = "UTCONMAZ/Computers/Files/Symbolic Link")]
    public sealed class SymbolicLinkFile : File {
        [Tooltip("Target path this symbolic link points to inside the simulated filesystem.")]
        public string targetPath = "/";

        [Tooltip("Whether this link is intended to point to a directory.")]
        public bool directory;
    }
}