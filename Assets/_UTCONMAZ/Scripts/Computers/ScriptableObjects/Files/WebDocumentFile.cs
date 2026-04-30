using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [CreateAssetMenu(menuName = "UTCONMAZ/Computers/Files/Web Document File")]
    public sealed class WebDocumentFile : File {
        public VisualTreeAsset documentAsset;
        public string pageTitle = "Home";
    }
}
