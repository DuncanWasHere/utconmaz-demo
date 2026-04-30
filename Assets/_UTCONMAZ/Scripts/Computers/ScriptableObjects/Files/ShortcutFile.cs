using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [CreateAssetMenu(menuName = "UTCONMAZ/Computers/Files/Shortcut File")]
    public sealed class ShortcutFile : File {
        public string executablePath;
    }
}
