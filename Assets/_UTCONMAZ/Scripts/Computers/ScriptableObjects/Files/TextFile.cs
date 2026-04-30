using UnityEngine;

namespace Utconmaz.Computers {
    [CreateAssetMenu(menuName = "UTCONMAZ/Computers/Files/Text File")]
    public sealed class TextFile : File {
        [Tooltip("Initial text content for files created from this definition.")] [TextArea(4, 12)]
        public string textContent;
    }
}
