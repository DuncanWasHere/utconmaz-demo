using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [CreateAssetMenu(menuName = "UTCONMAZ/Computers/Files/Executable")]
    public sealed class ExecutableFile : File {
        [Tooltip("Desktop/window icon shown for this executable.")]
        public Texture2D icon;

        [Tooltip("UXML content instanced inside the shared app window shell.")]
        public VisualTreeAsset windowContentTemplate;

        [Tooltip("Whether this executable should request administrator privileges when launched from the desktop.")]
        public bool requestAdministrator;
        
        public bool ShouldLaunchInTerminal() {
            if (windowContentTemplate == null) {
                return true;
            }

            return false;
        }
    }
}
